using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Assets.Main.Code.AI.Calculation
{
    public static class Head
    {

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

        /// <summary>
        /// Samples an index from a list of probabilities which add to 1
        /// </summary>
        /// <param name="probabilities"></param>
        /// <param name="numValues"></param>
        /// <returns></returns>
        /// 
        // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
        // FloatPrecision.Low uses lower precision where possible with faster math
        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]

        public struct SampleBernoulli : IJob
        {

            [ReadOnly] public NativeSlice<float> probabilities;
            [WriteOnly] public NativeSlice<float> selectedIndex;
            public int numValues;
            public void Execute()
            {
                selectedIndex[0] = 0;
                float r = UnityEngine.Random.Range(0f, 1f);
                float rollingSum = 0f;
                for (int i = 0; i < numValues; i++)
                {
                    rollingSum += probabilities[i];
                    if (r <= rollingSum) { selectedIndex[0] = i; break; }
                }
            }
        }
    }
}