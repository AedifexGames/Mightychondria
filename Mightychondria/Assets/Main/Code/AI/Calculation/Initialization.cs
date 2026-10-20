using System.Data;
using System.Diagnostics;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Unity.Collections;
using AI.Controller;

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
            for (int layerIndex = 0; layerIndex < model.weightStartIndices.Count; layerIndex++)
            {
                float variance = 2 / model.layerSizes[layerIndex];
                float std = Mathf.Sqrt(variance);
                for (int i = 0; i < model.weightSizes[layerIndex]; i++)
                {
                    model.weights[model.weightStartIndices[layerIndex] + i] = MSC.RandomGaussian(0f, std);
                }
            }
            for (int b = 0; b < model.biases.Count(); b++)
            {
                model.biases[b] = biasesConstant;
            }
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
            for (int layerIndex = 0; layerIndex < target.layerSizes.Count; layerIndex++)
            {
                int numBiases = target.layerSizes[layerIndex];
                for (int i = 0; i < numBiases; i++)
                {
                    target.biases[i] = tau * source.biases[i] + (1 - tau) * target.biases[i];
                }

                if (layerIndex < target.weightSizes.Count - 1)
                {
                    int numWeights = target.weightSizes[layerIndex];
                    for (int i = 0; i < numWeights; i++)
                    {
                        target.weights[i] = tau * source.weights[i] + (1 - tau) * target.weights[i];
                    }
                }
            }
        }
    }
}