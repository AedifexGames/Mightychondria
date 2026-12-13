using UnityEngine;
using Physics;

namespace AI.Observation
{

    public static class EndoInterface
    {

        // Define a struct to customizably store all environmental obervation values.
        public struct EndoObservations
        {
            public Vector3 velocity;
            // public Vector3 acceleration;
            // public Vector3 pathingHeuristic; 
            public float[] powerups;
            // public float mass;
            // public float[] cooldowns;
            public bool isDashing;
            public bool isJumping;
        }

        // Update is called once per frame
        public static EndoObservations GetEndoObservations(Rigidbody player)
        {
            RigidbodyManager forces = player.GetComponent<RigidbodyManager>();
            CollectableManager collector = player.GetComponent<CollectableManager>();
            EndoObservations observations = new EndoObservations
            {
                velocity = GetVelocity(player), // Placeholder, replace with actual velocity calculation
                // acceleration = GetAcceleration(), // Placewdholder, replace with actual acceleration calculation
                // pathingHeuristic = GetPathingHeuristic(), // Placeholder, replace with actual pathing heuristic calculation
                powerups = PowerupVocabulary.Encode(collector != null ? collector.HeldPowerups : null),
                // mass = GetMass(), // Placeholder, replace with actual mass
                // cooldowns = GetCooldowns(), // Placeholder, replace with actual cooldowns
                isDashing = forces != null && forces.HasForce("Dash"),
                isJumping = forces != null && forces.HasForce("Jump")
            };

            return observations;
        }

        // TODO: Implement actual observation calculations for the Endo agent.
        
        public const float VelocityScale = 10f; // Shared with ExoInterface so own and other players' velocities match

        static Vector3 GetVelocity(Rigidbody player)
        {
            float x = Mathf.Clamp(player.linearVelocity.x / VelocityScale, -10, 10); // TODO: make these flexible
            float y = Mathf.Clamp(player.linearVelocity.y / VelocityScale, -10, 10);
            float z = Mathf.Clamp(player.linearVelocity.z / VelocityScale, -10, 10);
            return new Vector3(x, y, z); // Placeholder, replace with actual velocity calculation
        }

        // Vector3 GetPathingHeuristic()
        // {
        //     return Vector3.zero; // Placeholder, replace with actual pathing heuristic calculation
        // }

        // float[] GetPowerupEmbedding()
        // {
        //     return new float[0]; // Placeholder, replace with actual powerup embedding calculation
        // }

        // float[] GetCooldowns()
        // {
        //     return new float[0]; // Placeholder, replace with actual cooldowns calculation
        // }

        // float GetMass()
        // {
        //     return 1f; // Placeholder, replace with actual mass calculation
        // }
    }
}