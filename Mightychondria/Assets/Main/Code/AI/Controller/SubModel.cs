using UnityEngine;
using System;
using Unity.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace AI.Controller
{
    public partial struct SubModel : System.IDisposable
    {
        public string name;
        public string version;
        public string description;
        
        // Hyper Parameters
        public float learningRate;
        public int batchSize; // num examples per update
        public int epochs;
        public string lossType;
        public string optimizer;
        public greekValues optimizerArgs;
       
        // Layer Information
        public List<int> layerSizes;
        public int replayBufferSize;
        public int numSteps;
        public List<int> layerStartIndices;
        public List<int> weightSizes;
        public List<int> weightStartIndices;
        public List<string> layerTypes;
        public List<string> layerActivations;
        public int adamStep;

        // Unity unmanaged arrays for high-performance & no garbage collection
        public NativeArray<float> weights;
        public NativeArray<float> mWeights;
        public NativeArray<float> vWeights;
        public NativeArray<float> biases;
        public NativeArray<float> mBiases;
        public NativeArray<float> vBiases;
        public NativeArray<float> preActivations;
        public NativeArray<float> activations;
        public NativeArray<float> activationGrads;
        public NativeArray<float> preActivationGrads;
        public NativeArray<float> weightGrads;
        public NativeArray<float> biasGrads;

        public SubModel(ModelSpecAsset spec, string subName, Allocator allocator = Allocator.Persistent)
        {
            name = subName;
            version = spec.Versioning.Value;
            description = spec.Versioning.ExperimentDescription;
            learningRate = batchSize = epochs = 0;
            lossType = optimizer = "";
            replayBufferSize = numSteps = 0;
            optimizerArgs = new();
            layerSizes = new();
            layerStartIndices = new();
            weightSizes = new();
            weightStartIndices = new();
            layerTypes = new();
            layerActivations = new();
            weights = new();
            mWeights = new();
            vWeights = new();
            biases = new();
            mBiases = new();
            vBiases = new();
            adamStep = 0;
            preActivations = new();
            activations = new();
            activationGrads = new();
            preActivationGrads = new();
            weightGrads = new();
            biasGrads = new();
            Instantiation.GetArchitecture(ref this, spec);
            Instantiation.GetHyperParameters(ref this, spec);
            Instantiation.GetWeightSizes(ref this);
            Instantiation.GetLayerStartIndices(ref this);
            Instantiation.GetWeightStartIndices(ref this);
            Instantiation.AllocateMemory(ref this, allocator);
        }

        public void Dispose()
        {
            // TODO: add logic to call approprate Saving functions before disposal.
            if (weights.IsCreated) weights.Dispose();
            if (mWeights.IsCreated) mWeights.Dispose();
            if (vWeights.IsCreated) vWeights.Dispose();
            if (biases.IsCreated) biases.Dispose();
            if (mBiases.IsCreated) mBiases.Dispose();
            if (vBiases.IsCreated) vBiases.Dispose();
            if (preActivations.IsCreated) preActivations.Dispose();
            if (activations.IsCreated) activations.Dispose();
            if (activationGrads.IsCreated) activationGrads.Dispose();
            if (preActivationGrads.IsCreated) preActivationGrads.Dispose();
            if (weightGrads.IsCreated) weightGrads.Dispose();
            if (biasGrads.IsCreated) biasGrads.Dispose();
        }

        public void OnDestroy()
        {
            // TODO: add logic to call approprate Saving functions before disposal.
            if (weights.IsCreated) weights.Dispose();
            if (mWeights.IsCreated) mWeights.Dispose();
            if (vWeights.IsCreated) vWeights.Dispose();
            if (biases.IsCreated) biases.Dispose();
            if (mBiases.IsCreated) mBiases.Dispose();
            if (vBiases.IsCreated) vBiases.Dispose();
            if (preActivations.IsCreated) preActivations.Dispose();
            if (activations.IsCreated) activations.Dispose();
            if (activationGrads.IsCreated) activationGrads.Dispose();
            if (preActivationGrads.IsCreated) preActivationGrads.Dispose();
            if (weightGrads.IsCreated) weightGrads.Dispose();
            if (biasGrads.IsCreated) biasGrads.Dispose();
        }

        public void Input(List<float> inputs)
        {
            if (inputs.Count() != layerSizes[0]) {UnityEngine.Debug.LogError($"Input size mismatch: \n{inputs.Count} Inputs: {string.Join(", ", inputs)}, \nInput Size: {layerSizes[0]};"); return;}
            for (int i = 0; i < layerSizes[0]; i++) { activations[i] = inputs[i]; }
        }

        public readonly NativeSlice<float> Output(int lastIndex=1)
        {
            return new NativeSlice<float>(activations, layerStartIndices[^lastIndex], layerSizes[^lastIndex]);
        }

        public void Save(string path) => File.WriteAllText(path, JsonUtility.ToJson(this, true));
        public void Load(string path)
        {
            object boxed = this;
            JsonUtility.FromJsonOverwrite(File.ReadAllText(path), boxed);
            this = (SubModel)boxed;
        }

        public void SaveWeights(string path) => File.WriteAllText(path, JsonUtility.ToJson(new wieghtsLists
        {
            weightsList = weights.ToList(),
            mWeightsList = mWeights.ToList(),
            vWeightsList = vWeights.ToList(),
            biasesList = biases.ToList(),
            mBiasesList = mBiases.ToList(),
            vBiasesList = vBiases.ToList(),
            preActivationsList = preActivations.ToList(),
            activationsList = activations.ToList(),
            activationGradsList = activationGrads.ToList(),
            preActivationGradsList = preActivationGrads.ToList(),
            weightGradsList = weightGrads.ToList(),
            biasGradsList = biasGrads.ToList()
        }, true));

        public void LoadWeights(string path)
        {
            wieghtsLists loadedWeights = JsonUtility.FromJson<wieghtsLists>(File.ReadAllText(path));
            weights.CopyFrom(loadedWeights.weightsList.ToArray());
            mWeights.CopyFrom(loadedWeights.mWeightsList.ToArray());
            vWeights.CopyFrom(loadedWeights.vWeightsList.ToArray());
            biases.CopyFrom(loadedWeights.biasesList.ToArray());
            mBiases.CopyFrom(loadedWeights.mBiasesList.ToArray());
            vBiases.CopyFrom(loadedWeights.vBiasesList.ToArray());
            preActivations.CopyFrom(loadedWeights.preActivationsList.ToArray());
            activations.CopyFrom(loadedWeights.activationsList.ToArray());
            activationGrads.CopyFrom(loadedWeights.activationGradsList.ToArray());
            preActivationGrads.CopyFrom(loadedWeights.preActivationGradsList.ToArray());
            weightGrads.CopyFrom(loadedWeights.weightGradsList.ToArray());
            biasGrads.CopyFrom(loadedWeights.biasGradsList.ToArray());
        }
    }
}