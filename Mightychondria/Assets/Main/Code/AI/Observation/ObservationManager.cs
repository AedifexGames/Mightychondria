using UnityEngine;
using Unity.Collections;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace AI.Observation
{
    public struct RewardBuffer
    {
        public int numCoins;
        public int numDeath;
        public float potential;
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
        public int edgeCount;
        // public int numTopEntities;
        // public int powerupEmbeddingSize;
        public LevelResetter levelResetter;
        public CollectableManager collectableManager;
        public DeathManager deathManager;
        public LayerMask envLayerMask;
    }
    public static class ObservationManager
    {
        public static State GetState(StateParameters stateParameters)
        {
            return new State
            {
                endoObservation = EndoInterface.GetEndoObservations(stateParameters.player),
                exoObservations = ExoInterface.GetExoObservations(stateParameters.player),
                environmentObservations = EnvironmentInterface.GetEnvironmentalObservations(stateParameters.player, stateParameters),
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
                numDeath = stateParameters.deathManager.score,
                potential = Phi(stateParameters)
            };
        }

        public static (float, RewardBuffer, bool) CalculateReward(RewardBuffer rewardBuffer, StateParameters stateParameters, float gamma, int numStationary, List<UnityEngine.Vector2> directionBuffer)
        {
            RewardBuffer newRewardBuffer = GetRewardBuffer(stateParameters);
            float coinReward = (float)(newRewardBuffer.numCoins - rewardBuffer.numCoins);

            float deathReward = (float)(rewardBuffer.numDeath - newRewardBuffer.numDeath);
            bool deathFlag = deathReward != 0;

            bool doneFlag = IsDone(deathFlag, stateParameters);

            float baseReward = deathFlag ? -5 : coinReward; // can use ExoInterface.GetNumCoins()

            float phiNext = doneFlag ? 0f : newRewardBuffer.potential;
            float shaping = gamma * phiNext - rewardBuffer.potential;

            float push = (numStationary >= 5) ? -numStationary * 0.1f : 0f;

            float directionalVariance = CircularVariance(directionBuffer);
            float pull = (directionalVariance > 0.75) ? -directionalVariance : 0f;

            float totalReward = baseReward + shaping + push + pull;
            // if (coinFlag || doneFlag) UnityEngine.Debug.Log($"[INFO] [B] Reward values: \ncoinReward = {coinReward}, \ncoins = {ExoInterface.GetNumCoins()}, \ndeathReward = {deathReward}, \ntotalReward = {totalReward}, \ndoneFlag = {doneFlag}");
            return (totalReward, newRewardBuffer, doneFlag);
        }

        public static bool IsDone(bool doneFlag, StateParameters stateParameters)
        {
            /*if (doneFlag) stateParameters.levelResetter.ResetLevel();
            else if (ExoInterface.GetNumCoins() == 0) {doneFlag = true; stateParameters.levelResetter.ResetLevel();}*/
            return doneFlag;
        }

        static float Phi(StateParameters p)
        {
            const float scale = 0.1f, maxDist = 10f; // TODO: set maxDist to level size
            float d = ExoInterface.GetRawDistanceToClosestCoin(p.player);
            return -scale * Mathf.Clamp01(d / maxDist);
        }

        static float CircularVariance(List<UnityEngine.Vector2> directionBuffer)
        {
            if (directionBuffer == null || directionBuffer.Count == 0)
                return 0;

            float sumCos = 0f;
            float sumSin = 0f;

            foreach (var direction in directionBuffer)
            {
                // if (direction.sqrMagnitude < 1e-6f) direction = direction.normalized;

                float angle = Mathf.Atan2(direction.y, direction.x);

                sumCos += Mathf.Cos(angle);
                sumSin += Mathf.Sin(angle);
            }

            float n = directionBuffer.Count;
            float meanCos = sumCos / n;
            float meanSin = sumSin / n;

            float R = Mathf.Sqrt(meanCos * meanCos + meanSin * meanSin);

            return 1f - R;
        }
    }
}