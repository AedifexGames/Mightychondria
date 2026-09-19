using Assets.Main.Code.AI.Controller;
using UnityEngine;
using System.Collections.Generic;
using Unity.Collections;
using Assets.Main.Code.AI.Calculation;

namespace Assets.Main.Code.AI.Flow
{
    public static class Forward
    {
        // TODO: Overhaul

        // public static void ForwardPass(SubModel model, float[] input, out float[] output)
        // {
        //     // Perform forward pass through the model
        //     output = model.Forward(input);
        // }

        // /// <summary>
        // /// Forward pass
        // /// Runs a full forward pass through MLP, returning all intermediate values needed for backprop
        // /// 
        // /// weights[l]: NativeArray for layer l's weight matrix
        // /// biases[l]: NativeArray for layer l's bias vector
        // /// layerSizes: array of ints [inputSize, hidden0Size, hidden1Size, ..., outputSize]
        // /// </summary>
        // /// <returns>
        // /// h[l] = pre-activation as layer l, length = layerSizes[l+1]
        // /// a[l] = post-activation as layer l, length = layerSizes[l+1]
        // /// a[0] = first hidden layer output
        // /// </returns>
        // /// To add batching, change this about the parameters:
        // ///  NativeArray<float>[] inputs, // Length = batch size, each element is input vector for one sample
        // public static void ForwardPass(
        //     ref SubModel mlp,
        //     NativeArray<float> inputs,
        //     float temperature,
        //     int batchSize
        //     )
        // {
        //     // Start with input

        //     // Make operation job
        //     MatMulVecAddVecJob matMulAddJob = new MatMulVecAddVecJob
        //     {
        //         W = new NativeSlice<float>(mlp.weights, 0, mlp.numNodes * mlp.numInputs),
        //         A = inputs,
        //         B = new NativeSlice<float>(mlp.biases, 0, mlp.numNodes),
        //         AN = new NativeSlice<float>(mlp.preActivations, 0, mlp.numNodes),
        //         colsA = mlp.numInputs
        //     };

        //     JobHandle handle = matMulAddJob.Schedule(mlp.numOutputs, 64);
        //     handle.Complete();
        //     UnityEngine.Debug.Log("Completed first layer matmul + bias add");

        //     // Make activation job
        //     tanhJob activationJob = new tanhJob
        //     {
        //         In = new NativeSlice<float>(mlp.preActivations, 0, mlp.numNodes),
        //         Out = new NativeSlice<float>(mlp.activations, 0, mlp.numNodes)
        //     };

        //     handle = activationJob.Schedule(mlp.numNodes, 64);
        //     handle.Complete();
        //     UnityEngine.Debug.Log("Completed first layer activation");

        //     for (int l = 1; l < mlp.numLayers; l++)
        //     {
        //         // For each layer, compute pre-activation and post-activation
        //         int weightIndex = (mlp.numInputs * mlp.numNodes) + ((l - 1) * mlp.numNodes * mlp.numNodes);
        //         int weightLength = mlp.numNodes * mlp.numNodes;
        //         int prevActIndex = (l - 1) * mlp.numNodes;
        //         int prevActLength = mlp.numNodes;
        //         int biasIndex = l * mlp.numNodes;
        //         int biasLength = mlp.numNodes;
        //         int preActIndex = l * mlp.numNodes;
        //         int preActLength = mlp.numNodes;
        //         int actIndex = l * mlp.numNodes;
        //         int actLength = mlp.numNodes;
        //         // Make operation job
        //         matMulAddJob = new MatMulVecAddVecJob
        //         {
        //             W = new NativeSlice<float>(mlp.weights, weightIndex, weightLength),
        //             A = new NativeSlice<float>(mlp.activations, prevActIndex, prevActLength),
        //             B = new NativeSlice<float>(mlp.biases, biasIndex, biasLength),
        //             AN = new NativeSlice<float>(mlp.preActivations, preActIndex, preActLength),
        //             colsA = mlp.numNodes
        //         };

        //         handle = matMulAddJob.Schedule(mlp.numNodes, 64);
        //         handle.Complete();
        //         Debug.Log("Completed {" + l + "} layer matmul + bias add");

        //         // Make activation job
        //         activationJob = new tanhJob
        //         {
        //             In = new NativeSlice<float>(mlp.preActivations, preActIndex, preActLength),
        //             Out = new NativeSlice<float>(mlp.activations, actIndex, preActLength)
        //         };

        //         handle = activationJob.Schedule(mlp.numNodes, 64);
        //         handle.Complete();
        //         Debug.Log("Completed {" + l + "} layer activation");
        //     }

        //     // Output layer
        //     // Make operation job
        //     matMulAddJob = new MatMulVecAddVecJob
        //     {
        //         W = new NativeSlice<float>(mlp.weights,
        //             (mlp.numInputs * mlp.numNodes) + ((mlp.numLayers - 1) * mlp.numNodes * mlp.numNodes),
        //             mlp.numOutputs * mlp.numNodes),
        //         A = new NativeSlice<float>(mlp.activations,
        //             (mlp.numLayers - 1) * mlp.numNodes,
        //             mlp.numNodes),
        //         B = new NativeSlice<float>(mlp.biases,
        //             (mlp.numLayers) * mlp.numNodes,
        //             mlp.numOutputs),
        //         AN = new NativeSlice<float>(mlp.preActivations,
        //             (mlp.numLayers) * mlp.numNodes,
        //             mlp.numOutputs),
        //         colsA = mlp.numNodes
        //     };

        //     handle = matMulAddJob.Schedule(mlp.numOutputs, 64);
        //     handle.Complete();
        //     Debug.Log("Completed output layer matmul + bias add");

        //     // Use linear identity activation for output layer 
        //     // Represents direction vector
        //     // Copy preActivation straight across into activation
        //     tanhJob outputAct = new tanhJob
        //     {
        //         In = new NativeSlice<float>(mlp.preActivations,
        //         mlp.numLayers * mlp.numNodes,
        //         mlp.numOutputs), // MxK
        //         Out = new NativeSlice<float>(mlp.activations,
        //         mlp.numLayers * mlp.numNodes,
        //         mlp.numOutputs)
        //     };

        //     handle = outputAct.Schedule(mlp.numOutputs, 64);
        //     handle.Complete();
        //     Debug.Log("Completed output layer activation (tanh)");
        // }

        // //NativeReference<int> selectedIndex = new NativeReference<int>();
        // //SampleBernoulli finalJob = new SampleBernoulli
        // //{
        // //    probabilities = outputs,
        // //    selectedIndex = selectedIndex,
        // //    numValues = mlp.numOutputs
        // //};

        // //handle = activationJob.Schedule(mlp.numNodes, 64);
        // //    handle.Complete();
        // //    Debug.Log("Completed output selection");

        // //    return outputs[selectedIndex.Value];

    }
}