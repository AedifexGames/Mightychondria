using UnityEngine;

namespace AI.Observation.Entity_Tracking
{
    public class BigCoin : MultitonBehavior<BigCoin>
    {
        public static int GetLiveCount()
        {
            int count = 0;
            foreach (BigCoin instance in instances)
            {
                if (instance.gameObject.activeInHierarchy) {count++;}
            }
            return count;
        }
    }
}
