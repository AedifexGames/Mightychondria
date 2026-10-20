using UnityEngine;
using System;
using Unity.Jobs;
using AI.Calculation;

namespace AI.Controller
{
    public partial struct SubModel
    {
        public delegate void BiasUpdate(ref SubModel model, int layerIndex, bool debug = false);
        public delegate void WeightsUpdate(ref SubModel model, int layerIndex, bool debug = false);

        public void UpdatePass()
        {
            WeightsUpdate OptimizeWeights;
            BiasUpdate OptimizeBiases;
            
            switch (optimizer.ToLower())
            {
                case "sgd":
                    UnityEngine.Debug.Log($"[INFO] [C] ({this.name}) Using SGD");
                    OptimizeWeights = Common.SGDWeightsUpdate;
                    OptimizeBiases = Common.SGDBiasUpdate;
                    break;
                default:
                    Debug.LogError("[ERROR] Optimizer type mismatch. Defaulting to SGD.");
                    return;
            }

            int layerIndex = 0;
            // using var layer = layerTypes.GetEnumerator();
            // using var activation = layerActivations.GetEnumerator();
            while (layerIndex < layerTypes.Count - 1)
            {
                switch (layerTypes[layerIndex].ToLower()) {
                    case "linear":
                        UnityEngine.Debug.Log($"[INFO] [C] ({this.name}) Using SGD on layer {layerIndex} and layer {layerIndex + 1}");
                        OptimizeWeights(ref this, layerIndex);
                        OptimizeBiases(ref this, layerIndex + 1);
                        break;
                    case "head":
                        break;
                }
                // layer.MoveNext(); activation.MoveNext();
                layerIndex++;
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