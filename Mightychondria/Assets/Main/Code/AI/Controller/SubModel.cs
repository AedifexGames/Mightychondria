using UnityEngine;
using System;
using Unity.Collections;
using Assets.Main.Code.AI.Controller.Customization;
using System.Collections.Generic;

namespace Assets.Main.Code.AI.Controller
{
    public partial struct SubModel : System.IDisposable
    {
        [SerializeField] private readonly ModelSpecAsset modelspec;
        
        public string name;
        
        // Hyper Parameters
        public float learningRate;
        public int batchSize; // num examples per update
        public int epochs;
        public string lossType;
        public string optimizer;
       
        // Layer Information
        public List<int> layerSizes;
        public List<int> layerStartIndices;
        public List<int> weightSizes;
        public List<int> weightStartIndices;
        public List<string> layerTypes;
        public List<string> layerActivations;

        // Unity unmanaged arrays for high-performance & no garbage collection
        public NativeArray<float> weights;
        public NativeArray<float> biases;
        public NativeArray<float> preActivations;
        public NativeArray<float> activations;
        public NativeArray<float> activationGrads;
        public NativeArray<float> preActivationGrads;
        public NativeArray<float> weightGrads;
        public NativeArray<float> biasGrads;

        public SubModel(ModelSpecAsset spec, Allocator allocator = Allocator.Persistent)
        {
            modelspec = spec;
            name = modelspec.name;
            learningRate = batchSize = epochs = 0;
            lossType = optimizer = "";
            layerSizes 
                = layerStartIndices 
                = weightSizes 
                = weightStartIndices 
                = new();
            layerTypes
                = layerActivations 
                = new();
            weights 
                = biases 
                = preActivations 
                = activations 
                = activationGrads 
                = preActivationGrads
                = weightGrads 
                = biasGrads 
                = new();
            Instantiation.GetArchitecture(ref this, spec);
            Instantiation.GetWeightSizes(ref this);
            Instantiation.GetLayerStartIndices(ref this);
            Instantiation.GetWeightStartIndices(ref this);
            Instantiation.AllocateMemory(ref this, allocator);
        }

        public void Dispose()
        {
            // TODO: add logic to call approprate Saving functions before disposal.
            if (weights.IsCreated) weights.Dispose();
            if (biases.IsCreated) biases.Dispose();
            if (preActivations.IsCreated) preActivations.Dispose();
            if (activations.IsCreated) activations.Dispose();
            if (activationGrads.IsCreated) activationGrads.Dispose();
            if (preActivationGrads.IsCreated) preActivationGrads.Dispose();
            if (weightGrads.IsCreated) weightGrads.Dispose();
            if (biasGrads.IsCreated) biasGrads.Dispose();
        }
    }
}