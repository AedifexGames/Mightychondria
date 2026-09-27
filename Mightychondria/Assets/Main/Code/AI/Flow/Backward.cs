using System.Collections.Generic;
using Assets.Main.Code.AI.Controller;
using Unity.Collections;
using UnityEngine;
using Assets.Main.Code.AI.Calculation;

namespace Assets.Main.Code.AI.Controller
{
    public partial struct SubModel
    {
        public void BackPass(NativeArray<float> targets)
        {
            List<string> reverseLayerTypes = new(layerTypes);
            reverseLayerTypes.Reverse();
            List<string> reverseLayerActivations = new(layerActivations);
            reverseLayerActivations.Reverse();

            int layerIndex = layerTypes.Count - 1;
            using var layer = reverseLayerTypes.GetEnumerator();
            using var activation = reverseLayerActivations.GetEnumerator();

            // TODO: split targets based on batch

            while (layer.MoveNext() && activation.MoveNext())
            {
                // Loss
                if (layerIndex == layerTypes.Count - 1) {Common.CalcLossGrads(ref this, targets);}
                // Activation
                else {Common.CalcLayerActivationGrads(ref this, layerIndex);}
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
                // Weight & Bias
                switch (layer.Current.ToLower()) {
                    case "linear":
                        Common.CalcLayerWeightGrads(ref this, layerIndex);
                        if (layerIndex > 0) {Common.CalcLayerBiasGrads(ref this, layerIndex);}
                        break;
                    case "head":
                        break;
                }
                layerIndex--;
            }
        }
    }
}