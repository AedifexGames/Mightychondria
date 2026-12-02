using UnityEngine;
using System.Collections.Generic;
using AI.Observation.Entity_Tracking;
using Physics;

namespace AI.Observation
{
    public static class ExoInterface
    {
        public struct ExoObj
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
            public List<ExoObj> nearestCoin;
            public List<ExoPlayer> nearestPlayer;
            public List<ExoObj> nearestPowerup;
        }

        public static ExoObservations GetExoObservations(Rigidbody player, int radius = 10)
        {
            ExoObservations observations = new ExoObservations
            {
                nearestCoin = new List<ExoObj> { GetDistanceToClosestCoin(player, radius) }, // Placeholder, replace with actual nearest entities calculation
                nearestPlayer = new List<ExoPlayer>{ GetClosestPlayerInfo(player, radius) }, // Placeholder, replace with actual nearest entities calculation
                nearestPowerup = new List<ExoObj> { GetDistanceToClosestPowerup(player, radius) }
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

        private static ExoObj GetDistanceToClosestCoin(Rigidbody player, int radius = 10)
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
            return new ExoObj
            {
                position = new Vector3(dir.x, Mathf.Clamp01(flat.magnitude / radius), dir.z),
                height = Mathf.Clamp(minDist.y / radius, -1f, 1f)
            };
        }

        private static ExoObj GetDistanceToClosestPowerup(Rigidbody player, int radius = 10)
        {
            // TODO: Add nearest N tracking
            Vector3 minDist = Vector3.zero;
            float minDistanceSqr = float.MaxValue;
            foreach (BigUps powerup in BigUps.Instance)
            {
                if (powerup.IsAvailable)
                {
                    Vector3 dist = powerup.transform.position - player.position;                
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
            return new ExoObj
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
            BigCharacter self = player.GetComponent<BigCharacter>();
            foreach (BigCharacter character in BigCharacter.Instance)
            {
                if (character != self && character.IsAlive)
                {
                    Vector3 dist = character.transform.position - player.position;                
                    float distSqr = dist.sqrMagnitude;
                    if (distSqr < minDistanceSqr)
                    {
                        minDistanceSqr = distSqr;
                        minDist = dist;
                        velocity = character.Body != null ? character.Body.linearVelocity : Vector3.zero;
                        isDashing = character.Forces != null && character.Forces.HasForce("Dash");
                        isJumping = character.Forces != null && character.Forces.HasForce("Jump");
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