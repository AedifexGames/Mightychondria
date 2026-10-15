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

        public Sample GetSample(ref List<Sample> buffer, int index)
        {
            if (index < 0 || index >= buffer.Count)
            {
                Debug.LogError("[ERROR] Index out of bounds.");
                return default(Sample);
            }
            return buffer[index];
        }

        public static List<Sample> GetEpisode(ref List<Sample> buffer)
        {
            List<Sample> episode = new();
            if (buffer.Count == 0) return episode;
            // ? if (buffer[^1].done != true) return episode;
            for (int i = 1; i <= buffer.Count; i++)
            {
                if (buffer[^i].done && i > 1) break; 
                episode.Add(buffer[^i]);
            }
            return episode;
        }
    }
}