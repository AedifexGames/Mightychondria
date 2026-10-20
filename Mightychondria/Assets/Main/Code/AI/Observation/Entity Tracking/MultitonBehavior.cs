using System.Collections.Generic;
using UnityEngine;

namespace AI.Observation.Entity_Tracking
{
    public class MultitonBehavior<T> : MonoBehaviour where T : MultitonBehavior<T>
    {
        protected static List<T> instances = new List<T>();

        public static List<T> Instance
        {
            get
            {
                if (instances == null)
                {
                    instances = new List<T>();
                }
                return instances;
            }
        }

        private void Awake()
        {
            if (!instances.Contains((T)this))
            {
                instances.Add((T)this);
            }
        }

        private void OnDestroy()
        {
            if (instances.Contains((T)this))
            {
                instances.Remove((T)this);
            }
        }
    }
}