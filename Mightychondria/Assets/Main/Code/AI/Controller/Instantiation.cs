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


namespace AI.Controller
{
    public static class Instantiation
    {
        public static void GetArchitecture(ref SubModel model, ModelSpecAsset modelspec)
        {
            List<ArchitectureStruct> architectures = modelspec.Architecture;
            foreach (ArchitectureStruct architecture in architectures)
            {
                if (architecture.SubModelName == model.name)
                {
                    List<LayerStruct> Layers = architecture.Layers;
                    foreach (LayerStruct layer in Layers)
                    {
                        model.layerSizes.Add(layer.Size);
                        model.layerTypes.Add(layer.Type);
                        model.layerActivations.Add(layer.Activation);
                    }
                    break;
                }
            }
        }

        public static void GetHyperParameters(ref SubModel model, ModelSpecAsset modelspec)
        {
            List<HyperParametersStruct> hyperParameterSets = modelspec.HyperParameters;
            foreach (HyperParametersStruct hyperParameterSet in hyperParameterSets)
            {
                if (hyperParameterSet.SubModelName == model.name)
                {
                    model.learningRate = hyperParameterSet.LearningRate;
                    model.batchSize = hyperParameterSet.BatchSize;
                    model.epochs = hyperParameterSet.Epochs;
                    model.lossType = hyperParameterSet.LossType;
                    model.optimizer = hyperParameterSet.Optimizer;
                    model.replayBufferSize = hyperParameterSet.ReplayBufferSize;
                    model.numSteps = hyperParameterSet.NumStepsPerIteration;
                    model.optimizerArgs = hyperParameterSet.optimizerArgs; // TODO: double check this
                    break;
                }
            }
        }

        // TODO: Get observations mask

        public static void AllocateMemory(ref SubModel model, Allocator allocator = Allocator.Persistent)
        {
            int totalNodes = model.layerSizes.Sum();
            int numWeights = model.weightSizes.Sum();

            model.weights = new NativeArray<float>(numWeights, allocator);
            model.mWeights = new NativeArray<float>(numWeights, allocator);
            model.vWeights = new NativeArray<float>(numWeights, allocator);
            model.biases = new NativeArray<float>(totalNodes, allocator);
            model.mBiases = new NativeArray<float>(totalNodes, allocator);
            model.vBiases = new NativeArray<float>(totalNodes, allocator);
            model.preActivations = new NativeArray<float>(totalNodes, allocator);
            model.activations = new NativeArray<float>(totalNodes, allocator);
            model.activationGrads = new NativeArray<float>(totalNodes, allocator);
            model.preActivationGrads = new NativeArray<float>(totalNodes, allocator);
            model.weightGrads = new NativeArray<float>(numWeights, allocator);
            model.biasGrads = new NativeArray<float>(totalNodes, allocator);
        }

        public static void GetLayerStartIndices(ref SubModel model)
        {
            model.layerStartIndices = new List<int>();
            int startIndex = 0;
            foreach (int size in model.layerSizes)
            {
                model.layerStartIndices.Add(startIndex);
                startIndex += size;
            }
        }

        public static void GetWeightStartIndices(ref SubModel model)
        {
            model.weightStartIndices = new List<int>();
            int startIndex = 0;
            foreach (int size in model.weightSizes)
            {
                model.weightStartIndices.Add(startIndex);
                startIndex += size;
            }
        }

        public static void GetWeightSizes(ref SubModel model)
        {
            model.weightSizes = new List<int>();
            for (int i = 0; i < model.layerSizes.Count() - 1; i++)
            {
                model.weightSizes.Add(model.layerSizes[i] * model.layerSizes[i + 1]);
            }
        }
    }
}