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
        public const float BiasConstant = 0.01f;
        public const float OutputLayerScale = 0.01f;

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

        // Standard deviation the weights of weight layer layerIndex are drawn from (also used by continual backprop and shrink & perturb)
        public static float HeStd(ref SubModel model, int layerIndex, bool scaleOutputLayer = true)
        {
            float std = Mathf.Sqrt(2f / Mathf.Max(1, model.layerSizes[layerIndex]));
            bool isOutputLayer = layerIndex == model.weightStartIndices.Count - 1;
            return (isOutputLayer && scaleOutputLayer) ? std * OutputLayerScale : std;
        }

        // scaleOutputLayer = false for networks whose output is a hidden representation for another network (the actor trunk),
        // a 0.01 scale there makes every feature start near zero
        public static void HeInitialization(ref SubModel model, float biasesConstant = BiasConstant, bool scaleOutputLayer = true)
        {
            for (int layerIndex = 0; layerIndex < model.weightStartIndices.Count; layerIndex++)
            {
                float std = HeStd(ref model, layerIndex, scaleOutputLayer);
                for (int i = 0; i < model.weightSizes[layerIndex]; i++)
                {
                    model.weights[model.weightStartIndices[layerIndex] + i] = MSC.RandomGaussian(0f, std);
                }
            }
            for (int b = 0; b < model.biases.Count(); b++)
            {
                model.biases[b] = biasesConstant;
            }
            ResetOptimizerState(ref model);
        }

        public static void ResetOptimizerState(ref SubModel model)
        {
            for (int i = 0; i < model.mWeights.Length; i++) { model.mWeights[i] = 0f; model.vWeights[i] = 0f; }
            for (int i = 0; i < model.mBiases.Length; i++) { model.mBiases[i] = 0f; model.vBiases[i] = 0f; }
            model.adamStep = 0;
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

        // Copies the last weight layer and the output biases (used after resetting a critic's last layer)
        public static void CopyLastLayer(ref SubModel target, ref SubModel source)
        {
            int last = source.weightStartIndices.Count - 1;
            int start = source.weightStartIndices[last];
            for (int i = start; i < start + source.weightSizes[last]; i++) target.weights[i] = source.weights[i];
            int outStart = source.layerStartIndices[^1];
            for (int i = outStart; i < outStart + source.layerSizes[^1]; i++) target.biases[i] = source.biases[i];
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