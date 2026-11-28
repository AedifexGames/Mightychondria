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
        public int numDeath;
        public float potential;
        public int elapsedSteps;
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
                numDeath = stateParameters.deathManager.score,
                potential = Phi(stateParameters),
                elapsedSteps = elapsedSteps
            };
        }

        public static (float, RewardBuffer, bool, bool, bool) CalculateReward(RewardBuffer rewardBuffer, StateParameters stateParameters, float gamma, int numStationary, int elapsedSteps, List<UnityEngine.Vector2> directionBuffer, int maxEpoch)
        {
            RewardBuffer newRewardBuffer = GetRewardBuffer(stateParameters, elapsedSteps);
            float coinReward = (float)(newRewardBuffer.numCoins - rewardBuffer.numCoins);
            if (coinReward > 0) newRewardBuffer.coinsCollected++;

            if (coinReward > 0) UnityEngine.Debug.Log($"[INFO] [B] Coin reward: {coinReward}, \ncoins = {ExoInterface.GetNumCoins()}");
            newRewardBuffer.coinsCollected = rewardBuffer.coinsCollected + (coinReward > 0 ? 1 : 0);

            float deathReward = (float)(rewardBuffer.numDeath - newRewardBuffer.numDeath);
            bool deathFlag = newRewardBuffer.numDeath > rewardBuffer.numDeath;

            bool allCollected = newRewardBuffer.coinsCollected == BigCoin.Instance.Count;
            UnityEngine.Debug.Log($"Past max epoch length? {elapsedSteps >= maxEpoch} based on {elapsedSteps} >= {maxEpoch}");
            bool terminal = IsDone(deathFlag, stateParameters) || (allCollected && !deathFlag);
            bool truncated = !terminal && elapsedSteps >= maxEpoch;
            if (truncated) stateParameters.levelResetter.ResetLevel();

            float baseReward = deathFlag ? -5f : coinReward * 5f; // can use ExoInterface.GetNumCoins()
            float completion = (allCollected && !deathFlag) ? 10f : 0f;

            float phiNext = (coinReward > 0) ? 0f : newRewardBuffer.potential;
            float shaping = phiNext - rewardBuffer.potential;

            // float push = (numStationary >= 5) ? Mathf.Clamp(-numStationary * 0.1f, -1f, 0f) : 0f;

            // float directionalVariance = CircularVariance(directionBuffer);
            // float pull = (directionalVariance > 0.85) ? Mathf.Clamp(-directionalVariance, -1, 0) : 0f;

            float totalReward = baseReward + completion + -0.01f + shaping; // + push + pull
            // if (coinFlag || doneFlag) UnityEngine.Debug.Log($"[INFO] [B] Reward values: \ncoinReward = {coinReward}, \ncoins = {ExoInterface.GetNumCoins()}, \ndeathReward = {deathReward}, \ntotalReward = {totalReward}, \ndoneFlag = {doneFlag}");
            if (coinReward > 0) UnityEngine.Debug.Log($"[INFO] [B] total reward = {totalReward}, \ncoinReward = {coinReward}"); // \nshaping = {shaping}, \npush = {push}, \npull = {pull}, \ndirectionalVariance = {directionalVariance}
            return (totalReward, newRewardBuffer, terminal, truncated, coinReward > 0);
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