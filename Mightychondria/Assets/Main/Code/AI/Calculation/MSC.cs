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

        public static List<float> NativeArrayToList(NativeArray<float> nativeArray)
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
                if (array is NativeArray<float> nativeArray)
                {
                    for (int i = 0; i < nativeArray.Length; i++)
                    {
                        combinedList.Add(nativeArray[i]);
                    }
                }
                else if (array is float[] floatArray)
                {
                    foreach (float value in floatArray)
                    {
                        combinedList.Add(value);
                    }
                }
                else if (array is List<float> list)
                {
                    combinedList.AddRange(list);
                }
            }
            return combinedList;
        }

        public static float GetNoise(float mean, float std)
        {
            // Gaussian noise sample given mean explorationTheta and standard deviation explorationSigma
            return UnityEngine.Random.value * std + mean;
        }
    }
}