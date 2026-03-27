using System.Data;
using System.Diagnostics;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Unity.Collections;

public struct mlpInstance : System.IDisposable
{
    public int numInputs;
    public int numOutputs;
    public int numLayers;
    public int numNodes;
    public int numWeights;
    public int numBiases;
    public int numActivations;

    // Unity unmanaged arrays for high-performance & no garbage collection
    public NativeArray<float> weights;
    public NativeArray<float> biases;
    public NativeArray<float> preActivations;
    public NativeArray<float> activations;
    public NativeArray<float> layerGrads;
    public NativeArray<float> weightGrads;
    public NativeArray<float> biasGrads;

    /// <summary>
    /// Creates the layers of the network from provided information.
    /// </summary>
    /// <param name="inputCount">Number of inputs to MLP.</param>
    /// <param name="outputCount">Number of hidden layers between MLP input & output.</param>
    /// <param name="layerCount">Number of nodes composing each hidden layer.</param>
    /// <param name="nodeCount">Number of outputs from MLP.</param>
    /// <param name="allocator">Unity class that sets the lifetime of the MLP.</param>
    public mlpInstance(int inputCount, int outputCount, int layerCount, int nodeCount, Allocator allocator = Allocator.Persistent)
    {
        // Set parameters
        numInputs = inputCount;
        numOutputs = outputCount;
        numLayers = layerCount;
        numNodes = nodeCount;

        // Check arguments
        if (numInputs <= 0) { UnityEngine.Debug.LogError("[ERROR] numInputs has not been set to a positive value."); }
        if (numLayers <= 0) { UnityEngine.Debug.LogError("[ERROR] numLayers has not been set to a positive value."); }
        if (numNodes <= 0) { UnityEngine.Debug.LogError("[ERROR] numNodes has not been set to a positive value."); }
        if (numOutputs <= 0) { UnityEngine.Debug.LogError("[ERROR] numOutputs has not been set to a positive value."); }

        // Calculate sizes
        numWeights = (numNodes * numInputs) + ((numNodes * numNodes) * numLayers) + (numOutputs * numNodes);
        numBiases = (numNodes * (numLayers + 1)) + numOutputs;
        numActivations = (numNodes * numLayers + 1) + numOutputs;

        // Allocate space
        weights = new NativeArray<float>(numWeights, allocator);
        biases = new NativeArray<float>(numBiases, allocator);
        preActivations = new NativeArray<float>(numActivations, allocator);
        activations = new NativeArray<float>(numActivations, allocator);
        layerGrads = new NativeArray<float>(numLayers, allocator);
        weightGrads = new NativeArray<float>(numWeights, allocator);
        biasGrads = new NativeArray<float>(numBiases, allocator);
    }

    /// <summary>
    /// Manual freeing of unmanaged memory.
    /// </summary>
    public void Dispose()
    {
        if (weights.IsCreated) weights.Dispose();
        if (biases.IsCreated) biases.Dispose();
        if (preActivations.IsCreated) activations.Dispose();
        if (activations.IsCreated) activations.Dispose();
        if (weightGrads.IsCreated) weightGrads.Dispose();
        if (biasGrads.IsCreated) biasGrads.Dispose();
    }
}