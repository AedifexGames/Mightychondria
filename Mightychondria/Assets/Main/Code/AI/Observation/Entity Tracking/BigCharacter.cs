using UnityEngine;

namespace AI.Observation.Entity_Tracking
{
    public class BigCharacter : MultitonBehavior<BigCharacter>
    {
        public static int GetLiveCount()
        {
            int count = 0;
            foreach (BigCharacter instance in instances)
            {
                if (instance.gameObject.activeInHierarchy) {count++;}
            }
            return count;
        }
    }
}