using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using AI.Calculation;

namespace AI.Controller
{
    public partial struct SubModel
    {
        public void BackPass(List<float> targets, object lossGrad = null, int minibatchSize = 1, bool debug = false)
        {
            if (debug) UnityEngine.Debug.Log($"[INFO] Back pass of model type {this.name} started.");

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
                        if (debug) UnityEngine.Debug.Log($"[INFO] Copied loss gradients {string.Join(", ", lossGrad)} for model type {this.name}.");
                    } else {NativeArray<float> nativeTargets = new NativeArray<float>(targets.ToArray(), Allocator.Temp);
                        Common.CalcLossGrads(ref this, nativeTargets); 
                        nativeTargets.Dispose();
                        if (debug) UnityEngine.Debug.Log($"[INFO] Calculated loss gradients {string.Join(", ", GetInputGrads())} for model type {this.name}.");
                    }
                    // Pre-Activation // TODO: remove repeated code
                    switch (activation.Current.ToLower()){
                        case "relu":
                            Common.CalcReLUGrads(ref this, layerIndex);
                            break;
                        case "tanh":
                            Common.CalcTanhGrads(ref this, layerIndex);
                            if (debug) UnityEngine.Debug.Log($"[INFO] Applied tanh gradient to layer {layerIndex + 1}");
                            break;
                        case "linear":
                            Common.CalcLinearGrads(ref this, layerIndex);
                            break;
                        case "softmax":
                            Common.CalcSoftmaxGrads(ref this, layerIndex);
                            break;
                        case "bernoulli":
                            break;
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
                            if (debug) UnityEngine.Debug.Log($"[INFO] Applied tanh gradient to layer {layerIndex + 1}");
                            break;
                        case "linear":
                            Common.CalcLinearGrads(ref this, layerIndex);
                            break;
                        case "softmax":
                            Common.CalcSoftmaxGrads(ref this, layerIndex);
                            break;
                        case "bernoulli":
                            break;
                    }
                    // Weight & Bias
                    UnityEngine.Debug.Log($"[INFO] [B] Calculating weight & bias grads for {layer.Current.ToLower()}");
                    switch (layer.Current.ToLower()) {
                        case "linear":
                            Common.CalcLayerWeightGrads(ref this, layerIndex);
                            if (layerIndex > 0) {Common.CalcLayerBiasGrads(ref this, layerIndex);}
                            break;
                        case "head":
                            break;
                    }
                }
                layerIndex--;
            }
        }

        public void NarrowBackPass(List<float> targets, object lossGrad = null, bool debug = false)
        {
            if (debug) UnityEngine.Debug.Log($"[INFO] [A] Narrow back pass of model type {this.name} started.");
            List<string> reverseLayerTypes = new(layerTypes);
            reverseLayerTypes.Reverse();
            List<string> reverseLayerActivations = new(layerActivations);
            reverseLayerActivations.Reverse();

            int layerIndex = layerTypes.Count - 1;
            using var layer = reverseLayerTypes.GetEnumerator();
            using var activation = reverseLayerActivations.GetEnumerator();

            while (layer.MoveNext() && activation.MoveNext())
            {
                if (debug) UnityEngine.Debug.Log($"[INFO] [A] Back pass at layer index {layerIndex}");
                // Loss
                if (layerIndex == layerTypes.Count - 1) {
                    if (lossGrad != null) {
                        Common.CopyLossGrads(ref this, lossGrad);
                        if (debug) UnityEngine.Debug.Log($"[INFO] [A] Copied loss gradients {string.Join(", ", lossGrad)} for model type {this.name}.");
                    } else {NativeArray<float> nativeTargets = new NativeArray<float>(targets.ToArray(), Allocator.Temp);
                        Common.CalcLossGrads(ref this, nativeTargets); 
                        nativeTargets.Dispose();
                        if (debug) UnityEngine.Debug.Log($"[INFO] [A] Calculated loss gradients {string.Join(", ", GetInputGrads())} for model type {this.name}.");
                    }
                    // Pre-Activation
                    switch (activation.Current.ToLower()){
                        case "relu":
                            Common.CalcReLUGrads(ref this, layerIndex);
                            break;
                        case "tanh":
                            Common.CalcTanhGrads(ref this, layerIndex);
                            if (debug) UnityEngine.Debug.Log($"[INFO] Applied tanh gradient to layer {layerIndex + 1}");
                            break;
                        case "linear":
                            Common.CalcLinearGrads(ref this, layerIndex);
                            break;
                        case "softmax":
                            Common.CalcSoftmaxGrads(ref this, layerIndex);
                            break;
                        case "bernoulli":
                            break;
                    }
                }
                // Activation
                else {Common.CalcLayerActivationGrads(ref this, layerIndex);

                    List<float> activationGradsList = new();
                    for (int i = layerStartIndices[layerIndex]; i < layerStartIndices[layerIndex] + layerSizes[layerIndex]; i++)
                    {
                        activationGradsList.Add(activationGrads[i]);
                    }

                    if (debug) UnityEngine.Debug.Log($"[INFO] [A] Calculated activation gradients {string.Join(", ", activationGradsList)} for model type {this.name} at layer index {layerIndex}.");
                    // Pre-Activation
                    switch (activation.Current.ToLower()){
                        case "relu":
                            Common.CalcReLUGrads(ref this, layerIndex);
                            break;
                        case "tanh":
                            Common.CalcTanhGrads(ref this, layerIndex);
                            if (debug) UnityEngine.Debug.Log($"[INFO] Applied tanh gradient to layer {layerIndex + 1}");
                            break;
                        case "linear":
                            Common.CalcLinearGrads(ref this, layerIndex);
                            break;
                        case "softmax":
                            Common.CalcSoftmaxGrads(ref this, layerIndex);
                            break;
                        case "bernoulli":
                            break;
                    }
                }
                layerIndex--;
            }
        }

        public List<float> GetInputGrads()
        {
            List<float> inputGrads = new List<float>();
            for (int i = 0; i < layerSizes[0]; i++)
            {
                inputGrads.Add(activationGrads[layerStartIndices[0] + i]);
            }
            return inputGrads;
        }
    }
}