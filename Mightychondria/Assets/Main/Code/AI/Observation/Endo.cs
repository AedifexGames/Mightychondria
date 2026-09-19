using UnityEngine;

namespace Assets.Main.Code.AI.Observation
{
    public class EndoInterface : MonoBehaviour
    {
        public Transform player;

        // Define a struct to customizably store all environmental obervation values.
        public struct EndoObservations
        {
            // Define all env observation values here
            public Vector3 distanceToCoin;
        }

        public EndoObservations endoObservations;

        // Update is called once per frame
        void Update()
        {
            // TODO: Integrate Customizability and Observability features here
            // Conditionally update observation values in struct
            endoObservations.distanceToCoin = GetPlayerMetric1();
        }

        Vector3 GetPlayerMetric1()
        {
            return Vector3.zero; // Placeholder implementation, replace with actual logic to calculate distance to coin
        }
    }
}