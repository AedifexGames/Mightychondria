using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace AI.Controller
{
    public interface ITrainingHost
    {
        bool TrainingMode { get; }
        int MapCount { get; }
        IEnumerator LoadMapRoutine(int mapIndex);
        List<GameObject> SpawnTrainingAgents(int count);
        void OnPlayerKilled(int victimID, int killerID);
    }

    public static class TrainingHost
    {
        public static ITrainingHost Instance; // Set by GameManager in OnEnable
    }

    // One player-vs-player kill, as decided by PlayerDamage
    public readonly struct KillEvent
    {
        public readonly GameObject victim;
        public readonly GameObject killer;
        public readonly int victimTeam;
        public readonly int killerTeam;
        public readonly float time;

        public KillEvent(GameObject victim, GameObject killer, int victimTeam, int killerTeam, float time)
        {
            this.victim = victim;
            this.killer = killer;
            this.victimTeam = victimTeam;
            this.killerTeam = killerTeam;
            this.time = time;
        }

        public bool IsTeamKill => victimTeam >= 0 && victimTeam == killerTeam;
    }

    // Lives in the AI assembly so PlayerDamage (game assembly) can publish and MapCurriculum (AI assembly) can listen
    // without either assembly referencing the other's types
    public static class KillFeed
    {
        public static event System.Action<KillEvent> OnKill;
        public static int TotalKills { get; private set; }

        public static void Report(GameObject victim, GameObject killer, int victimTeam, int killerTeam)
        {
            TotalKills++;
            OnKill?.Invoke(new KillEvent(victim, killer, victimTeam, killerTeam, Time.time));
        }

        // Domain reload can be off in the editor, so statics survive between play sessions
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnKill = null;
            TotalKills = 0;
        }
    }
}