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
    public int totalNodes;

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
        numWeights = calcNumWeights(inputCount, outputCount, layerCount, nodeCount);
        totalNodes = calcTotalNodes(outputCount, layerCount, nodeCount);

        // Allocate space
        weights = new NativeArray<float>(numWeights, allocator);
        biases = new NativeArray<float>(totalNodes, allocator);
        preActivations = new NativeArray<float>(totalNodes, allocator);
        activations = new NativeArray<float>(totalNodes, allocator);
        layerGrads = new NativeArray<float>(totalNodes, allocator);
        weightGrads = new NativeArray<float>(numWeights, allocator);
        biasGrads = new NativeArray<float>(totalNodes, allocator);
    }

    /// <summary>
    /// Manual freeing of unmanaged memory.
    /// </summary>
    public void Dispose()
    {
        if (weights.IsCreated) weights.Dispose();
        if (biases.IsCreated) biases.Dispose();
        if (preActivations.IsCreated) preActivations.Dispose();
        if (activations.IsCreated) activations.Dispose();
        if (layerGrads.IsCreated) layerGrads.Dispose();
        if (weightGrads.IsCreated) weightGrads.Dispose();
        if (biasGrads.IsCreated) biasGrads.Dispose();
    }

    public static void GaussianInitialization(ref mlpInstance mlp, float stdDev = 0.1f)
    {
        // Could be parallelized
        for (int i = 0; i < mlp.numWeights; i++)
        {
            mlp.weights[i] = RandomGaussian(0f, stdDev);
        }
    }

    public void HeInitialization()
    {

    }

    /// <summary>
    /// Generates a random number following a Gaussian (normal) distribution.
    /// </summary>
    /// <param name="mean">The mean of the distribution.</param>
    /// <param name="stdDev">The standard deviation of the distribution.</param>
    /// <returns>A random float sampled from the Gaussian distribution.</returns>
    private static float RandomGaussian(float mean, float stdDev)
    {
        // Can us Unity.Mathematics.Random when parallelizing for burst compilation
        // Use Box-Muller transform to generate a Gaussian distributed random number (can't use PDF)
        float u1 = Random.value; // Uniform(0,1) random number
        float u2 = Random.value; // Uniform(0,1) random number
        float randStdNormal = Mathf.Sqrt(-2.0f * Mathf.Log(u1)) * Mathf.Sin(2.0f * Mathf.PI * u2); // Standard normal (0,1)
        return mean + stdDev * randStdNormal; // Scale to the desired mean and standard deviation
    }

    public static int calcNumWeights(int inputCount, int outputCount, int layerCount, int nodeCount)
    {
        return (nodeCount * inputCount) + ((nodeCount * nodeCount) * (layerCount - 1)) + (outputCount * nodeCount);
    }


    public static int calcTotalNodes(int outputCount, int layerCount, int nodeCount)
    {
        return (nodeCount * layerCount) + outputCount;
    }
}