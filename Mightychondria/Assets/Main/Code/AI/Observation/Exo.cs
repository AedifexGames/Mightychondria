using UnityEngine;
using System.Collections.Generic;
using AI.Observation.Entity_Tracking;
using UnityEngine.UIElements;

namespace AI.Observation
{
    public static class ExoInterface
    {
        public struct ExoEntity
        {
            // Relative to the player
            public Vector3 position;
            // public Vector3 velocity;
            // public float[] powerupEmbedding;
            // public (int, int, int) entityTypeID;
            // public float dangerRating;
        }

        // Define a struct to customizably store all environmental obervation values.
        public struct ExoObservations
        {
            public List<ExoEntity> nearestEntities;
        }

        public static ExoObservations GetExoObservations(Rigidbody player, int radius = 10)
        {
            ExoObservations observations = new ExoObservations
            {
                nearestEntities = new List<ExoEntity>(new ExoEntity[] { new ExoEntity { position = GetDistanceToClosestCoin(player, radius) } }), // Placeholder, replace with actual nearest entities calculation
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

        private static Vector3 GetDistanceToClosestCoin(Rigidbody player, int radius = 10)
        {
            // TODO: Add nearest N tracking
            Vector3 minDist = Vector3.zero;
            float minDistanceSqr = float.MaxValue;
            foreach (BigCoin coin in BigCoin.Instance)
            {
                if (coin.gameObject.activeInHierarchy)
                {
                    Vector3 dist = coin.transform.position - player.position;                
                    float distSqr = dist.sqrMagnitude;
                    if (distSqr < minDistanceSqr)
                    {
                        minDistanceSqr = distSqr;
                        minDist = dist;
                    }
                }
            }
            UnityEngine.Debug.DrawLine(player.position, player.position + minDist, Color.orange, 0f);
            float normX = (minDist.x > radius) ? 1f : Mathf.Clamp(minDist.x / radius, -1f, 1f);
            float normY = (minDist.y > radius) ? 1f : Mathf.Clamp(minDist.y / radius, -1f, 1f);
            float normZ = (minDist.z > radius) ? 1f : Mathf.Clamp(minDist.z / radius, -1f, 1f);
            return new Vector3(normX, normY, normZ);
        }

        public static int GetNumCoins()
        {
            return BigCoin.GetLiveCount();
        }

        public static float GetRawDistanceToClosestCoin(Rigidbody player)
        {
            float minSqr = float.MaxValue;
            foreach (BigCoin coin in BigCoin.Instance)
                if (coin.gameObject.activeInHierarchy)
                    minSqr = Mathf.Min(minSqr, (coin.transform.position - player.position).sqrMagnitude);
            return minSqr == float.MaxValue ? 0f : Mathf.Sqrt(minSqr);
        }

        // TODO: Use BigX to track additional entities in the environment
        // TODO: Detect when a specific event happens to those entities (death, collection, etc) to give a reward signal
    }
}