using UnityEngine;
using System.Collections.Generic;
using Assets.Main.Code.AI.Observation.Entity_Tracking;
using UnityEngine.UIElements;

namespace Assets.Main.Code.AI.Observation
{
    public class ExoInterface : MonoBehaviour
    {
        public Transform player;

        public struct ExoEntity
        {
            // Relative to the player
            public Vector3 position;
            // public Vector3 velocity;
            // public List<float> powerupEmbedding;
            // public (int, int, int) entityTypeID;
            // public float dangerRating;
        }

        // Define a struct to customizably store all environmental obervation values.
        public struct ExoObservations
        {
            public List<ExoEntity> nearestEntities;
        }

        public ExoObservations GetExoObservations()
        {
            ExoObservations observations = new ExoObservations
            {
                nearestEntities = new List<ExoEntity>(new ExoEntity[] { new ExoEntity { position = GetDistanceToClosestCoin() } }), // Placeholder, replace with actual nearest entities calculation
            };

            return observations;
        }
        // private List<ExoEntity> GetNearestEntities()
        // {
        //     // Placeholder implementation, replace with actual nearest entities calculation
        //     return new List<ExoEntity>();
        // }

        // private List<ExoEntity> GetExoEntities()
        // {
        //     // Placeholder implementation, replace with actual exo entities calculation
        //     return new List<ExoEntity>();
        // }

        private Vector3 GetDistanceToClosestCoin()
        {
            Vector3 minDist = Vector3.zero;
            float minDistanceSqr = float.MaxValue;
            foreach (BigCoin coin in BigCoin.Instance)
            {
                Vector3 dist = coin.transform.position - player.position;
                float distSqr = dist.sqrMagnitude;
                if (distSqr < minDistanceSqr)
                {
                    minDistanceSqr = distSqr;
                    minDist = dist;
                }
            }
            return minDist;
        }
    }
}