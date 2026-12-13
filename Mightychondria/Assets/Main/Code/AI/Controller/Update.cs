using UnityEngine;
using System;
using Unity.Jobs;
using AI.Calculation;

namespace AI.Controller
{
    public partial struct SubModel
    {
        public delegate void BiasUpdate(ref SubModel model, int layerIndex, bool debug = false, MetricsLog metricsLog = null);
        public delegate void WeightsUpdate(ref SubModel model, int layerIndex, bool debug = false, MetricsLog metricsLog = null);

        public void UpdatePass(bool debug = false, MetricsLog metricsLog = null)
        {
            WeightsUpdate OptimizeWeights;
            BiasUpdate OptimizeBiases;
            
            switch (optimizer.ToLower())
            {
                case "sgd":
                    if (debug) UnityEngine.Debug.Log($"[INFO] [C] ({this.name}) Using SGD");
                    OptimizeWeights = Common.SGDWeightsUpdate;
                    OptimizeBiases = Common.SGDBiasUpdate;
                    break;
                case "adam":
                    if (debug) UnityEngine.Debug.Log($"[INFO] [C] ({this.name}) Using Adam");
                    adamStep++;
                    OptimizeWeights = Common.AdamWeightsUpdate;
                    OptimizeBiases = Common.AdamBiasUpdate;
                    break;
                default:
                    Debug.LogError($"[ERROR] Optimizer type mismatch. Received {optimizer.ToLower()} from {name}");
                    return;
            }

            int layerIndex = 0;
            // using var layer = layerTypes.GetEnumerator();
            // using var activation = layerActivations.GetEnumerator();
            while (layerIndex < layerTypes.Count - 1)
            {
                switch (layerTypes[layerIndex].ToLower()) {
                    case "linear":
                        if (debug) UnityEngine.Debug.Log($"[INFO] [C] ({this.name}) Using SGD on layer {layerIndex} and layer {layerIndex + 1}");
                        OptimizeWeights(ref this, layerIndex, debug, metricsLog);
                        OptimizeBiases(ref this, layerIndex + 1, debug, metricsLog);
                        break;
                    case "head":
                        break;
                }
                // layer.MoveNext(); activation.MoveNext();
                layerIndex++;
            }
        }
    }
}