using System;
using UnityEngine;
using Unity.Collections;
using System.Collections.Generic;

namespace AI.Calculation
{
    public static class MSC
    {
        public static float GaussianCurve(float height, float width, float x)
        {
            return (float)(height * Math.Pow(Math.E, -(Math.Pow(x, 2) / (2 * Math.Pow(width, 2)))));
        }

        public static (float, float, float) GetComponentDists(Vector3 distVec)
        {
            return ( distVec.x, distVec.y, distVec.z );
        }

        public static float CosineSimilarity(Vector3 a, Vector3 b)
        {
            float dotProduct = Vector3.Dot(a, b);
            float magnitudeA = a.magnitude;
            float magnitudeB = b.magnitude;
            if (magnitudeA == 0 || magnitudeB == 0)
                return 0; // Handle the case where one of the vectors is zero
            return dotProduct / (magnitudeA * magnitudeB);
        }

        public static float[] NativeArrayToFloatArray(NativeArray<float> nativeArray)
        {
            float[] array = new float[nativeArray.Length];
            for (int i = 0; i < nativeArray.Length; i++)
            {
                array[i] = nativeArray[i];
            }
            return array;
        }

        public static List<float> NativeArrayToList(NativeSlice<float> nativeArray)
        {
            List<float> list = new List<float>(nativeArray.Length);
            for (int i = 0; i < nativeArray.Length; i++)
            {
                list.Add(nativeArray[i]);
            }
            return list;
        }

        // Combine an arbitrary number of native arrays/slices, float arrays, and lists into a single list
        public static List<float> CombineLists(params object[] arrays)
        {
            List<float> combinedList = new List<float>();
            foreach (var array in arrays)
            {
                if (array is NativeSlice<float> nativeArray)
                {
                    // if (debug) UnityEngine.Debug.Log($"Combining native array of length {nativeArray.Length} into combined list");
                    for (int i = 0; i < nativeArray.Length; i++)
                    {
                        combinedList.Add(nativeArray[i]);
                    }
                }
                else if (array is float[] floatArray)
                {
                    // if (debug) UnityEngine.Debug.Log($"Combining float array of length {floatArray.Length} into combined list");
                    foreach (float value in floatArray)
                    {
                        combinedList.Add(value);
                    }
                }
                else if (array is List<float> list)
                {
                    // if (debug) UnityEngine.Debug.Log($"Combining float array of length {list.Count} into combined list");
                    combinedList.AddRange(list);
                }
            }
            return combinedList;
        }

        public static float RandomGaussian(float mean, float stdDev)
        {
            // Can use Unity.Mathematics.Random when parallelizing for burst compilation
            // Use Box-Muller transform to generate a Gaussian distributed random number (can't use PDF)
            float u1 = UnityEngine.Random.value; // Uniform(0,1) random number
            u1 = Mathf.Max(u1, 1e-7f);
            float u2 = UnityEngine.Random.value; // Uniform(0,1) random number
            float randStdNormal = Mathf.Sqrt(-2.0f * Mathf.Log(u1)) * Mathf.Cos(2.0f * Mathf.PI * u2);
            return mean + stdDev * randStdNormal; // Scale to the desired mean and standard deviation
        }

        public static bool RandomBernoulli(float p)
        {
            return UnityEngine.Random.value < p ? true : false;
        }

        public static (float sample, float epsilon) ReparameterizedGaussian(float mean, float stdDev, float epsilon = float.MaxValue)
        {
            if (epsilon == float.MaxValue)
            {
                epsilon = RandomGaussian(0f, 1f);
            }
            return (mean + stdDev * epsilon, epsilon);
        }

        public static float SoftBernoulli(float logit, float temperature)
        {
            float u = Mathf.Clamp(UnityEngine.Random.value, 1e-6f, 1f - 1e-6f);
            float noise = Mathf.Log(u) - Mathf.Log(1f - u);
            return Sigmoid((logit + noise) / temperature);
        }

        public static float Sigmoid(float x)
        {
            if (x >= 0f) return 1f / (1f + Mathf.Exp(-x));
            float e = Mathf.Exp(x);
            return e / (1f + e);
        }

        public static float Softplus(float x) => Mathf.Max(x, 0f) + Mathf.Log(1f + Mathf.Exp(-Mathf.Abs(x)));
    }
}