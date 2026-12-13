using UnityEngine;
using System.Collections.Generic;
using System.IO;

// Note: This script used Generative AI due to time constraint.

namespace AI.Observation
{
    // Maps powerup names to slots of the multi-hot vector the powerup head reads
    // Slot Size - 1 is reserved for powerups that arrive after every other slot is taken
    // The mapping is saved next to the weights so a slot keeps its meaning across sessions
    public static class PowerupVocabulary
    {
        private static readonly Dictionary<string, int> index = new();
        private static readonly List<string> names = new();

        public static int Size { get; private set; } = 8;
        public static int OtherSlot => Size - 1;
        public static IReadOnlyList<string> Names => names;

        [System.Serializable]
        private class SavedVocabulary
        {
            public int size;
            public List<string> names = new();
        }

        public static void Configure(int size, IEnumerable<string> knownPowerups)
        {
            Size = Mathf.Max(1, size);
            index.Clear();
            names.Clear();
            if (knownPowerups == null) return;
            foreach (string name in knownPowerups) IndexOf(name);
        }

        public static string Normalize(string key)
        {
            return string.IsNullOrWhiteSpace(key) ? "" : key.Trim().ToLowerInvariant();
        }

        // Slot for this powerup, registering it on first sight. -1 for an empty name
        public static int IndexOf(string key)
        {
            key = Normalize(key);
            if (key.Length == 0) return -1;
            if (index.TryGetValue(key, out int slot)) return slot;
            if (names.Count >= Size - 1)
            {
                Debug.LogWarning($"[POWERUPS] No free slot for '{key}', it shares the 'other' slot. Raise powerupSlots on SACTrainer (and the powerup head input size).");
                index[key] = OtherSlot;
                return OtherSlot;
            }
            index[key] = names.Count;
            names.Add(key);
            return names.Count - 1;
        }

        // Appends Size values: 1 for each held powerup's slot, 0 elsewhere (one-hot per powerup, multi-hot when holding several)
        public static void Encode(IReadOnlyList<string> held, List<float> destination)
        {
            int start = destination.Count;
            for (int i = 0; i < Size; i++) destination.Add(0f);
            if (held == null) return;
            foreach (string powerup in held)
            {
                int slot = IndexOf(powerup);
                if (slot >= 0) destination[start + slot] = 1f;
            }
        }

        public static float[] Encode(IReadOnlyList<string> held)
        {
            List<float> values = new(Size);
            Encode(held, values);
            return values.ToArray();
        }

        public static void Save(string path)
        {
            SavedVocabulary saved = new() { size = Size, names = new List<string>(names) };
            File.WriteAllText(path, JsonUtility.ToJson(saved, true));
        }

        // Keeps the saved slot order; names configured in the inspector that weren't saved are appended after
        public static bool Load(string path)
        {
            if (!File.Exists(path)) return false;
            SavedVocabulary saved = JsonUtility.FromJson<SavedVocabulary>(File.ReadAllText(path));
            if (saved == null || saved.size != Size)
            {
                Debug.LogWarning($"[POWERUPS] {path} was saved with {saved?.size} slots, the model has {Size}. Using the inspector list.");
                return false;
            }
            List<string> configured = new(names);
            index.Clear();
            names.Clear();
            foreach (string name in saved.names) IndexOf(name);
            foreach (string name in configured) IndexOf(name);
            return true;
        }
    }
}
