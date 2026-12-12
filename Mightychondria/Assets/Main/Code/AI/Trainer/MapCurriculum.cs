using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using AI.Observation.Entity_Tracking;

namespace AI.Controller
{
    public enum RoundEndReason
    {
        None,
        Complete,
        StepCap,
        NoSurvivors
    }

    // Runs training rounds through GameManager: load a map, spawn at least 2 agents, end the round, reload
    // One round is one episode for every agent in it (an "epoch")
    public class MapCurriculum : MonoBehaviour
    {
        [System.Serializable]
        public class StageSettings
        {
            public string name = "stage";

            [Header("Maps")]
            public List<int> mapIndices = new();
            public bool shuffleMaps = true;
            public int roundsPerMap = 10;

            [Header("Agents")]
            public int numAgents = 4;

            [Header("Observation")]
            public int rayStage = 2;

            [Header("Reward")]
            public float shapingScale = 2f;
            [Tooltip("Count-based exploration bonus weight: beta / sqrt(visits to this cell).")]
            public float explorationBeta = 0.05f;

            [Header("Round")]
            public int maxRoundSteps = 350;
            public int roundsInStage = 0;
        }

        [SerializeField] private List<StageSettings> stages = new();
        [SerializeField] private int currentStage = 0;
        [SerializeField] private float delayBetweenRounds = 0f; // Real time seconds between rounds
        [SerializeField] private bool stopAfterFinalStage = false;
        [SerializeField] private MetricsLog metricsLog;

        private int roundsInStage = 0;
        private int roundsOnMap = 0;
        private int totalRounds = 0;
        private List<int> mapOrder = new();
        private int mapCursor = -1;
        private int currentMap = -1;
        private List<GameObject> spawnedAgents = new();
        private int restarts = 0;
        [SerializeField] private int maxRestarts = 5;

        public bool HasStages => stages != null && stages.Count > 0;
        public StageSettings Active => HasStages ? stages[currentStage] : null;
        public int CurrentStage => currentStage;
        public int CurrentMap => currentMap;   // index into GameManager.maps
        public int TotalRounds => totalRounds;
        public bool RoundActive { get; private set; }
        public int RoundStep { get; private set; }
        public int AgentsAtRoundStart { get; private set; }
        public bool LastStandingReached { get; private set; }
        public bool JustReachedLastStanding { get; private set; }

        void Start()
        {
            if (!HasStages) stages.Add(new StageSettings());
            currentStage = Mathf.Clamp(currentStage, 0, stages.Count - 1);

            if (TrainingHost.Instance == null || !TrainingHost.Instance.TrainingMode)
            {
                Debug.LogError("[CURRICULUM] GameManager is missing or AITrainingModeOn is off.");
                enabled = false;
                return;
            }
            StartCoroutine(BeginRound(true));
        }

        void Update()
        {
            if (!RoundActive) return;
            foreach (GameObject agent in spawnedAgents) if (agent != null) return;
            RoundActive = false;
            if (restarts >= maxRestarts) { Debug.LogError($"[CURRICULUM] No agents after {restarts} restarts, stopping."); return; }
            restarts++;
            StartCoroutine(BeginRound(false));
        }

        // Called by SACTrainer once every agent has acted
        public void Tick()
        {
            RoundStep++;
        }

                // Ends only on a full clear (last team standing + all coins + all powerups), the step cap, or nobody left
        public RoundEndReason Evaluate(int aliveTeams)
        {
            JustReachedLastStanding = false;
            if (!RoundActive) return RoundEndReason.None;
            if (aliveTeams == 0) return RoundEndReason.NoSurvivors;

            bool lastStanding = aliveTeams <= 1;
            if (lastStanding && !LastStandingReached && AgentsAtRoundStart >= 2)
            {
                LastStandingReached = true;
                JustReachedLastStanding = true;
            }

            bool coinsDone = BigCoin.Instance.Count == 0 || BigCoin.GetLiveCount() == 0;
            bool powerupsDone = BigUps.Instance.Count == 0 || BigUps.GetLiveCount() == 0; // No powerup on the map counts as done
            if (lastStanding && coinsDone && powerupsDone) return RoundEndReason.Complete;

            if (RoundStep >= Active.maxRoundSteps) return RoundEndReason.StepCap;
            return RoundEndReason.None;
        }

        public void EndRound(RoundEndReason reason)
        {
            if (!RoundActive) return;
            RoundActive = false;

            totalRounds++;
            roundsInStage++;
            roundsOnMap++;

            if (metricsLog != null)
            {
                metricsLog.Add("steps", RoundStep, "[CURRICULUM] Round");
                metricsLog.Add("reason", (int)reason, "[CURRICULUM] Round");
                metricsLog.Add("map", currentMap, "[CURRICULUM] Round");
                metricsLog.Add("stage", currentStage, "[CURRICULUM] Round");
            }
            Debug.Log($"[CURRICULUM] round {totalRounds} | {reason} after {RoundStep} steps | " +
                $"stage {currentStage} ({Active.name}) | map {currentMap} round {roundsOnMap}/{Active.roundsPerMap}");

            bool changeMap = roundsOnMap >= Active.roundsPerMap;
            if (Active.roundsInStage > 0 && roundsInStage >= Active.roundsInStage && currentStage < stages.Count - 1)
            {
                currentStage++;
                roundsInStage = 0;
                mapOrder.Clear();
                changeMap = true;
                Debug.Log($"[CURRICULUM] Promoted to stage {currentStage} ({stages[currentStage].name})");
            }

            // Last stage finished its rounds, stop training (SACTrainer saves weights, buffers, and metrics on the way out)
            bool finalStageDone = currentStage == stages.Count - 1 && Active.roundsInStage > 0 && roundsInStage >= Active.roundsInStage;
            if (stopAfterFinalStage && finalStageDone)
            {
                Debug.Log($"[CURRICULUM] Final stage ({Active.name}) finished after {totalRounds} rounds, stopping.");
                #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
                #else
                Application.Quit();
                #endif
                return;
            }

            StartCoroutine(BeginRound(changeMap));
        }

        IEnumerator BeginRound(bool changeMap)
        {
            foreach (GameObject agent in spawnedAgents) if (agent != null) Destroy(agent);
            spawnedAgents.Clear();

            if (delayBetweenRounds > 0) yield return new WaitForSecondsRealtime(delayBetweenRounds);

            if (changeMap || currentMap < 0)
            {
                currentMap = NextMap(TrainingHost.Instance.MapCount);
                roundsOnMap = 0;
            }

            // Always reload, even on the same map, so coins, powerups, and hazards are fresh
            yield return TrainingHost.Instance.LoadMapRoutine(currentMap);

            int numAgents = Mathf.Max(1, Active.numAgents);
            try { spawnedAgents.AddRange(TrainingHost.Instance.SpawnTrainingAgents(numAgents)); }
            catch (System.Exception e) { Debug.LogWarning($"[CURRICULUM] Spawning failed: {e.Message}"); }
            if (spawnedAgents.Count < numAgents) Debug.LogWarning($"[CURRICULUM] Only {spawnedAgents.Count}/{numAgents} agents spawned, check MultiplayerManager.maxPlayers and the map's spawn points.");

            yield return null; // Agents run Start and register with SACTrainer

            AgentsAtRoundStart = spawnedAgents.Count;
            RoundStep = 0;
            LastStandingReached = false;
            JustReachedLastStanding = false;
            RoundActive = true;
            if (spawnedAgents.Count > 0) restarts = 0;
        }

        private int NextMap(int mapCount)
        {
            if (mapCount <= 0) { Debug.LogError("[CURRICULUM] GameManager.maps is empty."); return 0; }

            List<int> pool = new();
            foreach (int i in Active.mapIndices) if (i >= 0 && i < mapCount) pool.Add(i);
            if (pool.Count == 0) for (int i = 0; i < mapCount; i++) pool.Add(i);

            if (mapOrder.Count == 0 || mapCursor >= mapOrder.Count - 1)
            {
                mapOrder = pool;
                if (Active.shuffleMaps)
                {
                    for (int i = mapOrder.Count - 1; i > 0; i--)
                    {
                        int j = Random.Range(0, i + 1);
                        (mapOrder[i], mapOrder[j]) = (mapOrder[j], mapOrder[i]); // swap places
                    }
                    // Don't repeat a map across a reshuffle
                    if (mapOrder.Count > 1 && mapOrder[0] == currentMap) (mapOrder[0], mapOrder[^1]) = (mapOrder[^1], mapOrder[0]);
                }
                mapCursor = -1;
            }

            mapCursor++;
            return mapOrder[mapCursor];
        }
    }
}
