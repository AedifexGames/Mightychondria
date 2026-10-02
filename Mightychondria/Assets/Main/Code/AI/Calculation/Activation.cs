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
    }
}