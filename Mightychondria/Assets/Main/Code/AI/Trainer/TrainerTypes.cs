using System.IO;
using System.Collections.Generic;

namespace AI.Controller
{
    // Shared by SACTrainer and OnlineLearning. Lives next to SACTrainer.cs, so the trainer compiles with or without OnlineLearning
    // One finished episode, as SACTrainer reports it
    public readonly struct EpisodeReport
    {
        public readonly float totalReward;
        public readonly int length;
        public readonly int coins;
        public readonly int kills;
        public readonly bool died;
        public readonly bool human;

        public EpisodeReport(float totalReward, int length, int coins, int kills, bool died, bool human)
        {
            this.totalReward = totalReward;
            this.length = length;
            this.coins = coins;
            this.kills = kills;
            this.died = died;
            this.human = human;
        }

        // Rounds in the real game vary in length, so play quality is compared as reward per 1000 steps
        public float RewardRate => length > 0 ? totalReward * 1000f / length : 0f;
    }

    // Trainer statistics over a window of updates (SACTrainer.TakeHealth)
    public struct TrainerHealth
    {
        public int updates;
        public int samples;
        public float tdClipShare;
        public float valueClampShare;
        public float meanTargetValue;
        public float meanEntropy;
        public float alpha;
        public bool alphaAtCap;
        public float criticMeanAbsWeight;
        public bool nonFinite;
    }

    // Every network's weights and biases (targets included) plus alpha, held in memory or written to a file
    public class TrainerSnapshot
    {
        public readonly Dictionary<string, float[]> weights = new();
        public readonly Dictionary<string, float[]> biases = new();
        public float logAlpha;

        public bool Fits(SACTrainer trainer)
        {
            foreach (string name in trainer.NetworkNames())
            {
                if (!weights.TryGetValue(name, out float[] w) || w.Length != trainer.ParameterCount(name, true)) return false;
                if (!biases.TryGetValue(name, out float[] b) || b.Length != trainer.ParameterCount(name, false)) return false;
            }
            return true;
        }

        public void Write(BinaryWriter writer)
        {
            writer.Write(logAlpha);
            writer.Write(weights.Count);
            foreach (var pair in weights)
            {
                writer.Write(pair.Key);
                WriteArray(writer, pair.Value);
                WriteArray(writer, biases[pair.Key]);
            }
        }

        public static TrainerSnapshot Read(BinaryReader reader)
        {
            TrainerSnapshot snapshot = new() { logAlpha = reader.ReadSingle() };
            int count = reader.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                string name = reader.ReadString();
                snapshot.weights[name] = ReadArray(reader);
                snapshot.biases[name] = ReadArray(reader);
            }
            return snapshot;
        }

        private static void WriteArray(BinaryWriter writer, float[] values)
        {
            writer.Write(values.Length);
            foreach (float v in values) writer.Write(v);
        }

        private static float[] ReadArray(BinaryReader reader)
        {
            int length = reader.ReadInt32();
            if (length < 0 || length > 50_000_000) throw new InvalidDataException("bad array length");
            float[] values = new float[length];
            for (int i = 0; i < length; i++) values[i] = reader.ReadSingle();
            return values;
        }
    }
}