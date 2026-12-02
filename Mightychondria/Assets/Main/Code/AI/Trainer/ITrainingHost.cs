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
}