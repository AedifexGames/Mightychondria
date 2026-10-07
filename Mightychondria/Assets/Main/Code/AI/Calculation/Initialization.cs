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

        public static void GaussianInitialization(ref SubModel model, float stdDev = 0.1f)
        {   
            for (int layerIndex = 0; layerIndex < model.layerSizes.Count; layerIndex++)
            {
                int numBiases = model.layerSizes[layerIndex];
                int numWeights = model.weightSizes[layerIndex];

                // Allocate memory for weights and biases
                model.weights = new NativeArray<float>(numWeights, Allocator.Persistent);
                model.biases = new NativeArray<float>(numBiases, Allocator.Persistent);

                // Initialize weights and biases with Gaussian distribution
                for (int i = 0; i < numWeights; i++)
                {
                    model.weights[i] = RandomGaussian(0f, stdDev);
                }
                for (int i = 0; i < numBiases; i++)
                {
                    model.biases[i] = RandomGaussian(0f, stdDev);
                }
            }
        }

        public static void HeInitialization() // ref SubModel mlp)
        {
            // TODO: Implementation for He initialization
        }

        public static void CopyWeightsAndBiases(ref SubModel target, ref SubModel source)
        {
            for (int layerIndex = 0; layerIndex < target.layerSizes.Count; layerIndex++)
            {
                int numBiases = target.layerSizes[layerIndex];
                int numWeights = target.weightSizes[layerIndex];

                for (int i = 0; i < numWeights; i++)
                {
                    target.weights[i] = source.weights[i];
                }
                for (int i = 0; i < numBiases; i++)
                {
                    target.biases[i] = source.biases[i];
                }
            }
        }

        public static void ExponentialMovingAverage(ref SubModel target, ref SubModel source, float tau)
        {
            for (int layerIndex = 0; layerIndex < target.layerSizes.Count; layerIndex++)
            {
                int numBiases = target.layerSizes[layerIndex];
                int numWeights = target.weightSizes[layerIndex];

                for (int i = 0; i < numWeights; i++)
                {
                    target.weights[i] = tau * source.weights[i] + (1 - tau) * target.weights[i];
                }
                for (int i = 0; i < numBiases; i++)
                {
                    target.biases[i] = tau * source.biases[i] + (1 - tau) * target.biases[i];
                }
            }
        }

        private static float RandomGaussian(float mean, float stdDev)
        {
            // Can use Unity.Mathematics.Random when parallelizing for burst compilation
            // Use Box-Muller transform to generate a Gaussian distributed random number (can't use PDF)
            float u1 = Random.value; // Uniform(0,1) random number
            float u2 = Random.value; // Uniform(0,1) random number
            float randStdNormal = Mathf.Sqrt(-2.0f * Mathf.Log(u1)) * Mathf.Sin(2.0f * Mathf.PI * u2); // Standard normal (0,1)
            return mean + stdDev * randStdNormal; // Scale to the desired mean and standard deviation
        }
    }
}