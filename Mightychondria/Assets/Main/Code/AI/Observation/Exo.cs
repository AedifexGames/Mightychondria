using UnityEngine;
using System.Collections.Generic;
using AI.Observation.Entity_Tracking;
using Physics;

namespace AI.Observation
{
    public static class ExoInterface
    {
        public struct ExoCoin
        {
            // Relative to the player
            public Vector3 position;
            public float height;
            // public Vector3 velocity;
            // public float[] powerupEmbedding;
            // public (int, int, int) entityTypeID;
            // public float dangerRating;
        }

        public struct ExoPlayer
        {
            public Vector3 position;
            public Vector3 velocity;
            public bool isDashing;
            public bool isJumping;
        }

        // Define a struct to customizably store all environmental obervation values.
        public struct ExoObservations
        {
            public List<ExoCoin> nearestCoin;
            public List<ExoPlayer> nearestPlayer;
        }

        public static ExoObservations GetExoObservations(Rigidbody player, int radius = 10)
        {
            ExoObservations observations = new ExoObservations
            {
                nearestCoin = new List<ExoCoin> {GetDistanceToClosestCoin(player, radius) }, // Placeholder, replace with actual nearest entities calculation
                nearestPlayer = new List<ExoPlayer>(new ExoPlayer[] { GetClosestPlayerInfo(player, radius) }), // Placeholder, replace with actual nearest entities calculation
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

        private static ExoCoin GetDistanceToClosestCoin(Rigidbody player, int radius = 10)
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

            Vector3 flat = new Vector3(minDist.x, 0, minDist.z);
            Vector3 dir = flat.normalized;
            return new ExoCoin
            {
                position = new Vector3(dir.x, Mathf.Clamp01(flat.magnitude / radius), dir.z),
                height = Mathf.Clamp(minDist.y / radius, -1f, 1f)
            };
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

        private static Vector3 NormalizeVectorToRadius(Vector3 vector, int radius)
        {
            return new Vector3(
                Mathf.Clamp(vector.x / radius, -1f, 1f),
                Mathf.Clamp(vector.y / radius, -1f, 1f),
                Mathf.Clamp(vector.z / radius, -1f, 1f)
            );
        }

        private static ExoPlayer GetClosestPlayerInfo(Rigidbody player, int radius = 10)
        {
            // TODO: Add nearest N tracking
            Vector3 minDist = Vector3.zero;
            float minDistanceSqr = float.MaxValue;
            Vector3 velocity = Vector3.zero;
            bool isDashing = false;
            bool isJumping = false;
            if (BigCharacter.Instance == null)
            {
                return new ExoPlayer
                {
                    position = Vector3.zero,
                    velocity = Vector3.zero,
                    isDashing = false,
                    isJumping = false
                };
            }
            foreach (BigCharacter character in BigCharacter.Instance)
            {
                if (character.gameObject.activeInHierarchy && character != player.GetComponent<BigCharacter>())
                {
                    Vector3 dist = character.transform.position - player.position;                
                    float distSqr = dist.sqrMagnitude;
                    if (distSqr < minDistanceSqr)
                    {
                        minDistanceSqr = distSqr;
                        minDist = dist;
                        velocity = character.GetComponent<Rigidbody>().linearVelocity;
                        isDashing = character.GetComponent<RigidbodyManager>().HasForce("Dash");
                        isJumping = character.GetComponent<RigidbodyManager>().HasForce("Jump");
                    }
                }
            }
            UnityEngine.Debug.DrawLine(player.position, player.position + minDist, Color.orange, 0f);
            ExoPlayer closestPlayer = new ExoPlayer
            {
                position = NormalizeVectorToRadius(minDist, radius),
                velocity = NormalizeVectorToRadius(velocity, 1),
                isDashing = isDashing,
                isJumping = isJumping
            };
            return closestPlayer; // TODO: Make velocity normalization flexible
        }
    }
}