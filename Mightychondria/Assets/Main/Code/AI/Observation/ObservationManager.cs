using UnityEngine;
using Unity.Collections;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using AI.Observation.Entity_Tracking;

namespace AI.Observation
{
    public struct RewardBuffer
    {
        public int numCoins;
        public int coinsCollected;
        public int numPowerups;
        public int numDeath;
        public int numKills;
        public float potential;
        public int elapsedSteps;
    }
    [System.Serializable]
    public class RewardWeights
    {
        public float coin = 1f;
        public float powerup = 5f;
        public float kill = 5f;
        public float death = -5f;
        public float completion = 10f;
        public float lastStanding = 10f;
        public float stepPenalty = -0.01f;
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
        public int stage;
        public float shapingScale;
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
            translatedState.Add(state.endoObservation.isDashing ? 1f : 0f);
            translatedState.Add(state.endoObservation.isJumping ? 1f : 0f);
            // Add other EndoObservations as needed

            // Translate ExoObservations
            for (int i = 0; i < state.exoObservations.nearestCoin.Count; i++)
            {
                translatedState.Add(state.exoObservations.nearestCoin[i].position.x);
                translatedState.Add(state.exoObservations.nearestCoin[i].position.y);
                translatedState.Add(state.exoObservations.nearestCoin[i].position.z);
                translatedState.Add(state.exoObservations.nearestCoin[i].height);
                // UnityEngine.Debug.Log($"[INFO] Translated nearest coin {i}: ({state.exoObservations.nearestCoin[i].position.x}, {state.exoObservations.nearestCoin[i].position.y}, {state.exoObservations.nearestCoin[i].position.z})");
                // Add other ExoCoin properties as needed
            }
            for (int i = 0; i < state.exoObservations.nearestPowerup.Count; i++)
            {
                translatedState.Add(state.exoObservations.nearestPowerup[i].position.x);
                translatedState.Add(state.exoObservations.nearestPowerup[i].position.y);
                translatedState.Add(state.exoObservations.nearestPowerup[i].position.z);
                translatedState.Add(state.exoObservations.nearestPowerup[i].height);
                // UnityEngine.Debug.Log($"[INFO] Translated nearest coin {i}: ({state.exoObservations.nearestCoin[i].position.x}, {state.exoObservations.nearestCoin[i].position.y}, {state.exoObservations.nearestCoin[i].position.z})");
                // Add other ExoCoin properties as needed
            }
            for (int i = 0; i < state.exoObservations.nearestPlayer.Count; i++)
            {
                translatedState.Add(state.exoObservations.nearestPlayer[i].position.x);
                translatedState.Add(state.exoObservations.nearestPlayer[i].position.y);
                translatedState.Add(state.exoObservations.nearestPlayer[i].position.z);
                translatedState.Add(state.exoObservations.nearestPlayer[i].velocity.x);
                translatedState.Add(state.exoObservations.nearestPlayer[i].velocity.y);
                translatedState.Add(state.exoObservations.nearestPlayer[i].velocity.z);
                translatedState.Add(state.exoObservations.nearestPlayer[i].isDashing ? 1f : 0f);
                translatedState.Add(state.exoObservations.nearestPlayer[i].isJumping ? 1f : 0f);
                // Add other ExoPlayer properties as needed
            }

            // Translate EnvironmentObservations
            foreach (EnvironmentInterface.EnvironmentEdge edge in state.environmentObservations.localEdges)
            {
                translatedState.Add(edge.distance);
                translatedState.Add(edge.layerType);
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

        public static RewardBuffer GetRewardBuffer(StateParameters stateParameters, int elapsedSteps)
        {
            // Record current metrics
            return new RewardBuffer{
                numCoins = stateParameters.collectableManager.score,
                numPowerups = stateParameters.collectableManager.powerups,
                numDeath = stateParameters.deathManager.score,
                numKills = stateParameters.deathManager.kills,
                potential = Phi(stateParameters),
                elapsedSteps = elapsedSteps
            };
        }

        public static (float, RewardBuffer, bool, bool, int, bool) CalculateReward(RewardBuffer rewardBuffer, StateParameters stateParameters, RewardWeights rewardWeights, int elapsedSteps)
        {
            RewardBuffer newRewardBuffer = GetRewardBuffer(stateParameters, elapsedSteps);
            int coinReward = Mathf.Max(0, newRewardBuffer.numCoins - rewardBuffer.numCoins);
            int powerupReward = Mathf.Max(0, newRewardBuffer.numPowerups - rewardBuffer.numPowerups);
            int killReward = Mathf.Max(0, newRewardBuffer.numKills - rewardBuffer.numKills);
            bool deathFlag = newRewardBuffer.numDeath > rewardBuffer.numDeath;
            newRewardBuffer.coinsCollected = rewardBuffer.coinsCollected + coinReward;

            float baseReward = deathFlag ? rewardWeights.death : coinReward * rewardWeights.coin + powerupReward * rewardWeights.powerup;
            float killBonus = killReward * rewardWeights.kill;

            float phiNext = (coinReward > 0) ? 0f : newRewardBuffer.potential;
            float shaping = phiNext - rewardBuffer.potential;

            float totalReward = baseReward + killBonus + rewardWeights.stepPenalty + shaping;
            if (coinReward > 0 || killReward > 0 || powerupReward > 0) UnityEngine.Debug.Log($"[INFO] [B] total reward = {totalReward}, \ncoinReward = {coinReward}, \nkillReward = {killReward}, \npowerupReward = {powerupReward}");
            return (totalReward, newRewardBuffer, deathFlag, coinReward > 0, killReward, powerupReward > 0);
        }

        public static bool IsDone(bool doneFlag, StateParameters stateParameters)
        {
            UnityEngine.Debug.Log($"done flag? {doneFlag}");
            if (doneFlag) stateParameters.levelResetter.ResetLevel();
            else if (ExoInterface.GetNumCoins() == 0) {doneFlag = true; stateParameters.levelResetter.ResetLevel();}
            return doneFlag;
        }

        static float Phi(StateParameters p)
        {
            const float maxDist = 10f; // TODO: set maxDist to level size
            float d = ExoInterface.GetRawDistanceToClosestCoin(p.player);
            return -p.shapingScale * Mathf.Clamp01(d / maxDist);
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