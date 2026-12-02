using UnityEngine;

namespace AI.Observation.Entity_Tracking
{
    public class BigUps : MultitonBehavior<BigUps>
    {
        public bool IsAvailable => gameObject.activeInHierarchy;
        public static int GetLiveCount()
        {
            int count = 0;
            foreach (BigUps instance in instances)
            {
                if (instance.IsAvailable) {count++;}
            }
            return count;
        }

        public static BigUps FromCollider(Collider collider)
        {
            if (collider == null) return null;
            return collider.GetComponentInParent<BigUps>();
        }
    }
}
