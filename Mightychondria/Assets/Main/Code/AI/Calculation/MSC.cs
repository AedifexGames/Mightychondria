using System;
using UnityEngine;

namespace Assets.Main.Code.AI.Calculation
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
    }
}