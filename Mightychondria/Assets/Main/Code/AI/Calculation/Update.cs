using Assets.Main.Code.AI.Controller;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Assets.Main.Code.AI.Calculation
{
    public static class Update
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
            public int l;
            public void Execute(int i)
            {
                float g = grads[i];
                if (gradmax != 0f) { g = Mathf.Clamp(g, -gradmax, gradmax); } // Clip gradients to prevent exploding gradients
                // Remark: Stochasticity is added via calculation of gradients
                param[i] = param[i] - lr * g;
            }
        }

        public static void UpdatePass(
            ref SubModel mlp,
            float lr,
            float gradmax
            )

            // TODO:
        {
            // int H = mlp.numNodes;
            // int O = mlp.numOutputs;
            // int L = mlp.numLayers;

            // var outputNode = NodeBlock(L, mlp);
            // SGDUpdateJob lastBiasesJob = new SGDUpdateJob
            // {
            //     param = new NativeSlice<float>(mlp.biases,
            //         outputNode.start,
            //         outputNode.length),
            //     grads = new NativeSlice<float>(mlp.biasGrads,
            //         outputNode.start,
            //         outputNode.length),
            //     lr = lr,
            //     gradmax = gradmax,
            //     l = -1
            // };

            // JobHandle handle = lastBiasesJob.Schedule(O, 64);
            // handle.Complete();
            // Debug.Log("Updated last layer biases");

            // var outputFeed = OutputBlock(mlp);
            // SGDUpdateJob lastWeightsJob = new SGDUpdateJob
            // {
            //     param = new NativeSlice<float>(mlp.weights,
            //         outputFeed.start,
            //         outputFeed.length),
            //     grads = new NativeSlice<float>(mlp.weightGrads,
            //         outputFeed.start,
            //         outputFeed.length),
            //     lr = lr,
            //     gradmax = gradmax,
            //     l = -1
            // };

            // handle = lastWeightsJob.Schedule(outputFeed.length, 64);
            // handle.Complete();
            // Debug.Log("Updated last layer weights");

            // for (int k = 0; k < L; k++) // Should handle input layer as well.
            // {
            //     var kNode = NodeBlock(k, mlp);
            //     var feedIntok = FeedIntoBlock(k, mlp);

            //     SGDUpdateJob biasJob = new SGDUpdateJob
            //     {
            //         param = new NativeSlice<float>(mlp.biases,
            //         kNode.start,
            //         kNode.length),
            //         grads = new NativeSlice<float>(mlp.biasGrads,
            //         kNode.start,
            //         kNode.length),
            //         lr = lr,
            //         gradmax = gradmax,
            //         l = k
            //     };

            //     handle = biasJob.Schedule(H, 64);
            //     handle.Complete();
            //     Debug.Log("Updated {" + k + "} layer biases");

            //     SGDUpdateJob weightJob = new SGDUpdateJob
            //     {
            //         param = new NativeSlice<float>(mlp.weights,
            //             feedIntok.start,
            //             feedIntok.length),
            //         grads = new NativeSlice<float>(mlp.weightGrads,
            //             feedIntok.start,
            //             feedIntok.length),
            //         lr = lr,
            //         gradmax = gradmax,
            //         l = k
            //     };

            //     handle = weightJob.Schedule(feedIntok.length, 64);
            //     handle.Complete();
            //     Debug.Log("Updated {" + k + "} layer weights");
            // }
            // ;
        }
    }
}