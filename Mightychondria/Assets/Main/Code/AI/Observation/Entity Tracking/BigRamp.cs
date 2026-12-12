using UnityEngine;

namespace AI.Observation.Entity_Tracking
{
    public class BigRamp : MultitonBehavior<BigRamp>
    {
        [Tooltip("Height gained from the base to the top of the ramp, in meters.")]
        public float rise = 2f;

        public Vector3 Direction => new Vector3(transform.forward.x, 0f, transform.forward.z).normalized; // Up the ramp, flattened

        public static int GetLiveCount()
        {
            int count = 0;
            foreach (BigRamp instance in instances)
            {
                if (instance.gameObject.activeInHierarchy) {count++;}
            }
            return count;
        }

        // Shows the base and the climb in the Scene view so placement is easy to check
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(transform.position, 0.25f);
            Gizmos.DrawLine(transform.position, transform.position + Direction * 2f + Vector3.up * rise);
        }
    }
}