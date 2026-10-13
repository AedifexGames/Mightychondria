using System.Xml.Linq;
using UnityEngine;
using System.Collections.Generic;
using AI.Saving;

namespace AI.Controller
{
    public static class Diagnostics    
    {
        public static string PrintModelInfo(ref SubModel model)
        {
            string info = "";
            info += $"[INFO] Model Name: {model.name}\n";
            info += $"[INFO] Number of Layers: {model.layerTypes.Count}\n";
            for (int i = 0; i < model.layerTypes.Count; i++)
            {
                string type = model.layerTypes[i];
                if (type.ToLower() == "linear")
                {
                    info += $"[INFO] Layer {i + 1}: Type={type}, Size={model.layerSizes[i]}\n";
                } else {
                    info += $"[INFO] Layer {i + 1}: Type={type}\n";
                }
            }
            return info; 
        } 

        public static (List<float>, List<float>, List<float>, List<float>) GetLayerStdMeanMinMax(ref List<string> layerTypes, ref List<int> layerValue, ref List<float> layerSizes, ref List<int> layerStartIndices)
        {
            List<float> stds = new();
            List<float> means = new();
            List<float> mins = new();
            List<float> maxs = new();
            for (int i = 0; i < layerTypes.Count; i++)
            {
                if (layerTypes[i].ToLower() != "linear") continue;
                float std = 0;
                float mean = 0;
                float min = float.PositiveInfinity;
                float max = float.NegativeInfinity;

                int k = layerStartIndices[i];

                for (int j = 0; j < layerSizes[i]; j++)
                {
                    mean += layerValue[k + j];
                    if (layerValue[k + j] < min)
                        min = layerValue[k + j];
                    if (layerValue[k + j] > max)
                        max = layerValue[k + j];
                }
                mean /= layerSizes[i];
                means.Add(mean);
                mins.Add(min);
                maxs.Add(max);

                for (int j = 0; j < layerSizes[i]; j++)
                {
                    std += (layerValue[k + j] - mean) * (layerValue[k + j] - mean);
                }
                std = Mathf.Sqrt(std / layerSizes[i]);
                stds.Add(std); // You might want to also add mean, min, max if needed
            }
            return (means, mins, maxs, stds);
        }

        public static float GetBufferRewardProportion(ref List<Sample> buffer)
        {
            int rewardCount = 0;
            foreach (Sample sample in buffer) 
            {
                if (sample.reward != 0) {
                    rewardCount++;
                }
            }
            return buffer.Count == 0 ? 0 : ((float)rewardCount / buffer.Count);
        }

        public static float GetAvgBufferReward(ref List<Sample> buffer)
        {
            float totalReward = 0;
            foreach (Sample sample in buffer)
            {
                totalReward += sample.reward;
            }
            return buffer.Count == 0 ? 0 : totalReward / buffer.Count;
        }

        public static float GetBufferRewardVariance(ref List<Sample> buffer)
        {
            float avgReward = GetAvgBufferReward(ref buffer);
            float variance = 0;
            foreach (Sample sample in buffer)
            {
                variance += Mathf.Pow(sample.reward - avgReward, 2);
            }
            return buffer.Count == 0 ? 0 : variance / buffer.Count;
        }

        public static List<Sample> GetBufferEpisode(ref List<Sample> buffer)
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

        public static float GetEpisodeLength(ref List<Sample> episode)
        {
            return episode.Count;
        }

        public static (float, float) GetEpisodicReturn(ref List<Sample> episode)
        {
            float totalReturn = 0;
            foreach (Sample sample in episode)
            {
                totalReturn += sample.reward;
            }
            float averageReturn = episode.Count > 0 ? totalReturn / episode.Count : 0;
            return (totalReturn, averageReturn);
        }

    }
}