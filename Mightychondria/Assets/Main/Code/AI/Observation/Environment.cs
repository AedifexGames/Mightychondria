using UnityEngine;

namespace Assets.Main.Code.AI.Observation
{
    public class EnvironmentInterface : MonoBehaviour
    {
        public Transform player;

        // Make the transforms being tracked dynamic to change at runtime, allowing for more flexibility in the environment.
        public Transform coin;

        // Define a struct to customizably store all environmental obervation values.
        public struct EnvironmentalObservations
        {
            public Vector3 velocity;
            public Vector3 acceleration;
            public Vector3 pathingHeuristic; 
            public List<float>[5] powerupEmbedding;
            public Mediator.ControllerOutput lastControllerOutput;
            public float mass;
            public List<float>[5] cooldowns;
        }

        public EnvironmentalObservations environmentalObservations;

        // Update is called once per frame
        void Update()
        {
            // TODO: Integrate Customizability and Observability features here
            // Conditionally update observation values in struct
            environmentalObservations.distanceToCoin = GetDistanceToCoin();
        }

        Vector3 GetDistanceToCoin()
        {
            // Check
            if (player == null || coin == null)
            {
                Debug.LogWarning("[WARNING] Player and/or coin reference has not been set. Distance to coin will be set to zero.");
                return Vector3.zero;
            }
            else
            {
                // Calculate distance
                return coin.position - player.position;
            }
        }
    }
}