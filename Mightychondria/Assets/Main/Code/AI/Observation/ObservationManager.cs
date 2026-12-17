using UnityEngine;
using Unity.Collections;
using System.Collections.Generic;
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
        public float potentialTarget;
        public float potentialKill; // for tracking
        public float enemyDistance;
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

    // Where each feature sits in the translated state (raw observation) and in the model input built from it
    // Raw:   [base features][own powerups P][teammate powerups P][opponent powerups P]
    // Model: [base features][own embedding D][teammate embedding D][opponent embedding D]
    public readonly struct ObservationLayout
    {
        public const int EndoSize = 5;            // velocity xyz, dashing, jumping
        public const int CoinStart = EndoSize;    // high coin then low coin
        public const int CoinFeatures = 4;
        public const int NumCoins = 2;
        public const int PowerupLocationFeatures = 4;
        public const int PlayerFeatures = 9;      // exists, position xyz, velocity xyz, dashing, jumping
        public const int TeammateStart = CoinStart + NumCoins * CoinFeatures + PowerupLocationFeatures;
        public const int OpponentStart = TeammateStart + PlayerFeatures;
        public const int RampFeatures = 7;
        public const int EdgeFeatures = 2;
        public const int PowerupGroups = 3;       // own, teammate, opponent
        public const int FixedSize = OpponentStart + PlayerFeatures + RampFeatures;

        public readonly int EdgeCount;
        public readonly int PowerupSlots;
        public readonly int EmbeddingSize;

        public ObservationLayout(int edgeCount, int powerupSlots, int embeddingSize)
        {
            EdgeCount = edgeCount;
            PowerupSlots = powerupSlots;
            EmbeddingSize = embeddingSize;
        }

        public static ObservationLayout FromRays(int rayCastCount, int powerupSlots, int embeddingSize)
        {
            return new ObservationLayout(EnvironmentInterface.CountEdges(rayCastCount), powerupSlots, embeddingSize);
        }

        public int BaseSize => FixedSize + EdgeFeatures * EdgeCount;
        public int RawSize => BaseSize + PowerupGroups * PowerupSlots;
        public int ModelInputSize => BaseSize + PowerupGroups * EmbeddingSize;
        public int PowerupStart(int group) => BaseSize + group * PowerupSlots;
        public int EmbeddingStart(int group) => BaseSize + group * EmbeddingSize;

        public override string ToString() =>
            $"base {BaseSize} ({FixedSize} fixed + {EdgeCount} edges x {EdgeFeatures}), powerups {PowerupGroups} x {PowerupSlots} -> embeddings {PowerupGroups} x {EmbeddingSize}, raw {RawSize}, model input {ModelInputSize}";
    }

    public static class ObservationManager
    {
        public static State GetState(StateParameters stateParameters)
        {
            return new State
            {
                endoObservation = EndoInterface.GetEndoObservations(stateParameters.player),
                exoObservations = ExoInterface.GetExoObservations(stateParameters.player, Mathf.Max(1, stateParameters.radius)),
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
            }
            for (int i = 0; i < state.exoObservations.nearestPowerup.Count; i++)
            {
                translatedState.Add(state.exoObservations.nearestPowerup[i].position.x);
                translatedState.Add(state.exoObservations.nearestPowerup[i].position.y);
                translatedState.Add(state.exoObservations.nearestPowerup[i].position.z);
                translatedState.Add(state.exoObservations.nearestPowerup[i].height);
            }

            AddPlayer(translatedState, state.exoObservations.nearestTeammate);
            AddPlayer(translatedState, state.exoObservations.nearestOpponent);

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

            // Powerups last, SACTrainer swaps each block for its learned embedding
            AddPowerups(translatedState, state.endoObservation.powerups);
            AddPowerups(translatedState, state.exoObservations.nearestTeammate.powerups);
            AddPowerups(translatedState, state.exoObservations.nearestOpponent.powerups);

            return translatedState;
        }

        private static void AddPlayer(List<float> translatedState, ExoInterface.ExoPlayer player)
        {
            translatedState.Add(player.exists ? 1f : 0f);
            translatedState.Add(player.position.x);
            translatedState.Add(player.position.y);
            translatedState.Add(player.position.z);
            translatedState.Add(player.velocity.x);
            translatedState.Add(player.velocity.y);
            translatedState.Add(player.velocity.z);
            translatedState.Add(player.isDashing ? 1f : 0f);
            translatedState.Add(player.isJumping ? 1f : 0f);
        }

        private static void AddPowerups(List<float> translatedState, float[] powerups)
        {
            int size = PowerupVocabulary.Size;
            for (int i = 0; i < size; i++) translatedState.Add(powerups != null && i < powerups.Length ? powerups[i] : 0f);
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
                potentialTarget = PhiTarget(stateParameters),
                potentialKill = PhiKill(stateParameters),
                enemyDistance = ExoInterface.GetRawDistanceToClosestEnemy(stateParameters.player),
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

            float phiNext = (coinReward > 0 || powerupReward > 0 || killReward > 0) ? 0f : newRewardBuffer.potentialTarget;
            float shaping = deathFlag ? 0f : phiNext - rewardBuffer.potentialTarget;

            float totalReward = baseReward + killBonus + splitBonus + elevationBonus + rewardWeights.stepPenalty + shaping;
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
            if (stateParameters.levelResetter == null) return doneFlag || ExoInterface.GetNumCoins() == 0; // Rounds are reset by MapCurriculum
            if (doneFlag) stateParameters.levelResetter.ResetLevel();
            else if (ExoInterface.GetNumCoins() == 0) {doneFlag = true; stateParameters.levelResetter.ResetLevel();}
            return doneFlag;
        }

        static float PhiCoin(StateParameters p)
        {
            float maxDist = p.radius;
            float d = ExoInterface.GetRawDistanceToClosestCoin(p.player);
            return -p.shapingScale * Mathf.Clamp01(d / maxDist);
        }

        static float PhiPowerup(StateParameters p)
        {
            float maxDist = p.radius;
            float d = ExoInterface.GetRawDistanceToClosestPowerup(p.player);
            return -p.shapingScale * Mathf.Clamp01(d / maxDist);
        }

        static float PhiKill(StateParameters p)
        {
            float maxDist = p.radius;
            float d = ExoInterface.GetRawDistanceToClosestEnemy(p.player);
            return -p.shapingScale * Mathf.Clamp01(d / maxDist);
        }

        static float PhiTarget(StateParameters p)
        {
             float maxDist = p.radius;           
            const float powerupPreference = 0.7f;
            const float enemyPreference = 0.5f;

            float best = float.PositiveInfinity;
            foreach (BigCoin coin in BigCoin.Instance)
                if (coin.gameObject.activeInHierarchy) best = Mathf.Min(best, Vector3.Distance(coin.transform.position, p.player.position));
            foreach (BigUps powerup in BigUps.Instance)
                if (powerup.IsAvailable) best = Mathf.Min(best, powerupPreference * Vector3.Distance(powerup.transform.position, p.player.position));

            float enemy = ExoInterface.GetRawDistanceToClosestEnemy(p.player);
            if (enemy > 0f) best = Mathf.Min(best, enemyPreference * enemy); // 0 means no live enemy

            return float.IsInfinity(best) ? 0f : -p.shapingScale * Mathf.Clamp01(best / maxDist);
        }
    }
}
