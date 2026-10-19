using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using AI.Calculation;

namespace AI.Controller
{
    public partial struct SubModel
    {
        public void BackPass(List<float> targets, object lossGrad = null)
        {
            UnityEngine.Debug.Log($"Back pass of model type {this.name} started.");

            List<string> reverseLayerTypes = new(layerTypes);
            reverseLayerTypes.Reverse();
            List<string> reverseLayerActivations = new(layerActivations);
            reverseLayerActivations.Reverse();

            int layerIndex = layerTypes.Count - 1;
            using var layer = reverseLayerTypes.GetEnumerator();
            using var activation = reverseLayerActivations.GetEnumerator();

            while (layer.MoveNext() && activation.MoveNext())
            {
                // Loss
                if (layerIndex == layerTypes.Count - 1) {
                    if (lossGrad != null) {
                        Common.CopyLossGrads(ref this, lossGrad);
                    } else {NativeArray<float> nativeTargets = new NativeArray<float>(targets.ToArray(), Allocator.Temp);
                        Common.CalcLossGrads(ref this, nativeTargets); 
                        nativeTargets.Dispose();
                    }
                }
                // Activation
                else {Common.CalcLayerActivationGrads(ref this, layerIndex);
                    // Pre-Activation
                    switch (activation.Current.ToLower()){
                        case "relu":
                            Common.CalcReLUGrads(ref this, layerIndex);
                            break;
                        case "tanh":
                            Common.CalcTanhGrads(ref this, layerIndex);
                            UnityEngine.Debug.Log($"Applied tanh gradient to layer {layerIndex + 1}");
                            break;
                        case "softmax":
                            Common.CalcSoftmaxGrads(ref this, layerIndex);
                            break;
                        case "bernoulli":
                            break;
                    }
                    // Weight & Bias
                    switch (layer.Current.ToLower()) {
                        case "linear":
                            Common.CalcLayerWeightGrads(ref this, layerIndex);
                            if (layerIndex > 0) {Common.CalcLayerBiasGrads(ref this, layerIndex);}
                            UnityEngine.Debug.Log($"Applied weights & biases gradient to layer {layerIndex + 1}");
                            break;
                        case "head":
                            break;
                    }
                    layerIndex--;
                }
            }
        }

        public void NarrowBackPass(List<float> targets, object lossGrad = null)
        {
            UnityEngine.Debug.Log($"Narrow back pass of model type {this.name} started.");
            List<string> reverseLayerTypes = new(layerTypes);
            reverseLayerTypes.Reverse();
            List<string> reverseLayerActivations = new(layerActivations);
            reverseLayerActivations.Reverse();

            int layerIndex = layerTypes.Count - 1;
            using var layer = reverseLayerTypes.GetEnumerator();
            using var activation = reverseLayerActivations.GetEnumerator();

            while (layer.MoveNext() && activation.MoveNext())
            {
                // Loss
                if (layerIndex == layerTypes.Count - 1) {
                    if (lossGrad != null) {
                        Common.CopyLossGrads(ref this, lossGrad);
                    } else {NativeArray<float> nativeTargets = new NativeArray<float>(targets.ToArray(), Allocator.Temp);
                        Common.CalcLossGrads(ref this, nativeTargets); 
                        nativeTargets.Dispose();
                    }
                }
                // Activation
                else {Common.CalcLayerActivationGrads(ref this, layerIndex);
                    // Pre-Activation
                    switch (activation.Current.ToLower()){
                        case "relu":
                            Common.CalcReLUGrads(ref this, layerIndex);
                            break;
                        case "tanh":
                            Common.CalcTanhGrads(ref this, layerIndex);
                            break;
                        case "softmax":
                            Common.CalcSoftmaxGrads(ref this, layerIndex);
                            break;
                        case "bernoulli":
                            break;
                    }
                    layerIndex--;
                }
            }
        }

        public List<float> GetInputGrads()
        {
            UnityEngine.Debug.Log($"Getting input gradients of model type {this.name}.");
            List<float> inputGrads = new List<float>();
            for (int i = 0; i < layerSizes[0]; i++)
            {
                inputGrads.Add(activationGrads[layerStartIndices[0] + i]);
            }
            return inputGrads;
        }
    }
}