using AI.Controller;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace AI.Calculation
{
    public static class Optimizers
    {
        /// <summary>
        /// SGD gradient update
        /// param[i] -= lr * grad[i]
        /// Schedule(param.Length, 64)
        /// </summary>

        // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
        // FloatPrecision.Low uses lower precision where possible with faster math
        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
        public struct SGDUpdateJob : IJobParallelFor
        {
            public NativeSlice<float> param;
            [ReadOnly] public NativeSlice<float> grads; // MxK
            public float lr;
            public float gradmax;
            public void Execute(int i)
            {
                float g = grads[i];
                if (gradmax != 0f) { g = Mathf.Clamp(g, -gradmax, gradmax); } // Clip gradients to prevent exploding gradients
                // Remark: Stochasticity is added via calculation of gradients
                param[i] = param[i] - lr * g;
            }
        }

        public struct AdamUpdateJob : IJobParallelFor
        {
            // TODO: Review
            public NativeSlice<float> param;
            [ReadOnly] public NativeSlice<float> grads; // MxK
            public float lr;
            public float beta1;
            public float beta2;
            public float epsilon;
            [ReadOnly] public NativeSlice<float> m; // First moment estimate
            [ReadOnly] public NativeSlice<float> v; // Second moment estimate
            public void Execute(int i)
            {
                float g = grads[i];
                m[i] = beta1 * m[i] + (1 - beta1) * g;
                v[i] = beta2 * v[i] + (1 - beta2) * g * g;
                float mHat = m[i] / (1 - Mathf.Pow(beta1, 0)); // Assuming step 0 for simplicity
                float vHat = v[i] / (1 - Mathf.Pow(beta2, 0)); // Assuming step 0 for simplicity
                param[i] -= lr * mHat / (Mathf.Sqrt(vHat) + epsilon);
            }
        } 
    }
}