using UnityEngine;
using AI.Observation;
using System.Collections.Generic;
using Unity.Collections;
namespace AI.Saving
{
    public class ReplayBuffer
    {
        public struct Sample
        {
            public State state_t;
            public NativeSlice<float> action_t; 
            public float reward;
            public State state_t_plus_1;
        }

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
    }
}