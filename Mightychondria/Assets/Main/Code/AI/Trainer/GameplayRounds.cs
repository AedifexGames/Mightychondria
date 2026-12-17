using UnityEngine;
using System.Collections.Generic;
using AI.Observation.Entity_Tracking;

namespace AI.Controller
{
    // The real game's stand-in for MapCurriculum: tells SACTrainer when the CPUs (and recorded players) should step
    // GameManager runs the actual rounds. A round ends by unloading the map, which destroys the characters, and SACAgent
    // reports their episodes as it goes; this only handles pausing, the last-standing bonus, and a host's round-over signal
    // Put it on the same object as SACTrainer in the game scene
    public class GameplayRounds : MonoBehaviour, IRoundDriver
    {
        [Tooltip("Observation stage and reward shaping for the real game. Use the values of your last curriculum stage; exploration bonus 0.")]
        [SerializeField] private MapCurriculum.StageSettings settings = new() { name = "game", rayStage = 2, shapingScale = 1.5f, explorationBeta = 0f };

        private bool wasActive = false;
        private bool hostRoundWasInProgress = false;
        private int teamsAtStart = 0;
        private bool lastStandingReached = false;

        public MapCurriculum.StageSettings Active => settings;
        public bool JustReachedLastStanding { get; private set; }
        public int RoundStep { get; private set; }

        // Steps only while time runs (pause and the between-round menu set timeScale to 0) and someone is still playing
        public bool RoundActive
        {
            get
            {
                bool active = Time.timeScale > 0f && AnyUnfinishedAgent() && (HostRoundInProgress() ?? true);
                if (active && !wasActive) BeginRound();
                wasActive = active;
                return active;
            }
        }

        // GameManager implements IGameplayHost to say exactly when a round is on; null when it doesn't
        private static bool? HostRoundInProgress()
        {
            return TrainingHost.Instance is IGameplayHost host ? host.RoundInProgress : (bool?)null;
        }

        private static bool AnyUnfinishedAgent()
        {
            SACTrainer trainer = SACTrainer.Instance;
            if (trainer == null) return false;
            foreach (SACAgent agent in trainer.Agents) if (agent != null && !agent.Finished) return true;
            return false;
        }

        private void BeginRound()
        {
            RoundStep = 0;
            lastStandingReached = false;
            teamsAtStart = CountAliveTeams();
            hostRoundWasInProgress = HostRoundInProgress() ?? false;
        }

        public RoundEndReason Evaluate(int aliveTeamsFromAgents = -1)
        {
            JustReachedLastStanding = false;
            int aliveTeams = CountAliveTeams(aliveTeamsFromAgents);
            if (aliveTeams == 0) return RoundEndReason.NoSurvivors;

            if (aliveTeams <= 1 && !lastStandingReached && teamsAtStart >= 2)
            {
                lastStandingReached = true;
                JustReachedLastStanding = true;
            }

            // The host says the round is over while time still runs: close every episode now (not a terminal state, the
            // game simply stopped), so their last steps aren't lost when the map unloads
            bool? hostRound = HostRoundInProgress();
            if (hostRound.HasValue)
            {
                if (hostRoundWasInProgress && !hostRound.Value) { hostRoundWasInProgress = false; return RoundEndReason.StepCap; }
                hostRoundWasInProgress = hostRound.Value;
            }
            return RoundEndReason.None;
        }

        public void EndRound(RoundEndReason reason)
        {
            wasActive = false;
        }

        public void Tick()
        {
            RoundStep++;
        }

        // Teams with at least one live member, unassigned characters (cellId < 0) count as their own team
        public static int CountAliveTeams(int fallback = -1)
        {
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
    }
}