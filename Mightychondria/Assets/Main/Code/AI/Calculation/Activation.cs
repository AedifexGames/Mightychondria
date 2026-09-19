using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Assets.Main.Code.AI.Calculation
{
    public static class Activation
    {
        // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
        // FloatPrecision.Low uses lower precision where possible with faster math
        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
        public struct ReLUJob : IJobParallelFor
        {
            // Temp arrays
            [ReadOnly] public NativeSlice<float> In; // MxK
            [WriteOnly] public NativeSlice<float> Out;
            public void Execute(int i)
            {
                // Clip negatives at every index
                Out[i] = (In[i] < 0f) ? 0f : In[i];
            }
        }

        // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
        // FloatPrecision.Low uses lower precision where possible with faster math
        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
        public struct TanhJob : IJobParallelFor
        {
            // Temp arrays
            [ReadOnly] public NativeSlice<float> In; // MxK
            [WriteOnly] public NativeSlice<float> Out;
            public void Execute(int i)
            {
                // Clip negatives at every index
                Out[i] = (float)Math.Tanh(In[i]);
            }
        }


        /// <summary>
        ///  Softmax activation function.
        ///  Exponentiates each value, then divides by the sum of exponentiated values to get a probability distribution across the output layer.
        ///  
        /// </summary>

        // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
        // FloatPrecision.Low uses lower precision where possible with faster math
        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
        public struct Softmax : IJob
        {
            // Temp arrays
            [ReadOnly] public NativeSlice<float> In; // MxK
            [WriteOnly] public NativeSlice<float> Out;
            public float temperature;
            public void Execute()
            {
                int n = In.Length;
                if (temperature < 0f || temperature > 1f) { UnityEngine.Debug.LogError("[ERROR] Temperature in Softmax must be in range [0,1]"); }

                if (temperature > 0f)
                {
                    // Subtract max for numerical stability
                    float max = In[0];
                    for (int i = 1; i < n; i++) { if (In[i] / temperature > max) { max = In[i] / temperature; } }

                    // Exponentiate and sum
                    float sum = 0f;
                    NativeArray<float> expValues = new(n, Allocator.Temp);
                    for (int i = 0; i < n; i++)
                    {
                        expValues[i] = Mathf.Exp((In[i] / temperature) - max);
                        sum += expValues[i];
                    }

                    float invSum = 1f / sum; // Invert sum for multiplication
                                            // Normalize to get probabilities
                    for (int i = 0; i < n; i++)
                    {
                        Out[i] = expValues[i] * invSum; // Multiply by inverted sum instead of dividing for better performance
                    }
                    expValues.Dispose(); // Free temporary array
                }
                else
                {
                    float max = In[0];
                    for (int i = 1; i < n; i++) { if (In[i] > max) { max = In[i]; } } // Find max
                    for (int i = 0; i < n; i++) { Out[i] = (In[i] == max) ? 1 : 0; } // Set max to 100% probable
                }
            }
        }
    }
}