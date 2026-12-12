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

        public struct ExoRamp
        {
            public Vector3 position;
            public float height;
            public Vector3 direction;
            public float rise;
        }

        // Define a struct to customizably store all environmental obervation values.
        public struct ExoObservations
        {
            public List<ExoObj> nearestCoin;
            public List<ExoPlayer> nearestPlayer;
            public List<ExoObj> nearestPowerup;
            public List<ExoRamp> nearestRamp;
        }

        public static ExoObservations GetExoObservations(Rigidbody player, int radius = 10)
        {
            ExoObservations observations = new ExoObservations
            {
                nearestCoin = GetDistanceToClosestCoin(player, radius), // Placeholder, replace with actual nearest entities calculation
                nearestPlayer = new List<ExoPlayer>{ GetClosestPlayerInfo(player, radius) }, // Placeholder, replace with actual nearest entities calculation
                nearestPowerup = new List<ExoObj> { GetDistanceToClosestPowerup(player, radius) },
                nearestRamp = new List<ExoRamp> { GetDistanceToClosestRamp(player, radius) }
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

        private static List<ExoObj> GetDistanceToClosestCoin(Rigidbody player, int radius = 10)
        {
            // TODO: Add nearest N tracking
            Vector3 minDistHigh = Vector3.zero;
            float minDistanceSqrHigh = float.MaxValue;
            Vector3 minDistLow = Vector3.zero;
            float minDistanceSqrLow = float.MaxValue;
            foreach (BigCoin coin in BigCoin.Instance)
            {
                if (coin.gameObject.activeInHierarchy)
                {
                    Vector3 dist = coin.transform.position - player.position;                
                    float distSqr = dist.sqrMagnitude;
                    if (distSqr < minDistanceSqrHigh && dist.y >= minDistHigh.y)
                    {
                        minDistanceSqrHigh = distSqr;
                        minDistHigh = dist;
                    }
                    else if (distSqr < minDistanceSqrLow && dist.y < minDistHigh.y)
                    {
                        minDistanceSqrLow = distSqr;
                        minDistLow = dist;
                    }
                }
            }
            UnityEngine.Debug.DrawLine(player.position, player.position + minDistHigh, Color.orange, 0f);
            UnityEngine.Debug.DrawLine(player.position, player.position + minDistLow, Color.yellow, 0f);

            Vector3 flatHigh = new Vector3(minDistHigh.x, 0, minDistHigh.z);
            Vector3 dirHigh = flatHigh.normalized;
            Vector3 flatLow = new Vector3(minDistLow.x, 0, minDistLow.z);
            Vector3 dirLow = flatLow.normalized;
            return new List<ExoObj>
            {
                new ExoObj
                {
                    position = new Vector3(dirHigh.x, Mathf.Clamp01(flatHigh.magnitude / radius), dirHigh.z),
                    height = Mathf.Clamp(minDistHigh.y / radius, -1f, 1f)
                },
                new ExoObj
                {
                    position = new Vector3(dirLow.x, Mathf.Clamp01(flatLow.magnitude / radius), dirLow.z),
                    height = Mathf.Clamp(minDistLow.y / radius, -1f, 1f)
                }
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

        public static float GetRawDistanceToClosestPowerup(Rigidbody player)
        {
            float minSqr = float.MaxValue;
            foreach (BigUps powerup in BigUps.Instance)
                if (powerup.IsAvailable)
                    minSqr = Mathf.Min(minSqr, (powerup.transform.position - player.position).sqrMagnitude);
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
                if (!character.IsAlive) continue;
                // Skip this player, BigCharacter may be on the rigidbody's object, parent, child, or a sibling
                if (character.transform.IsChildOf(player.transform) || player.transform.IsChildOf(character.transform)) continue;
                if (character.Body == player) continue;

                Vector3 target = character.Body != null ? character.Body.position : character.transform.position;
                Vector3 dist = target - player.position;
                if (dist.sqrMagnitude < 1e-4f) continue; // Same spot as this player, almost certainly itself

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

        private static ExoRamp GetDistanceToClosestRamp(Rigidbody player, int radius = 10)
        {
            // TODO: Add nearest N tracking
            Vector3 minDist = Vector3.zero;
            float minDistanceSqr = float.MaxValue;
            BigRamp closest = null;
            foreach (BigRamp ramp in BigRamp.Instance)
            {
                if (!ramp.gameObject.activeInHierarchy) continue;
                Vector3 dist = ramp.transform.position - player.position;
                float distSqr = dist.sqrMagnitude;
                if (distSqr < minDistanceSqr)
                {
                    minDistanceSqr = distSqr;
                    minDist = dist;
                    closest = ramp;
                }
            }
            if (closest == null) return new ExoRamp(); // No ramps on this map, everything stays 0
            UnityEngine.Debug.DrawLine(player.position, player.position + minDist, Color.cyan, 0f);

            Vector3 flat = new Vector3(minDist.x, 0, minDist.z);
            Vector3 dir = flat.normalized;
            Vector3 rampDirection = closest.Direction;
            return new ExoRamp
            {
                position = new Vector3(dir.x, Mathf.Clamp01(flat.magnitude / radius), dir.z),
                height = Mathf.Clamp(minDist.y / radius, -1f, 1f),
                direction = new Vector2(rampDirection.x, rampDirection.z),
                rise = Mathf.Clamp(closest.rise / radius, -1f, 1f)
            };
        }
    }
}