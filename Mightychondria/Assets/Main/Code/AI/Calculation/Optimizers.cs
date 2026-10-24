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
                // if (gradmax != 0f) { g = Mathf.Clamp(g, -gradmax, gradmax); } // Clip gradients to prevent exploding gradients
                // Remark: Stochasticity is added via calculation of gradients
                param[i] = param[i] - lr * g;
            }
        }

        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
        public struct AdamUpdateJob : IJobParallelFor
        {
            public NativeSlice<float> param;
            [ReadOnly] public NativeSlice<float> grads;
            public NativeSlice<float> m, v;
            public float lr, beta1, beta2, eps, bc1, bc2; // bc1 = 1 - beta1^t, bc2 = 1 - beta2^t
            public void Execute(int i)
            {
                float g = grads[i];
                float mi = beta1 * m[i] + (1f - beta1) * g;
                float vi = beta2 * v[i] + (1f - beta2) * g * g;
                m[i] = mi; v[i] = vi;
                param[i] -= lr * (mi / bc1) / (Mathf.Sqrt(vi / bc2) + eps);
            }
        }
    }
}