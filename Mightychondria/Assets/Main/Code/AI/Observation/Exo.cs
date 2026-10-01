using UnityEngine;

namespace Assets.Main.Code.AI.Observation
{
    public class ExoInterface : MonoBehaviour
    {
        public Transform player;

        // Define a struct to customizably store all environmental obervation values.
        public struct ExoObservations
        {
            public Vector3 velocity;
            public Vector3 acceleration;
            public Vector3 pathingHeuristic; 
            public List<float>[5] powerupEmbedding;
            public Mediator.ControllerOutput lastControllerOutput;
            public float mass;
            public List<float>[5] cooldowns;
        }

        public ExoObservations exoObservations;

        // Update is called once per frame
        void Update()
        {
            // TODO: Integrate Customizability and Observability features here
            // Conditionally update observation values in struct
            exoObservations.distanceToCoin = GetObjectMetric1();
        }

        Vector3 GetObjectMetric1()
        {
            return Vector3.zero; // Placeholder implementation, replace with actual logic to calculate distance to coin
        }
    }
}