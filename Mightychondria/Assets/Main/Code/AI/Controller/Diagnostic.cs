using System.Xml.Linq;
using UnityEngine;
using System.Collections.Generic;
using AI.Saving;
using Unity.Collections;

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

        public static (List<float>, List<float>, List<float>, List<float>, List<float>) GetLayerStdMeanMinMax(ref List<string> layerTypes, ref NativeArray<float> layerValues, ref List<int> layerSizes, ref List<int> layerStartIndices)
        {
            List<float> stds = new();
            List<float> means = new();
            List<float> mins = new();
            List<float> maxs = new();
            List<float> prop_dead = new();
            for (int i = 0; i < layerTypes.Count - 1; i++)
            {
                if (layerTypes[i].ToLower() != "linear") continue;
                float std = 0;
                float mean = 0;
                float min = float.PositiveInfinity;
                float max = float.NegativeInfinity;
                float dead_prop = 0;

                int k = layerStartIndices[i];
                // List<float> collectedValues = new();
                for (int j = 0; j < layerSizes[i]; j++)
                {
                    // collectedValues.Add(layerValues[k + j]);
                    mean += layerValues[k + j] / layerSizes[i];
                    if (layerValues[k + j] < min)
                        min = layerValues[k + j];
                    if (layerValues[k + j] > max)
                        max = layerValues[k + j];
                    if (Mathf.Abs(layerValues[k + j]) <= 1e-7)
                        dead_prop += 1f / layerSizes[i];
                }
                // UnityEngine.Debug.Log($"[INFO] observed values: {string.Join(", ", collectedValues)}");
                means.Add(mean);
                mins.Add(min);
                maxs.Add(max);
                prop_dead.Add(dead_prop);

                for (int j = 0; j < layerSizes[i]; j++)
                {
                    std += (layerValues[k + j] - mean) * (layerValues[k + j] - mean);
                }
                std = Mathf.Sqrt(std / layerSizes[i]);
                stds.Add(std);
            }
            return (means, mins, maxs, stds, prop_dead);
        }

        public static float GetRewardProportion(ref List<Sample> buffer)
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

        public static float GetAvgReward(ref List<Sample> buffer)
        {
            float totalReward = 0;
            foreach (Sample sample in buffer)
            {
                totalReward += sample.reward;
            }
            return buffer.Count == 0 ? 0 : totalReward / buffer.Count;
        }

        public static float GetRewardVariance(ref List<Sample> buffer, float avgReward)
        {
            float variance = 0;
            foreach (Sample sample in buffer)
            {
                variance += Mathf.Pow(sample.reward - avgReward, 2);
            }
            return buffer.Count == 0 ? 0 : variance / buffer.Count;
        }

        public static int GetEpisodeLength(ref List<Sample> episode)
        {
            return episode.Count;
        }

        public static (float, float) GetEpisodicReward(ref List<Sample> episode)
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