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

        // inputSizeOverride > 0 replaces the input layer size from the spec, so the observation layout decides it at runtime
        public SubModel(ModelSpecAsset spec, string subName, Allocator allocator = Allocator.Persistent, int inputSizeOverride = -1)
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
            if (layerSizes.Count < 2) throw new ArgumentException($"[ERROR] {spec.name} has no architecture with at least 2 layers for '{subName}'.");
            if (inputSizeOverride > 0 && layerSizes[0] != inputSizeOverride)
            {
                UnityEngine.Debug.Log($"[INFO] {subName}: input layer set to {inputSizeOverride} from the observation layout ({spec.name} says {layerSizes[0]}).");
                layerSizes[0] = inputSizeOverride;
            }
            Instantiation.GetHyperParameters(ref this, spec);
            Instantiation.GetWeightSizes(ref this);
            Instantiation.GetLayerStartIndices(ref this);
            Instantiation.GetWeightStartIndices(ref this);
            Instantiation.AllocateMemory(ref this, allocator);
        }

        public static bool SpecHas(ModelSpecAsset spec, string subName)
        {
            if (spec == null || spec.Architecture == null) return false;
            foreach (ArchitectureStruct architecture in spec.Architecture)
                if (architecture.SubModelName == subName && architecture.Layers != null && architecture.Layers.Count >= 2) return true;
            return false;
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
            Dispose();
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

        // Overwrites every serialized field, including the layer lists, so only use it when the saved architecture is known to match
        public void Load(string path)
        {
            object boxed = this;
            JsonUtility.FromJsonOverwrite(File.ReadAllText(path), boxed);
            this = (SubModel)boxed;
        }

        // Loads weights only when the saved layer sizes match this model's. Hyperparameters stay as the spec sets them
        // Returns false (and leaves the model untouched apart from a failed weight copy) when anything doesn't fit
        public bool TryLoad(string headerPath, string weightsPath, out string reason)
        {
            reason = null;
            try
            {
                if (!File.Exists(headerPath) || !File.Exists(weightsPath)) { reason = "no saved files"; return false; }

                SubModel saved = default;
                object boxed = saved;
                JsonUtility.FromJsonOverwrite(File.ReadAllText(headerPath), boxed);
                saved = (SubModel)boxed;

                if (saved.layerSizes == null || !saved.layerSizes.SequenceEqual(layerSizes))
                {
                    reason = $"saved layers [{(saved.layerSizes == null ? "" : string.Join(", ", saved.layerSizes))}] != current [{string.Join(", ", layerSizes)}]";
                    return false;
                }

                LoadWeights(weightsPath);
                adamStep = saved.adamStep;
                return true;
            }
            catch (Exception e) { reason = e.Message; return false; }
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
            if (loadedWeights.weightsList == null || loadedWeights.weightsList.Count != weights.Length || loadedWeights.biasesList == null || loadedWeights.biasesList.Count != biases.Length)
                throw new InvalidDataException($"[ERROR] {path} holds {loadedWeights.weightsList?.Count} weights / {loadedWeights.biasesList?.Count} biases, {name} has {weights.Length} / {biases.Length}.");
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
