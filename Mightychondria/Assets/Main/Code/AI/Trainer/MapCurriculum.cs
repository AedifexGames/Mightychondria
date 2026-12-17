using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
    // Player-vs-player kills arrive from PlayerDamage through KillFeed; team survival is read from the BigCharacter registry,
    // which also sees hazard deaths and split clones
    public class MapCurriculum : MonoBehaviour, IRoundDriver
    {
        // One kind of round: a map, how many agents (1 = no enemies), and how often it comes up
        [System.Serializable]
        public class RoundVariant
        {
            public string name = "variant";
            [Tooltip("Index into GameManager.maps.")]
            public int map = 0;
            [Tooltip("Agents in this round. 1 = no enemies. 0 or less = the stage's Num Agents.")]
            public int numAgents = 0;
            [Tooltip("Relative chance of being picked. Weights don't need to add up to 100.")]
            [Min(0f)] public float weight = 1f;
        }

        [System.Serializable]
        public class StageSettings
        {
            public string name = "stage";

            [Header("Weighted rounds")]
            [Tooltip("If not empty, each new round picks one of these at random by weight, and Map Indices / Shuffle Maps are ignored. " +
                "Rounds Per Map is how many rounds in a row a pick lasts (1 = a new pick every round).")]
            public List<RoundVariant> variants = new();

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

            [Header("Entropy")]
            [Tooltip("Use this stage's target entropy instead of the one on SACTrainer.")]
            public bool overrideTargetEntropy = false;
            [Tooltip("SAC target entropy while this stage runs. Higher = more random policy. About 0.5 in warm-up, 0.3 after; keep it at 0 or above.")]
            public float targetEntropy = 0.25f;

            [Header("Round")]
            public int maxRoundSteps = 350;
            public int roundsInStage = 0;
        }

        [SerializeField] private List<StageSettings> stages = new();
        [SerializeField] private int currentStage = 0;
        [SerializeField] private float delayBetweenRounds = 0f; // Real time seconds between rounds
        [SerializeField] private bool stopAfterFinalStage = false;
        [SerializeField] private MetricsLog metricsLog;
        [Tooltip("Count teams from every live BigCharacter (agents, splits, and humans). Off = only the agents SACTrainer steps.")]
        [SerializeField] private bool countTeamsFromCharacters = true;

        private int roundsInStage = 0;
        private int roundsOnMap = 0;
        private int totalRounds = 0;
        private List<int> mapOrder = new();
        private int mapCursor = -1;
        private int currentMap = -1;
        private int currentVariant = -1;   // index into Active.variants, -1 when the stage has none
        private List<GameObject> spawnedAgents = new();
        private int restarts = 0;
        [Tooltip("Continue from the stage, map, and round counts in SACTrainer's checkpoint when it loads one. Off = start at Current Stage.")]
        [SerializeField] private bool resumeFromCheckpoint = true;
        private bool restored = false;
        [SerializeField] private int maxRestarts = 5;

        // Kill bookkeeping from PlayerDamage
        private int roundKills = 0;
        private int roundTeamKills = 0;
        private int firstKillStep = -1;
        private readonly HashSet<int> teamsWithKills = new();

        public bool HasStages => stages != null && stages.Count > 0;
        public StageSettings Active => HasStages ? stages[currentStage] : null;
        public int CurrentStage => currentStage;
        public int CurrentMap => currentMap;   // index into GameManager.maps
        public RoundVariant CurrentVariant => HasVariants && currentVariant >= 0 && currentVariant < Active.variants.Count ? Active.variants[currentVariant] : null;
        private bool HasVariants => Active != null && Active.variants != null && Active.variants.Count > 0;
        public int TotalRounds => totalRounds;
        public bool RoundActive { get; private set; }
        public int RoundStep { get; private set; }
        public int AgentsAtRoundStart { get; private set; }
        public bool LastStandingReached { get; private set; }
        public bool JustReachedLastStanding { get; private set; }
        public int RoundKills => roundKills;
        public int AliveTeams { get; private set; }

        // Task boundaries for continual learning (SACTrainer consolidates on these)
        public event System.Action<int, int> MapChanged;   // previous map, new map
        public event System.Action<int, int> StageChanged; // previous stage, new stage
        public event System.Action<RoundEndReason> RoundEnded;
        public event System.Action<KillEvent> KillDuringRound;

        void OnEnable()
        {
            KillFeed.OnKill += HandleKill;
        }

        void OnDisable()
        {
            KillFeed.OnKill -= HandleKill;
        }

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
            StartCoroutine(BeginRound(!restored)); // A restored run reloads the map it was on
        }

        // Saved with SACTrainer's checkpoint
        public void WriteState(BinaryWriter writer)
        {
            writer.Write(currentStage);
            writer.Write(roundsInStage);
            writer.Write(roundsOnMap);
            writer.Write(totalRounds);
            writer.Write(currentMap);
            writer.Write(mapCursor);
            writer.Write(mapOrder.Count);
            foreach (int map in mapOrder) writer.Write(map);
            writer.Write(currentVariant); // Added later; older checkpoints end before this
        }

        // Always reads the whole block; applies it only when resumeFromCheckpoint is on. Must run before Start (SACTrainer.Awake)
        public bool ReadState(BinaryReader reader)
        {
            int stage = reader.ReadInt32();
            int inStage = reader.ReadInt32();
            int onMap = reader.ReadInt32();
            int total = reader.ReadInt32();
            int map = reader.ReadInt32();
            int cursor = reader.ReadInt32();
            int orderCount = reader.ReadInt32();
            List<int> order = new(orderCount);
            for (int i = 0; i < orderCount; i++) order.Add(reader.ReadInt32());
            int variant = reader.BaseStream.Position + 4 <= reader.BaseStream.Length ? reader.ReadInt32() : -1;

            if (!resumeFromCheckpoint) return false;
            currentVariant = variant;
            currentStage = Mathf.Max(0, stage);
            roundsInStage = inStage;
            roundsOnMap = onMap;
            totalRounds = total;
            currentMap = map;
            mapCursor = cursor;
            mapOrder = order;
            restored = true;
            Debug.Log($"[CURRICULUM] Resumed at stage {currentStage}, map {currentMap}, round {roundsInStage} of the stage ({totalRounds} total).");
            return true;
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

        private void HandleKill(KillEvent kill)
        {
            if (!RoundActive) return;
            roundKills++;
            if (kill.IsTeamKill) roundTeamKills++;
            if (firstKillStep < 0) firstKillStep = RoundStep;
            if (kill.killerTeam >= 0) teamsWithKills.Add(kill.killerTeam);
            KillDuringRound?.Invoke(kill);
        }

        // Teams with at least one live member. Unassigned characters (cellId < 0) count as their own team
        public int CountAliveTeams(int fallback = -1)
        {
            if (!countTeamsFromCharacters) return Mathf.Max(fallback, 0);

            HashSet<int> teams = new();
            int unassigned = 0;
            bool anyCharacter = false;
            foreach (BigCharacter character in BigCharacter.Instance)
            {
                if (character == null) continue;
                anyCharacter = true;
                if (!character.IsAlive) continue;
                int team = character.Death != null ? character.Death.cellId : -1;
                if (team >= 0) teams.Add(team); else unassigned++;
            }
            if (!anyCharacter && fallback >= 0) return fallback;
            return teams.Count + unassigned;
        }

        // Ends only on a full clear (last team standing + all coins + all powerups), the step cap, or nobody left
        // aliveTeamsFromAgents is the count SACTrainer sees, used when no BigCharacter is registered
        public RoundEndReason Evaluate(int aliveTeamsFromAgents = -1)
        {
            JustReachedLastStanding = false;
            if (!RoundActive) return RoundEndReason.None;

            int aliveTeams = CountAliveTeams(aliveTeamsFromAgents);
            AliveTeams = aliveTeams;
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
                if (CurrentVariant != null) metricsLog.Add("variant", currentVariant, "[CURRICULUM] Round");
                metricsLog.Add("kills", roundKills, "[CURRICULUM] Kills");
                metricsLog.Add("team kills", roundTeamKills, "[CURRICULUM] Kills");
                metricsLog.Add("first kill step", firstKillStep, "[CURRICULUM] Kills");
                metricsLog.Add("teams scoring", teamsWithKills.Count, "[CURRICULUM] Kills");
                metricsLog.Add("alive teams at end", AliveTeams, "[CURRICULUM] Round");
            }
            Debug.Log($"[CURRICULUM] round {totalRounds} | {reason} after {RoundStep} steps | {roundKills} kills | " +
                $"stage {currentStage} ({Active.name}) | " +
                (CurrentVariant != null ? $"{CurrentVariant.name} (map {currentMap}, {AgentsAtRoundStart} agents)" : $"map {currentMap}") +
                $" round {roundsOnMap}/{Active.roundsPerMap}");
            RoundEnded?.Invoke(reason);

            bool changeMap = roundsOnMap >= Active.roundsPerMap;
            if (Active.roundsInStage > 0 && roundsInStage >= Active.roundsInStage && currentStage < stages.Count - 1)
            {
                int previous = currentStage;
                currentStage++;
                roundsInStage = 0;
                mapOrder.Clear();
                currentVariant = -1;
                changeMap = true;
                Debug.Log($"[CURRICULUM] Promoted to stage {currentStage} ({stages[currentStage].name})");
                StageChanged?.Invoke(previous, currentStage);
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

            // A variant list edited since the checkpoint, or a stage that just gained one, needs a fresh pick
            if (HasVariants && CurrentVariant == null) changeMap = true;

            if (changeMap || currentMap < 0)
            {
                int previousMap = currentMap;
                if (HasVariants)
                {
                    currentVariant = PickVariant();
                    currentMap = Mathf.Clamp(Active.variants[currentVariant].map, 0, Mathf.Max(0, TrainingHost.Instance.MapCount - 1));
                }
                else
                {
                    currentVariant = -1;
                    currentMap = NextMap(TrainingHost.Instance.MapCount);
                }
                roundsOnMap = 0;
                if (previousMap >= 0 && previousMap != currentMap) MapChanged?.Invoke(previousMap, currentMap);
            }

            // Always reload, even on the same map, so coins, powerups, and hazards are fresh
            yield return TrainingHost.Instance.LoadMapRoutine(currentMap);

            int numAgents = Mathf.Max(1, CurrentVariant != null && CurrentVariant.numAgents > 0 ? CurrentVariant.numAgents : Active.numAgents);
            try { spawnedAgents.AddRange(TrainingHost.Instance.SpawnTrainingAgents(numAgents)); }
            catch (System.Exception e) { Debug.LogWarning($"[CURRICULUM] Spawning failed: {e.Message}"); }
            if (spawnedAgents.Count < numAgents) Debug.LogWarning($"[CURRICULUM] Only {spawnedAgents.Count}/{numAgents} agents spawned, check MultiplayerManager.maxPlayers and the map's spawn points.");

            yield return null; // Agents run Start and register with SACTrainer

            AgentsAtRoundStart = spawnedAgents.Count;
            RoundStep = 0;
            LastStandingReached = false;
            JustReachedLastStanding = false;
            roundKills = 0;
            roundTeamKills = 0;
            firstKillStep = -1;
            teamsWithKills.Clear();
            AliveTeams = CountAliveTeams(AgentsAtRoundStart);
            RoundActive = true;
            if (spawnedAgents.Count > 0) restarts = 0;
        }

        // Weighted random pick from the active stage's variants. All weights 0 = equal chances
        private int PickVariant()
        {
            List<RoundVariant> variants = Active.variants;
            float total = 0f;
            foreach (RoundVariant v in variants) if (v != null) total += Mathf.Max(0f, v.weight);
            if (total <= 0f) return Random.Range(0, variants.Count);

            float roll = Random.value * total;
            for (int i = 0; i < variants.Count; i++)
            {
                if (variants[i] == null) continue;
                roll -= Mathf.Max(0f, variants[i].weight);
                if (roll < 0f) return i;
            }
            for (int i = variants.Count - 1; i >= 0; i--) if (variants[i] != null && variants[i].weight > 0f) return i; // Rounding at the top end
            return 0;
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