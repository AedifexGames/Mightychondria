using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor.ShaderGraph.Serialization;

namespace Assets.Main.Code.AI.Controller.Customization
{
    [CreateAssetMenu(fileName = "NewModelSpec", menuName = "AI Model Specification", order = 0)]
    public class ModelSpecAsset : ScriptableObject 
    {
        public VersioningStruct Versioning;
        public List<HyperParametersStruct> HyperParameters;
        public List<ArchitectureStruct> Architecture;
        public List<ObservationsStruct> Observations;
    }

    [Serializable]
    public struct VersioningStruct
    {
        public string Name;
        public string Value;
        [TextArea(3, 5)]
        public string ExperimentDescription;
    }

    [Serializable]
    public struct HyperParametersStruct
    {
        public string SubModelName;
        public float LearningRate;
        public int BatchSize;
        public int Epochs;
        public string LossType;
        public string Optimizer;
        public List<float> optimizerArgs;
    }

    [Serializable]
    public struct LayerStruct
    {
        public string Type;
        public int Size;
        public string Activation;
    }

    [Serializable]
    public struct ArchitectureStruct
    {
        public string SubModelName;
        public List<LayerStruct> Layers;
        public List<WhistleToggle> Whitsles;
    }

    [Serializable]
    public class WhistleToggle
    {
        public string FeatureName;
        public bool IsEnabled;
    }

    [Serializable]
    public struct OutputStruct
    {
        public string Source;
        public List<int> Mask;
    }

    [Serializable]
    public struct ObservationsStruct
    {
        public string SubModelName;
        public List<OutputStruct> Output;
        public List<string> Exogenous;
        public List<string> Endogenous;
        public List<string> Environment;
    }
}