using UnityEngine;
using System.Collections.Generic;
using Unity.Collections;
using AI.Calculation;
using System.Linq;

namespace AI.Controller
{
    public partial struct SubModel
    {
        public void ForwardPass(
            List<float> inputs
            )
        {
            Input(inputs);
            UnityEngine.Debug.Log($"Forward pass of model type {this.name} started with {inputs.Count} inputs.");

            int layerIndex = 0;
            // using var layer = layerTypes.GetEnumerator();
            // using var activation = layerActivations.GetEnumerator();
            while (layerIndex < layerTypes.Count - 1)
            {
                string layer = this.layerTypes[layerIndex];
                string activation = this.layerActivations[layerIndex];
                // UnityEngine.Debug.Log($"Processing {name} layer {layerIndex} with type {layer} and activation {activation}");
                switch (layer.ToLower()) {
                    case "linear":
                        // UnityEngine.Debug.Log($"Accessing layer index {layerIndex} from the following lenghted arrays: \nWeights: {this.weightStartIndices.Count}, {this.weightSizes.Count} \nNodes: {this.layerStartIndices.Count}, {this.layerSizes.Count}");
                        // UnityEngine.Debug.Log($"Matrix sizes of linear layer {layerIndex + 1} used by job: \nWeights: {this.weightStartIndices[layerIndex]}, {this.weightSizes[layerIndex]} \nActivations: {this.layerStartIndices[layerIndex]}, {this.layerSizes[layerIndex]}, \nBiases & Preactivations: {this.layerStartIndices[layerIndex+1]}, {this.layerSizes[layerIndex+1]}");
                        Common.CalcLayerPreactivations(ref this, layerIndex);
                        break;
                    case "head":

                        break;
                }
                switch (activation.ToLower()){
                    case "relu":
                        Common.CalcReLUActivations(ref this, layerIndex + 1);
                        break;
                    case "tanh":
                        Common.CalcTanhActivations(ref this, layerIndex + 1);
                        UnityEngine.Debug.Log($"Applied tanh activation to layer {layerIndex + 1}");
                        break;
                    case "softmax":
                        Common.CalcSoftmaxHead(ref this, layerIndex + 1, 0.1f);
                        break;
                    case "bernoulli":
                        Common.CalcBernoulliHead(ref this, layerIndex + 1);
                        break;
                }
                // layer.MoveNext(); activation.MoveNext();
                layerIndex++;
            }
        }
    }
}