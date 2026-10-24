using System.Data;
using System.Diagnostics;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Unity.Collections;
using AI.Controller;
using System.Collections.Generic;

namespace AI.Calculation
{
    public static class Initialization
    {
        public static void InitializeMLP() // ref SubModel mlp, float stdDev = 0.1f)
        {
            // GaussianInitialization(ref mlp, stdDev);
        }

        public static void XavierInitialization() // ref SubModel mlp)
        {
            // TODO: Implementation for Xavier initialization
        }

        public static void GaussianInitialization(ref SubModel model, float std = 1f)
        {
            for (int i = 0; i < model.weights.Length; i++)
            {
                model.weights[i] = MSC.RandomGaussian(0f, std);
            }
            for (int i = 0; i < model.biases.Length; i++)
            {
                model.biases[i] = MSC.RandomGaussian(0f, std);
            }
        }

        public static void HeInitialization(ref SubModel model, float biasesConstant = 0.01f) // ref SubModel mlp)
        {
            // List<float> collectedWeights = new();
            // List<float> collectedBiases = new();
            float scalar;
            for (int layerIndex = 0; layerIndex < model.weightStartIndices.Count; layerIndex++)
            {
                float std = Mathf.Sqrt(2f / model.layerSizes[layerIndex]);
                for (int i = 0; i < model.weightSizes[layerIndex]; i++)
                {
                    scalar = (layerIndex == model.weightStartIndices.Count - 1) ? 0.01f : 1f;
                    model.weights[model.weightStartIndices[layerIndex] + i] = MSC.RandomGaussian(0f, std) * scalar;
                    // collectedWeights.Add(model.weights[model.weightStartIndices[layerIndex] + i]);
                }
            }
            for (int b = 0; b < model.biases.Count(); b++)
            {
                scalar = (b >= model.layerStartIndices[^1]) ? 0f : 1f;
                model.biases[b] = biasesConstant;
                // collectedBiases.Add(model.biases[b]);
            }
            
            // UnityEngine.Debug.Log($"[INFO] Initialized weights and biases: \nWeights: {string.Join(", ", collectedWeights)} \nBiases: {string.Join(", ", collectedBiases)}");
        }

        public static void ZeroOutWeightAndBiasGrads(ref SubModel model)
        {
            for (int i = 0; i < model.weights.Length; i++)
            {
                model.weightGrads[i] = 0f;
            }
            for (int i = 0; i < model.biases.Length; i++)
            {
                model.biasGrads[i] = 0f;
            }
        }

        public static void CopyWeightsAndBiases(ref SubModel target, ref SubModel source)
        {
            for (int i = 0; i < target.weights.Length; i++)
            {
                target.weights[i] = source.weights[i];
            }
            for (int i = 0; i < target.biases.Length; i++)
            {
                target.biases[i] = source.biases[i];
            }
        }

        public static void ExponentialMovingAverage(ref SubModel target, ref SubModel source, float tau)
        {
            for (int i = 0; i < target.weights.Length; i++)
                target.weights[i] = tau * source.weights[i] + (1f - tau) * target.weights[i];
            for (int i = 0; i < target.biases.Length; i++)
                target.biases[i] = tau * source.biases[i] + (1f - tau) * target.biases[i];
        }
    }
}