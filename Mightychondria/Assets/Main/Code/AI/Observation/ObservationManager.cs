using UnityEngine;
using Unity.Collections;
using System.Collections.Generic;

namespace AI.Observation
{
    public struct RewardBuffer
    {
        public int numCoins;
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

            return translatedState;
        }

        public static List<float> StateActionPair(List<float> translatedState, float[] action)
        {
            List<float> translatedStateActionPair = new List<float>(translatedState);
            translatedStateActionPair.AddRange(action);
            return translatedStateActionPair;
        }

        public static RewardBuffer GetRewardBuffer()
        {
            return new RewardBuffer{
                numCoins = ExoInterface.GetNumCoins()
            };
        }

        public static (float, RewardBuffer) CalculateReward(RewardBuffer rewardBuffer)
        {
            // TODO: Implement reward calculation logic here
            RewardBuffer newRewardBuffer = GetRewardBuffer();
            float coinReward = (float)(rewardBuffer.numCoins - newRewardBuffer.numCoins);
            return (coinReward, newRewardBuffer);
        }

        public static bool IsDone(State state)
        {
            // TODO: Implement logic to determine if the state is terminal
            return false;
        }
    }
}