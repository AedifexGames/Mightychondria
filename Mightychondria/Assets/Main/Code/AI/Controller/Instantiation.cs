using System.Data;
using System.Diagnostics;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Unity.Collections;
using Assets.Main.Code.AI.Controller.Customization;

namespace Assets.Main.Code.AI.Controller
{
    public struct SubModel : System.IDisposable
    {
        [SerializeField] private readonly ModelSpecAsset modelspec;

        public string name;
        public List<int> layerSizes;
        public List<int> layerStartIndices;
        public List<int> weightSizes;
        public List<int> weightStartIndices;
        public List<string> layerTypes;

        // Unity unmanaged arrays for high-performance & no garbage collection
        public NativeArray<float> weights;
        public NativeArray<float> biases;
        public NativeArray<float> preActivations;
        public NativeArray<float> activations;
        public NativeArray<float> layerGrads;
        public NativeArray<float> weightGrads;
        public NativeArray<float> biasGrads;

        public SubModel(ModelSpecAsset spec, Allocator allocator = Allocator.Persistent)
        {
            modelspec = spec;
            name = modelspec.name;
            layerSizes 
                = layerStartIndices 
                = weightSizes 
                = weightStartIndices 
                = new();
            layerTypes = new();
            weights 
                = biases 
                = preActivations 
                = activations 
                = layerGrads 
                = weightGrads 
                = biasGrads 
                = new();
            GetArchitecture();
            GetWeightSizes();
            GetLayerStartIndices();
            GetWeightStartIndices();
            AllocateMemory(allocator);
        }

        public readonly void GetArchitecture()
        {
            List<ArchitectureStruct> architectures = modelspec.Architecture;
            foreach (ArchitectureStruct architecture in architectures)
            {
                if (architecture.SubModelName == name)
                {
                    List<LayerStruct> Layers = architecture.Layers;
                    foreach (LayerStruct layer in Layers)
                    {
                        layerSizes.Add(layer.Size);
                        layerTypes.Add(layer.Type);
                    }
                    break;
                }
            }
        }

        public void AllocateMemory(Allocator allocator = Allocator.Persistent)
        {
            int totalNodes = layerSizes.Sum();
            int numWeights = weightSizes.Sum();

            weights = new NativeArray<float>(numWeights, allocator);
            biases = new NativeArray<float>(totalNodes, allocator);
            preActivations = new NativeArray<float>(totalNodes, allocator);
            activations = new NativeArray<float>(totalNodes, allocator);
            layerGrads = new NativeArray<float>(totalNodes, allocator);
            weightGrads = new NativeArray<float>(numWeights, allocator);
            biasGrads = new NativeArray<float>(totalNodes, allocator);
        }

        public void GetLayerStartIndices()
        {
            layerStartIndices = new List<int>();
            int startIndex = 0;
            foreach (int size in layerSizes)
            {
                layerStartIndices.Add(startIndex);
                startIndex += size;
            }
        }

        public void GetWeightStartIndices()
        {
            weightStartIndices = new List<int>();
            int startIndex = 0;
            foreach (int size in weightSizes)
            {
                weightStartIndices.Add(startIndex);
                startIndex += size;
            }
        }

        public void GetWeightSizes()
        {
            weightSizes = new List<int>();
            for (int i = 0; i < layerSizes.Count - 1; i++)
            {
                weightSizes.Add(layerSizes[i] * layerSizes[i + 1]);
            }
        }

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