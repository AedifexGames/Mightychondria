using UnityEngine;
using AI.Observation;
using System.Collections.Generic;
using Unity.Collections;
using System.IO;
using System;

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
        private const int magic = 0x31425052;
        private const int formatVersion = 1;
        private readonly int capacity;
        private readonly Sample[] buffer;
        private int head = 0;
        private int count = 0;
        private long totalAdded = 0;

        public ReplayBuffer(int capacity)
        {
            this.capacity = (int)MathF.Max(1, capacity);
            buffer = new Sample[this.capacity];
        }

        public int Capacity => capacity;
        public long TotalAdded => totalAdded;

        public void Add(Sample sample)
        {
            totalAdded++;
            if (count < capacity)
            {
                buffer[(head + count) % capacity] = sample;
                count++;
            }
            else
            { // overwrite oldest sample
                buffer[head] = sample;
                head = (head + 1) % capacity;
            }
        }

        public void Clear()
        {
            head = 0;
            count = 0;
            System.Array.Clear(buffer, 0, buffer.Length);
        }

        public List<Sample> GetBuffer()
        {
            List<Sample> samples = new List<Sample>(count);
            for (int i = 0; i < count; i++) {samples.Add(GetSample(i));}
            return samples;
        }

        public int Count()
        {
            return count;
        }

        public Sample GetSample(int index)
        {
            if (index < 0 || index >= count)
            {
                Debug.LogError($"[ERROR] Replay index {index} out of bounds (count {count}).");
                return default(Sample);
            }
            return buffer[(head + index) % capacity];
        }

        public Sample GetRecent(int age)
        {
            return GetSample(count - 1 - age);
        }

        // ? Episodes are interleaved with multiple agents
        public List<Sample> GetEpisode()
        {
            List<Sample> episode = new();
            if (count == 0) return episode;
            for (int i = 1; i <= count; i++)
            {
                Sample sample = GetSample(count - i);
                if (sample.done && i > 1) break;
                episode.Add(sample);
            }
            return episode;
        }

        public void Save(string path)
        {
            Directory.CreateDirectoryIfNotExists(Path.GetDirectoryName(path));

            int stateSize = 0;
            int actionSize = 0;
            if (count > 0) {stateSize = GetSample(0).translatedState_t.Count; actionSize = GetSample(0).action_t.Length;}

            // Write to a temp file first so a crash doesn't corrupt the last save
            string tempPath = path + ".tmp";
            using (BinaryWriter writer = new BinaryWriter(File.Open(tempPath, FileMode.Create)))
            {
                writer.Write(magic);
                writer.Write(formatVersion);
                writer.Write(capacity);
                writer.Write(count);
                writer.Write(stateSize);
                writer.Write(actionSize);

                for (int i = 0; i < count; i++)
                {
                    Sample sample = GetSample(i);
                    if (sample.translatedState_t.Count != stateSize || sample.translatedState_t_plus_1.Count != stateSize || sample.action_t.Length != actionSize)
                        throw new InvalidDataException($"[ERROR] Sample {i} has mismatched sizes, buffer not saved.");

                    for (int k = 0; k < stateSize; k++) {writer.Write(sample.translatedState_t[k]);}
                    for (int k = 0; k < actionSize; k++) {writer.Write(sample.action_t[k]);}
                    writer.Write(sample.reward);
                    for (int k = 0; k < stateSize; k++) {writer.Write(sample.translatedState_t_plus_1[k]);}
                    writer.Write(sample.done);
                }
            }

            if (File.Exists(path)) File.Delete(path);
            File.Move(tempPath, path);
        }

        public int Load(string path, int expectedStateSize = -1, int expectedActionSize = -1)
        {
            using BinaryReader reader = new BinaryReader(File.OpenRead(path));

            if (reader.ReadInt32() != magic) throw new InvalidDataException($"[ERROR] {path} is not a replay buffer.");
            int version = reader.ReadInt32();
            if (version != formatVersion) throw new InvalidDataException($"[ERROR] Unknown replay buffer version {version}.");
            reader.ReadInt32(); // Capacity when saved
            int numSamples = reader.ReadInt32();
            int stateSize = reader.ReadInt32();
            int actionSize = reader.ReadInt32();

            if (numSamples > 0 && expectedStateSize >= 0 && stateSize != expectedStateSize) throw new InvalidDataException($"[ERROR] Saved state size {stateSize}, model expects {expectedStateSize}.");
            if (numSamples > 0 && expectedActionSize >= 0 && actionSize != expectedActionSize) throw new InvalidDataException($"[ERROR] Saved action size {actionSize}, model expects {expectedActionSize}.");

            Clear();
            for (int i = 0; i < numSamples; i++)
            {
                Sample sample = new()
                {
                    translatedState_t = new List<float>(stateSize),
                    action_t = new float[actionSize],
                    translatedState_t_plus_1 = new List<float>(stateSize)
                };
                for (int k = 0; k < stateSize; k++) {sample.translatedState_t.Add(reader.ReadSingle());}
                for (int k = 0; k < actionSize; k++) {sample.action_t[k] = reader.ReadSingle();}
                sample.reward = reader.ReadSingle();
                for (int k = 0; k < stateSize; k++) {sample.translatedState_t_plus_1.Add(reader.ReadSingle());}
                sample.done = reader.ReadBoolean();
                Add(sample);
            }
            return count;
        }
    }
}