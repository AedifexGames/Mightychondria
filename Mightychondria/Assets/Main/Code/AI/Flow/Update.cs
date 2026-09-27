using UnityEngine;
using System;
using Unity.Jobs;
using Assets.Main.Code.AI.Calculation;

namespace Assets.Main.Code.AI.Controller
{
    public static class Update
    {
        public delegate void BiasUpdate(ref SubModel model, int layerIndex);
        public delegate void WeightsUpdate(ref SubModel model, int layerIndex);

        public static void UpdatePass(
            ref SubModel model
            )
        {
            BiasUpdate OptimizeBiases = null;
            WeightsUpdate OptimizeWeights = null;
            
            switch (model.optimizer.ToLower())
            {
                case "sgd":
                    OptimizeBiases = Common.SGDBiasUpdate;
                    OptimizeWeights = Common.SGDWeightsUpdate;
                    break;
                default:
                    Debug.LogError("[ERROR] Optimizer type mismatch. Defaulting to SGD.");
                    return;
            }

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