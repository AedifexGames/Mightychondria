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
            List<float> inputs,
            bool debug = false,
            MetricsLog metricsLog = null
            )
        {
            if (debug) UnityEngine.Debug.Log($"Giving inputs {string.Join(", ", inputs)}");
            Input(inputs);
            if (debug) UnityEngine.Debug.Log($"Forward pass of model type {this.name} started with {inputs.Count} inputs.");

            int layerIndex = 0;
            // using var layer = layerTypes.GetEnumerator();
            // using var activation = layerActivations.GetEnumerator();
            while (layerIndex < layerTypes.Count - 1)
            {
                string layer = this.layerTypes[layerIndex];
                string activation = this.layerActivations[layerIndex + 1];
                switch (layer.ToLower()) {
                    case "linear":
                        Common.CalcLayerPreactivations(ref this, layerIndex, debug, metricsLog);
                        break;
                    case "head":

                        break;
                }
                switch (activation.ToLower()){
                    case "relu":
                        Common.CalcReLUActivations(ref this, layerIndex + 1, debug, metricsLog);
                        break;
                    case "tanh":
                        Common.CalcTanhActivations(ref this, layerIndex + 1, debug, metricsLog);
                        if (debug) UnityEngine.Debug.Log($"Applied tanh activation to layer {layerIndex + 1}");
                        break;
                    case "linear":
                        Common.CalcLinearActivations(ref this, layerIndex + 1);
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