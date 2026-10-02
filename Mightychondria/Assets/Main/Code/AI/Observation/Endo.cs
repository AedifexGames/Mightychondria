using UnityEngine;
using Assets.Main.Code.AI.Observation;
using System.Collections.Generic;
using Assets.Main.Code.AI.Controller;

namespace Assets.Main.Code.AI.Observation
{

    public static class EndoInterface
    {

        // Define a struct to customizably store all environmental obervation values.
        public struct EndoObservations
        {
            public Vector3 velocity;
            // public Vector3 acceleration;
            public Vector3 pathingHeuristic; 
            public List<float> powerupEmbedding;
            public Mediator.ControllerOutput lastControllerOutput;
            public float mass;
            public List<float> cooldowns;
        }

        // Update is called once per frame
        public static EndoObservations GetEndoObservations(Rigidbody player)
        {
            EndoObservations observations = new EndoObservations
            {
                velocity = GetVelocity(player), // Placeholder, replace with actual velocity calculation
                // acceleration = GetAcceleration(), // Placewdholder, replace with actual acceleration calculation
                // pathingHeuristic = GetPathingHeuristic(), // Placeholder, replace with actual pathing heuristic calculation
                // powerupEmbedding = GetPowerupEmbedding(), // Placeholder, replace with actual powerup embedding
                lastControllerOutput = new Mediator.ControllerOutput(), // Placeholder, replace with actual last controller output
                // mass = GetMass(), // Placeholder, replace with actual mass
                // cooldowns = GetCooldowns(), // Placeholder, replace with actual cooldowns
            };

            return observations;
        }

        // TODO: Implement actual observation calculations for the Endo agent.

        static Vector3 GetVelocity(Rigidbody player)
        {
            return player.linearVelocity; // Placeholder, replace with actual velocity calculation
        }

        // Vector3 GetPathingHeuristic()
        // {
        //     return Vector3.zero; // Placeholder, replace with actual pathing heuristic calculation
        // }

        // List<float> GetPowerupEmbedding()
        // {
        //     return new List<float>(); // Placeholder, replace with actual powerup embedding calculation
        // }

        // List<float> GetCooldowns()
        // {
        //     return new List<float>(); // Placeholder, replace with actual cooldowns calculation
        // }

        // float GetMass()
        // {
        //     return 1f; // Placeholder, replace with actual mass calculation
        // }
    }
}