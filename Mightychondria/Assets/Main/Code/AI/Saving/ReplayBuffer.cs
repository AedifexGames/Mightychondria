using UnityEngine;
using AI.Observation;
using System.Collections.Generic;
using Unity.Collections;
namespace AI.Saving
{
    public struct Sample
    {
        public List<float> translatedState_t;
        public float[] action_t; 
        public float reward;
        public List<float> translatedState_t_plus_1;
        public bool done;
    }

    public class ReplayBuffer
    {
        private readonly int capacity;
        private readonly List<Sample> buffer;

        public ReplayBuffer(int capacity)
        {
            this.capacity = capacity;
            buffer = new List<Sample>(capacity);
        }

        public void Add(Sample sample)
        {
            if (buffer.Count >= capacity)
            {
                buffer.RemoveAt(0);
                Debug.LogWarning("[WARNING] ReplayBuffer is full. Oldest sample removed.");
            }
            buffer.Add(sample);
        }

        public List<Sample> GetBuffer()
        {
            return new List<Sample>(buffer);
        }

        public int Count()
        {
            return buffer.Count;
        }

        public Sample GetSample(int index)
        {
            if (index < 0 || index >= buffer.Count)
            {
                Debug.LogError("[ERROR] Index out of bounds.");
                return default(Sample);
            }
            return buffer[index];
        }
    }
}