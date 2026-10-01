using UnityEngine;
using Assets.Main.Code.AI.Observation;

namespace Assets.Main.Code.AI.Observation
{

    public class EndoInterface : MonoBehaviour
    {
        public Transform player;

        // Define a struct to customizably store all environmental obervation values.
        public struct EndoObservations
        {
            public Vector3 velocity;
            public Vector3 acceleration;
            public Vector3 pathingHeuristic; 
            public List<float>[5] powerupEmbedding;
            public Mediator.ControllerOutput lastControllerOutput;
            public float mass;
            public List<float>[5] cooldowns;
        }

        // Update is called once per frame
        public EndoObservations GetEndoObservations()
        {
            EndoObservations observations = new EndoObservations
            {
                velocity = GetVelocity(), // Placeholder, replace with actual velocity calculation
                acceleration = GetAcceleration(), // Placeholder, replace with actual acceleration calculation
                pathingHeuristic = GetPathingHeuristic(), // Placeholder, replace with actual pathing heuristic calculation
                powerupEmbedding = GetPowerupEmbedding(), // Placeholder, replace with actual powerup embedding
                lastControllerOutput = new Mediator.ControllerOutput(), // Placeholder, replace with actual last controller output
                mass = GetMass(), // Placeholder, replace with actual mass
                cooldowns = GetCooldowns(), // Placeholder, replace with actual cooldowns
            };

            return observations;
        }

        // TODO: Implement actual observation calculations for the Endo agent.

        Vector3 GetVelocity()
        {
            return Vector3.zero; // Placeholder, replace with actual velocity calculation
        }

        Vector3 GetAcceleration()
        {
            return Vector3.zero; // Placeholder, replace with actual acceleration calculation
        }

        Vector3 GetPathingHeuristic()
        {
            return Vector3.zero; // Placeholder, replace with actual pathing heuristic calculation
        }

        List<float>[5] GetPowerupEmbedding()
        {
            return new List<float>(); // Placeholder, replace with actual powerup embedding calculation
        }

        List<float> GetCooldowns()
        {
            return new List<float>(); // Placeholder, replace with actual cooldowns calculation
        }

        float GetMass()
        {
            return 1f; // Placeholder, replace with actual mass calculation
        }
    }
}