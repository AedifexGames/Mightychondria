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
        public int numSplits;
        public float elevation;
        public float potentialCoin;
        public float potentialPowerup;
        public int elapsedSteps;
    }
    [System.Serializable]
    public class RewardWeights
    {
        public float coin = 1f;
        public float powerup = 5f;
        public float kill = 5f;
        public float death = -5f;
        public float completion = 30f;
        public float lastStanding = 10f;
        public float stepPenalty = -0.01f;
        public float split = 2f;
        public float elevationGain = 1f; 
        public float elevationHold = 0.002f; 
        public float elevationRange = 5f;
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
        public float baseElevation;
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
                // Add other ExoPowerup properties as needed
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
            // UnityEngine.Debug.Log($"[INFO] nearestPlayer... pos x={translatedState[^8]}, pos y={translatedState[^7]}, pos z={translatedState[^6]}, vel x={translatedState[^5]}, vel y={translatedState[^4]}, vel z={translatedState[^3]}, isDashing={translatedState[^2]}, isJumping={translatedState[^1]}");

            for (int i = 0; i < state.exoObservations.nearestRamp.Count; i++)
            {
                translatedState.Add(state.exoObservations.nearestRamp[i].position.x);
                translatedState.Add(state.exoObservations.nearestRamp[i].position.y);
                translatedState.Add(state.exoObservations.nearestRamp[i].position.z);
                translatedState.Add(state.exoObservations.nearestRamp[i].height);
                translatedState.Add(state.exoObservations.nearestRamp[i].direction.x);
                translatedState.Add(state.exoObservations.nearestRamp[i].direction.y);
                translatedState.Add(state.exoObservations.nearestRamp[i].rise);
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
                numSplits = stateParameters.collectableManager.splits,
                elevation = GetGroundHeight(stateParameters),
                potentialCoin = PhiCoin(stateParameters),
                potentialPowerup = PhiPowerup(stateParameters),
                elapsedSteps = elapsedSteps
            };
        }

        public static (float, RewardBuffer, bool, bool, int, bool, int) CalculateReward(RewardBuffer rewardBuffer, StateParameters stateParameters, RewardWeights rewardWeights, int elapsedSteps)
        {
            RewardBuffer newRewardBuffer = GetRewardBuffer(stateParameters, elapsedSteps);
            int coinReward = Mathf.Max(0, newRewardBuffer.numCoins - rewardBuffer.numCoins);
            int powerupReward = Mathf.Max(0, newRewardBuffer.numPowerups - rewardBuffer.numPowerups);
            int killReward = Mathf.Max(0, newRewardBuffer.numKills - rewardBuffer.numKills);
            int splitReward = Mathf.Max(0, newRewardBuffer.numSplits - rewardBuffer.numSplits);
            bool deathFlag = newRewardBuffer.numDeath > rewardBuffer.numDeath;
            newRewardBuffer.coinsCollected = rewardBuffer.coinsCollected + coinReward;

            // Nothing below (falling, off an edge), keep the last ground height
            if (float.IsNaN(newRewardBuffer.elevation)) newRewardBuffer.elevation = rewardBuffer.elevation;

            float baseReward = deathFlag ? rewardWeights.death : coinReward * rewardWeights.coin + powerupReward * rewardWeights.powerup;
            float killBonus = killReward * rewardWeights.kill;
            float splitBonus = splitReward * rewardWeights.split;

            float elevationPrev = NormalizedElevation(rewardBuffer.elevation, stateParameters, rewardWeights);
            float elevationNext = NormalizedElevation(newRewardBuffer.elevation, stateParameters, rewardWeights);
            float elevationBonus = deathFlag ? 0f : rewardWeights.elevationGain * (elevationNext - elevationPrev) + rewardWeights.elevationHold * elevationNext;

            float phiNextCoin = (coinReward > 0) ? 0f : newRewardBuffer.potentialCoin;
            float shapingCoin = phiNextCoin - rewardBuffer.potentialCoin;

            float phiNextPowerup = (powerupReward > 0) ? 0f : newRewardBuffer.potentialPowerup;
            float shapingPowerup = phiNextPowerup - rewardBuffer.potentialPowerup;

            float totalReward = baseReward + killBonus + splitBonus + elevationBonus + rewardWeights.stepPenalty + shapingCoin + shapingPowerup;
            // if (coinReward > 0 || killReward > 0 || powerupReward > 0 || splitReward > 0) UnityEngine.Debug.Log($"[INFO] [B] total reward = {totalReward}, \ncoinReward = {coinReward}, \nkillReward = {killReward}, \npowerupReward = {powerupReward}, \nsplitReward = {splitReward}");
            return (totalReward, newRewardBuffer, deathFlag, coinReward > 0, killReward, powerupReward > 0, splitReward);
        }

        public static float GetGroundHeight(StateParameters stateParameters)
        {
            if (UnityEngine.Physics.Raycast(stateParameters.player.position, UnityEngine.Vector3.down, out RaycastHit hit, 50f, LayerMask.GetMask("Ground"), QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return float.NaN;
        }

        static float NormalizedElevation(float elevation, StateParameters stateParameters, RewardWeights rewardWeights)
        {
            if (float.IsNaN(elevation)) return 0f;
            return Mathf.Clamp((elevation - stateParameters.baseElevation) / Mathf.Max(rewardWeights.elevationRange, 0.01f), -1f, 1f);
        }

        public static bool IsDone(bool doneFlag, StateParameters stateParameters)
        {
            UnityEngine.Debug.Log($"done flag? {doneFlag}");
            if (doneFlag) stateParameters.levelResetter.ResetLevel();
            else if (ExoInterface.GetNumCoins() == 0) {doneFlag = true; stateParameters.levelResetter.ResetLevel();}
            return doneFlag;
        }

        static float PhiCoin(StateParameters p)
        {
            const float maxDist = 10f; // TODO: set maxDist to level size
            float d = ExoInterface.GetRawDistanceToClosestCoin(p.player);
            return -p.shapingScale * Mathf.Clamp01(d / maxDist);
        }

        static float PhiPowerup(StateParameters p)
        {
            const float maxDist = 10f; // TODO: set maxDist to level size
            float d = ExoInterface.GetRawDistanceToClosestPowerup(p.player);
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