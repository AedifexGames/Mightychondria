using Assets.Main.Code.AI.Controller;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Assets.Main.Code.AI.Calculation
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
    }
}