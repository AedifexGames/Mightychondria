using System.Data;
using System.Diagnostics;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Unity.Collections;
using AI.Customization;

namespace AI.Controller
{
    public struct mlpInstance : System.IDisposable
    {
        // TODO: Need to overhaul how this function creates the instance based on the customizability JSON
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
            // TODO: add logic to call approprate Saving functions before disposal.
            if (weights.IsCreated) weights.Dispose();
            if (biases.IsCreated) biases.Dispose();
            if (preActivations.IsCreated) preActivations.Dispose();
            if (activations.IsCreated) activations.Dispose();
            if (layerGrads.IsCreated) layerGrads.Dispose();
            if (weightGrads.IsCreated) weightGrads.Dispose();
            if (biasGrads.IsCreated) biasGrads.Dispose();
        }

        public mlpInstance InitializeModel()
        {
            // Initialize model
            model = new mlpInstance(mlpDefaultValues[0], mlpDefaultValues[1], mlpDefaultValues[2], mlpDefaultValues[3]);
            mlpInstance.GaussianInitialization(ref model);

            //#################
            Debug.Log("[INFO] Initialized new model with default values. Model path: " + modelPath);

            if (model.weights.IsCreated)
            {
                Debug.Log($"[MLP] Weights array is created. Length: {model.weights.Length}");
                // Optionally print the first few weights to check if filled

                int printCount = Mathf.Min(5, model.weights.Length);
                string weightsPreview = "";
                for (int i = 0; i < printCount; i++)
                    weightsPreview += model.weights[i] + (i < printCount - 1 ? ", " : "");

                Debug.Log($"[MLP] First {printCount} weights: {weightsPreview}");
            }
            else
            {
                Debug.LogWarning("[MLP] Weights array is NOT created!");
            }
            //#################

            return model;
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

    public struct submodel : System.IDisposable
    {
        public string name;
        public List<int> layerSizes;
        public List<string> layerTypes;

        // Unity unmanaged arrays for high-performance & no garbage collection
        public NativeArray<float> weights;
        public NativeArray<float> biases;
        public NativeArray<float> preActivations;
        public NativeArray<float> activations;
        public NativeArray<float> layerGrads;
        public NativeArray<float> weightGrads;
        public NativeArray<float> biasGrads;

        public mlpInstance(string name, SpecificationStruct spec, Allocator allocator = Allocator.Persistent)
        {
            this.name = name;
            GetArchitecture(spec);
        }

        public void GetArchitecture(SpecificationStruct spec)
        {
            List<ArchitectureStruct> architectures = spec.architectures;
            foreach (ArchitectureStruct architecture in architectures)
            {
                if (architecture.name == this.name)
                {
                    List<LayerStruct> Layers = architecture.Layers;
                    foreach (LayerStruct layer in Layers)
                    {
                        this.layerSizes.Add(layer.size);
                        this.layerTypes.Add(layer.type);
                    }
                    break;
                }
            }
        }

        public

        public void Dispose()
        {
            // TODO: add logic to call approprate Saving functions before disposal.
            if (weights.IsCreated) weights.Dispose();
            if (biases.IsCreated) biases.Dispose();
            if (preActivations.IsCreated) preActivations.Dispose();
            if (activations.IsCreated) activations.Dispose();
            if (layerGrads.IsCreated) layerGrads.Dispose();
            if (weightGrads.IsCreated) weightGrads.Dispose();
            if (biasGrads.IsCreated) biasGrads.Dispose();
        }
    }
}