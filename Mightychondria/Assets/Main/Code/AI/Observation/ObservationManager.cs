using UnityEngine;
using Unity.Collections;
using System.Collections.Generic;

namespace AI.Observation
{
    public struct RewardBuffer
    {
        public int numCoins;
        public int numDeath;
    }
    public struct State
    {
        public EndoInterface.EndoObservations endoObservation;
        public ExoInterface.ExoObservations exoObservations;
        public EnvironmentInterface.EnvironmentObservations environmentObservations;
    }

    public struct StateParameters
    {
        public Rigidbody player;
        public int radius;
        public float edgeCount;
        // public int numTopEntities;
        // public int powerupEmbeddingSize;
        public LevelResetter levelResetter;
        public CollectableManager collectableManager;
        public DeathManager deathManager;
    }
    public static class ObservationManager
    {
        public static State GetState(StateParameters stateParameters)
        {
            return new State
            {
                endoObservation = EndoInterface.GetEndoObservations(stateParameters.player),
                exoObservations = ExoInterface.GetExoObservations(stateParameters.player),
                environmentObservations = EnvironmentInterface.GetEnvironmentalObservations(stateParameters.player, stateParameters.radius, stateParameters.edgeCount),
            };
        }

        // TODO: Handle done flag --> Env reset

        public static List<float> TranslateState(State state)
        {
            List<float> translatedState = new List<float>();

            // Translate EndoObservations
            translatedState.Add(state.endoObservation.velocity.x);
            translatedState.Add(state.endoObservation.velocity.y);
            translatedState.Add(state.endoObservation.velocity.z);
            // Add other EndoObservations as needed

            // Translate ExoObservations
            for (int i = 0; i < state.exoObservations.nearestEntities.Count; i++)
            {
                translatedState.Add(state.exoObservations.nearestEntities[i].position.x);
                translatedState.Add(state.exoObservations.nearestEntities[i].position.y);
                translatedState.Add(state.exoObservations.nearestEntities[i].position.z);
                // Add other ExoEntity properties as needed
            }
            // Add other ExoObservations as needed

            // Translate EnvironmentObservations
            foreach (EnvironmentInterface.EnvironmentEdge edge in state.environmentObservations.localEdges)
            {
                translatedState.Add(edge.distance);
                // Add other EnvironmentEdge properties as needed
            }

            // UnityEngine.Debug.Log($"[INFO] Translated State: {string.Join(", ", translatedState)}");

            return translatedState;
        }

        public static List<float> StateActionPair(List<float> translatedState, float[] action)
        {
            List<float> translatedStateActionPair = new List<float>(translatedState);
            translatedStateActionPair.AddRange(action);
            return translatedStateActionPair;
        }

        public static RewardBuffer GetRewardBuffer(StateParameters stateParameters)
        {
            // Record current metrics
            return new RewardBuffer{
                numCoins = stateParameters.collectableManager.score,
                numDeath = stateParameters.deathManager.score
            };
        }

        public static (float, RewardBuffer, bool) CalculateReward(RewardBuffer rewardBuffer, StateParameters stateParameters)
        {
            RewardBuffer newRewardBuffer = GetRewardBuffer(stateParameters);
            float coinReward = (float)(newRewardBuffer.numCoins - rewardBuffer.numCoins);
            bool coinFlag = coinReward != 0;
            float deathReward = (float)(rewardBuffer.numDeath - newRewardBuffer.numDeath); // ! arbitrary scalar
            bool deathFlag = deathReward != 0;
            float totalReward = deathFlag ? -1 : coinReward; // can use ExoInterface.GetNumCoins()
            bool doneFlag = deathFlag;
            // if (coinFlag || doneFlag) UnityEngine.Debug.Log($"[INFO] [B] Reward values: \ncoinReward = {coinReward}, \ncoins = {ExoInterface.GetNumCoins()}, \ndeathReward = {deathReward}, \ntotalReward = {totalReward}, \ndoneFlag = {doneFlag}");
            return (totalReward, newRewardBuffer, doneFlag);
        }

        public static bool IsDone(bool doneFlag, StateParameters stateParameters)
        {
            if (doneFlag) stateParameters.levelResetter.ResetLevel();
            else if (ExoInterface.GetNumCoins() == 0) {doneFlag = true; stateParameters.levelResetter.ResetLevel();}
            return doneFlag;
        }
    }
}