using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Assets.Main.Code.AI.Calculation
{
    public static class Head
    {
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
            [WriteOnly] public NativeReference<int> selectedIndex;
            public int numValues;
            public void Execute()
            {
                selectedIndex.Value = 0;
                float r = UnityEngine.Random.Range(0f, 1f);
                float rollingSum = 0f;
                for (int i = 0; i < numValues; i++)
                {
                    rollingSum += probabilities[i];
                    if (r <= rollingSum) { selectedIndex.Value = i; break; }
                }
            }
        }
    }
}