using UnityEngine;

namespace Assets.Main.Code.AI.Observation
{
    public class ExoInterface : MonoBehaviour
    {
        public Transform player;

        // Define a struct to customizably store all environmental obervation values.
        public struct ExoObservations
        {
            // Define all env observation values here
            public Vector3 distanceToCoin;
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