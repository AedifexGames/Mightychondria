using System.Collections.Generic;
using Assets.Main.Code.AI.Controller;
using Unity.Collections;
using UnityEngine;
using Assets.Main.Code.AI.Calculation;

namespace Assets.Main.Code.AI.Controller
{
    public partial struct SubModel
    {
        public void BackPass(NativeArray<float> targets)
        {
            List<string> reverseLayerTypes = new(layerTypes);
            reverseLayerTypes.Reverse();
            List<string> reverseLayerActivations = new(layerActivations);
            reverseLayerActivations.Reverse();

            int layerIndex = layerTypes.Count - 1;
            using var layer = reverseLayerTypes.GetEnumerator();
            using var activation = reverseLayerActivations.GetEnumerator();

            // TODO: split targets based on batch

            while (layer.MoveNext() && activation.MoveNext())
            {
                // Loss
                if (layerIndex == layerTypes.Count - 1) {Common.CalcLossGrads(ref this, targets);}
                // Activation
                else {Common.CalcLayerActivationGrads(ref this, layerIndex);}
                // Pre-Activation
                switch (activation.Current.ToLower()){
                    case "relu":
                        Common.CalcReLUGrads(ref this, layerIndex);
                        break;
                    case "tanh":
                        Common.CalcTanhGrads(ref this, layerIndex);
                        break;
                    case "softmax":
                        Common.CalcSoftmaxGrads(ref this, layerIndex);
                        break;
                    case "bernoulli":
                        break;
                }
                // Weight & Bias
                switch (layer.Current.ToLower()) {
                    case "linear":
                        Common.CalcLayerWeightGrads(ref this, layerIndex);
                        Common.CalcLayerBiasGrads(ref this, layerIndex);
                        break;
                    case "head":
                        break;
                }
                layerIndex--;
            }
        }

        // public static void Backpropagate(SubModel model, float[] input, float[] target, float learningRate)
        // {
        //     // Forward pass
        //     float[] output = Inference.Infer(model, input);

        //     // Compute loss and its gradient
        //     float[] lossGrad = Loss.ComputeLossGradient(output, target);

        //     // Backward pass
        //     Gradient.ComputeGradients(model, lossGrad);

        //     // Update weights and biases
        //     Gradient.UpdateWeightsAndBiases(model, learningRate);
        // }

        // #endregion

        //     // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
        // // FloatPrecision.Low uses lower precision where possible with faster math
        // [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
        // public static void BackPass(
        //     ref mlpInstance mlp,
        //     int batchSize,
        //     NativeArray<float> loss,
        //     NativeArray<int> lossPartitions, // length of each parition in successive, contiguous memory
        //     NativeArray<float> inputs // the ForwardPass input
        //     )
        // {
        //     int H = mlp.numNodes;
        //     int O = mlp.numOutputs;
        //     int I = mlp.numInputs;
        //     int L = mlp.numLayers;

        //     // Partial of output layer with respect to loss
        //     var outputNode = NodeBlock(L, mlp);

        //     int sum = 0;
        //     for (int i = 0; i < lossPartitions.Length; i++) { sum += (int)lossPartitions[i]; }
        //     if (sum != O) { Debug.LogError("[ERROR] Loss partitions do not sum to output size"); }

        //     int skip = 0;
        //     for (int i = 0; i < lossPartitions.Length; i++)
        //     {
        //         skip += (i == 0) ? 0 : lossPartitions[i-1];
        //         ScaledoutputGradJob lossJob = new ScaledoutputGradJob
        //         {
        //             predicted = new NativeSlice<float>(mlp.activations,
        //                 outputNode.start + skip,
        //                 lossPartitions[i]),
        //             scalarReward = new NativeSlice<float>(loss, i, 1),
        //             gradients = new NativeSlice<float>(mlp.layerGrads,
        //                 outputNode.start + skip,
        //                 lossPartitions[i]),
        //         };

        //         JobHandle lossHandle = lossJob.Schedule(lossPartitions[i], 64);
        //         lossHandle.Complete();
        //         Debug.Log("Completed "+i+"th loss partition gradient calculation");
        //     }

        //     // Partial of biases of output layer with respect to loss
        //     BiasGradJob lastBiasesJob = new BiasGradJob
        //     {
        //         dNextLayer = new NativeSlice<float>(mlp.layerGrads,
        //             outputNode.start,
        //             outputNode.length), // derivative of the next layer
        //         dBias = new NativeSlice<float>(mlp.biasGrads,
        //             outputNode.start,
        //             outputNode.length) // output array for bias gradients
        //     };

        //     JobHandle handle = lastBiasesJob.Schedule(O, 64);
        //     handle.Complete();
        //     Debug.Log("Completed last layer bias gradient calculation");

        //     // Partial of weights from last layer to output layer with respect to loss
        //     var lastHiddenNode = NodeBlock(L - 1, mlp);
        //     var outBlock = OutputBlock(mlp);
        //     WeightGradJob lastWeightsJob = new WeightGradJob
        //     {
        //         dNextLayer = new NativeSlice<float>(mlp.layerGrads,
        //             outputNode.start,
        //             outputNode.length), // derivative of the next layer
        //         preActivationsT = new NativeSlice<float>(mlp.preActivations,
        //             lastHiddenNode.start,
        //             lastHiddenNode.length), // activations from the previous layer
        //         dWeights = new NativeSlice<float>(mlp.weightGrads,
        //             outBlock.start,
        //             outBlock.length), // output array for weight gradients
        //         colsW = H
        //     };

        //     handle = lastWeightsJob.Schedule(outBlock.length, 64);
        //     handle.Complete();
        //     Debug.Log("Completed last layer weight gradient calculation");

        //     for (int l = 0; l < L; l++) // Should handle input layer as well.
        //     {
        //         int k = L - 1 - l; // Reverse layer index for backprop
        //         var kNode = NodeBlock(k, mlp);
        //         var kNextNode = (k == L - 1) ? outputNode : NodeBlock(k + 1, mlp);
        //         var kNextFeed = (k == L - 1) ? outBlock : FeedIntoBlock(k + 1, mlp);
        //         var feedIntok = FeedIntoBlock(k, mlp);
        //         int beforeStart = (k == 0) ? 0 : NodeBlock(k - 1, mlp).start;
        //         int beforeLength = (k == 0) ? I : H;

        //         NativeSlice<float> dA_k = new NativeSlice<float>(mlp.layerGrads, kNode.start, kNode.length);

        //         // Partial of layer l with respect to loss
        //         LayerGradJob layerJob = new LayerGradJob
        //         {
        //             W = new NativeSlice<float>(mlp.weights, kNextFeed.start, kNextFeed.length), // NxM
        //             dNextLayer = new NativeSlice<float>(mlp.layerGrads, kNextNode.start, kNextNode.length), // Nx1
        //             dPrevLayer = dA_k, // Mx1
        //             rowsW = kNextNode.length, // N
        //             colsW = H // M
        //         };

        //         handle = layerJob.Schedule(H, 64);
        //         handle.Complete();
        //         Debug.Log("Completed {" + l + "} layer bias gradient calculation");

        //         // Partial derivative of ReLU of layer l with respect to loss
        //         tanhGradJob actGradJob = new tanhGradJob
        //         {
        //             dIn = dA_k,
        //             preActivation = new NativeSlice<float>(mlp.preActivations, kNode.start, kNode.length),
        //             dOut = dA_k
        //         };

        //         handle = actGradJob.Schedule(H, 64);
        //         handle.Complete();
        //         Debug.Log("Completed {" + l + "} layer activation gradient calculation");

        //         // Partial of biases of layer l with respect to loss
        //         BiasGradJob biasJob = new BiasGradJob
        //         {
        //             dNextLayer = dA_k, // derivative of the next layer
        //             dBias = new NativeSlice<float>(mlp.biasGrads, kNode.start, kNode.length) // output array for bias gradients
        //         };

        //         handle = biasJob.Schedule(H, 64);
        //         handle.Complete();
        //         Debug.Log("Completed {" + l + "} layer bias gradient calculation");

        //         // Partial of weights of layer l-1 (or input) to layer l with respect to loss
        //         WeightGradJob weightsJob = new WeightGradJob
        //         {
        //             dNextLayer = dA_k, // derivative of the next layer
        //             preActivationsT = (k == 0) ? inputs : new NativeSlice<float>(mlp.activations, beforeStart, beforeLength), // activations from the previous layer
        //             dWeights = new NativeSlice<float>(mlp.weightGrads, feedIntok.start, feedIntok.length), // output array for weight gradients
        //             colsW = beforeLength
        //         };
    
        //         handle = weightsJob.Schedule(feedIntok.length, 64);
        //         handle.Complete();
        //         Debug.Log("Completed {" + l + "} layer bias gradient calculation");
        //     }
        //     ;

        // }
    }
}