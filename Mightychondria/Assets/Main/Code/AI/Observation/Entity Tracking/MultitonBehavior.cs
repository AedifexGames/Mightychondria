using System.Collections.Generic;
using UnityEngine;

namespace Assets.Main.Code.AI.Observation.Entity_Tracking
{
    public class MultitonBehavior<T> : MonoBehaviour where T : MultitonBehavior<T>
    {
        private static List<T> instance = new List<T>();

        public static List<T> Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new List<T>();
                }
                return instance;
            }
        }

        private void Awake()
        {
            if (!instance.Contains((T)this))
            {
                instance.Add((T)this);
            }
        }

        private void OnDestroy()
        {
            if (instance.Contains((T)this))
            {
                instance.Remove((T)this);
            }
        }
    }
}