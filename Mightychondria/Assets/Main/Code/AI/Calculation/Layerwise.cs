using UnityEngine;
using System;
using AI.Controller;
using Unity.Collections;
using System.Linq;
using Unity.Jobs;
using System.Collections.Generic;
using System.Diagnostics;

namespace AI.Calculation
{
    public static partial class Common
    {

        public static int CalcBatchCount(int numDataItems)
        {
            return numDataItems switch {
                < 128 => 1,
                < 1000 => 16,
                < 10000 => 32,
                < 50000 => 64,
                _ => 128
            };
        }

        #region Inference

        public static void CalcLayerPreactivations(ref SubModel model, int layerIndex, bool debug=false, MetricsLog metricsLog = null)
        {
            if (debug) UnityEngine.Debug.Log($"Calculating layer preactivations for layer {layerIndex}. Array sizes: {model.layerSizes[layerIndex]}, {model.layerSizes[layerIndex + 1]}, {model.weightSizes[layerIndex]}, {model.weightStartIndices[layerIndex]}: {model.weightStartIndices[layerIndex]}");
            // List<float> pre = new();
            // if (debug && metricsLog)
            // {
            //     for (int i = 0; i < model.layerSizes[layerIndex + 1]; i++) pre.Add(model.preActivations[model.layerStartIndices[layerIndex + 1] + i]);
            // }

            MatMulVecAddVecJob matMulAddJob = new()
            {
                W = new NativeSlice<float>(model.weights, model.weightStartIndices[layerIndex], model.weightSizes[layerIndex]),
                A = new NativeSlice<float>(model.activations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                B = new NativeSlice<float>(model.biases, model.layerStartIndices[layerIndex + 1], model.layerSizes[layerIndex + 1]),
                AN = new NativeSlice<float>(model.preActivations, model.layerStartIndices[layerIndex + 1], model.layerSizes[layerIndex + 1]),
                colsA = model.layerSizes[layerIndex]
            };

            int numOutputItems = model.layerSizes[layerIndex + 1];
            JobHandle handle = matMulAddJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();
            
            if (debug && metricsLog)
            {
                // MeasureMagnitude("Preactivation", model.layerSizes[layerIndex + 1], model.layerStartIndices[layerIndex + 1], pre, model.preActivations, metricsLog);
            }
        }

        public static void CalcTanhActivations(ref SubModel model, int layerIndex, bool debug=false, MetricsLog metricsLog = null)
        {
            // List<float> pre = new();
            // if (debug && metricsLog)
            // {
            //     for (int i = 0; i < model.layerSizes[layerIndex]; i++) pre.Add(model.activations[model.layerStartIndices[layerIndex] + i]);
            // }
            
            Activation.TanhJob activationJob = new()
            {
                In = new NativeSlice<float>(model.preActivations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                Out = new NativeSlice<float>(model.activations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex])
            };

            int numOutputItems = model.layerSizes[layerIndex];
            JobHandle handle = activationJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();

            if (debug && metricsLog)
            {
                // MeasureMagnitude("TanhActivations", model.layerSizes[layerIndex], model.layerStartIndices[layerIndex], pre, model.activations, metricsLog);
            }
        }

        public static void CalcReLUActivations(ref SubModel model, int layerIndex, bool debug=false, MetricsLog metricsLog = null)
        {
            // List<float> pre = new();
            // if (debug && metricsLog)
            // {
            //     for (int i = 0; i < model.layerSizes[layerIndex]; i++) pre.Add(model.activations[model.layerStartIndices[layerIndex] + i]);
            // }

            Activation.ReLUJob activationJob = new()
            {
                In = new NativeSlice<float>(model.preActivations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                Out = new NativeSlice<float>(model.activations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex])
            };

            int numOutputItems = model.layerSizes[layerIndex];
            JobHandle handle = activationJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();

            if (debug && metricsLog)
            {
                // MeasureMagnitude("ReLU", model.layerSizes[layerIndex], model.layerStartIndices[layerIndex], pre, model.activations, metricsLog);
            }
        }

        public static void CalcLinearActivations(ref SubModel model, int layerIndex, bool debug=false)
        {
            for (int i = 0; i < model.layerSizes[layerIndex]; i++)
            {
                model.activations[model.layerStartIndices[layerIndex] + i] = model.preActivations[model.layerStartIndices[layerIndex] + i];
            }
        }

        public static void CalcSoftmaxHead(ref SubModel model, int layerIndex, float temperature=0.1f)
        {
            if (model.layerSizes[layerIndex - 1] != model.layerSizes[layerIndex]) { UnityEngine.Debug.LogError("[ERROR] Head layer size mismatch"); return; }

            Head.Softmax activationJob = new()
            {
                In = new NativeSlice<float>(model.preActivations, model.layerStartIndices[layerIndex - 1], model.layerSizes[layerIndex - 1]),
                Out = new NativeSlice<float>(model.activations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                temperature = temperature
            };

            JobHandle handle = activationJob.Schedule();
            handle.Complete();
        }

        public static void CalcBernoulliHead(ref SubModel model, int layerIndex)
        {
            if (model.layerSizes[layerIndex] != 1) { UnityEngine.Debug.LogError("[ERROR] Head layer size mismatch"); return; }

            Head.SampleBernoulli activationJob = new()
            {
                probabilities = new NativeSlice<float>(model.preActivations, model.layerStartIndices[layerIndex - 1], model.layerSizes[layerIndex - 1]),
                selectedIndex = new NativeSlice<float>(model.activations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex])
            };

            JobHandle handle = activationJob.Schedule();
            handle.Complete();
        }

        #endregion

        #region Back Propagation

        public static void CalcLossGrads(ref SubModel model, NativeSlice<float> targets)
        {
            switch (model.lossType.ToLower())
            {
                case "mse":
                    CalcMSELoss(ref model, targets);
                    break;
                case "cross entropy":
                    CalcCrossEntropyLoss(ref model, targets);
                    break;
                case "scaled reward":
                    CalcScaledRewardLoss(ref model, targets);
                    break;
                case "given":
                    break;
                default:
                    UnityEngine.Debug.LogError("[ERROR] loss type mismatch.");
                    break;
            }
        }

        public static void CopyLossGrads(ref SubModel model, object lossGrad, bool debug=false)
        {
            if (lossGrad is null) {UnityEngine.Debug.LogWarning("[WARNING] No Loss Gradient Provided."); return;}
            if (lossGrad is float) { float lossGradf = (float)lossGrad; 
            if (debug) UnityEngine.Debug.Log($"Copying loss gradient of type float with value {lossGradf} to model.");
            for (int i = 0; i < model.layerSizes[model.layerSizes.Count() - 1]; i++)
                {
                    model.activationGrads[model.layerStartIndices[model.layerSizes.Count() - 1] + i] = lossGradf;
                }
            }
            else if (lossGrad is List<float>)
            {
                List<float> lossGradList = (List<float>)lossGrad;
                if (lossGradList.Count() != model.layerSizes[model.layerSizes.Count - 1]) {UnityEngine.Debug.LogWarning("[WARNING] Loss Gradient list length mismatch."); return;}
                if (debug) UnityEngine.Debug.Log($"Copying loss gradient of type List<float> with {string.Join(", ", lossGradList)} elements to model.");
                for (int i = 0; i < model.layerSizes[model.layerSizes.Count() - 1]; i++)
                {
                    model.activationGrads[model.layerStartIndices[model.layerSizes.Count() - 1] + i] = lossGradList[i];
                }
            } else {UnityEngine.Debug.LogWarning("[WARNING] Loss Gradient type not supported.");}
        }

        public static void CalcLayerPreActivationGrads(ref SubModel model, int layerIndex, bool debug = false, MetricsLog metricsLog = null)
        {
            switch (model.layerActivations[layerIndex].ToLower())
            {
                case "relu":
                    CalcReLUGrads(ref model, layerIndex, debug, metricsLog);
                    break;
                case "tanh":
                    CalcTanhGrads(ref model, layerIndex, debug, metricsLog);
                    break;
                case "softmax":
                    CalcSoftmaxGrads(ref model, layerIndex);
                    break;
                case "bernoulli":
                    break;
                default:
                    UnityEngine.Debug.LogError("[ERROR] activation type mismatch.");
                    break;
            }
        }

        public static void CalcTanhGrads(ref SubModel model, int layerIndex, bool debug = false, MetricsLog metricsLog = null)
        {
            // List<float> pre = new();
            // if (debug && metricsLog)
            // {
            //     for (int i = 0; i < model.layerSizes[layerIndex]; i++) pre.Add(model.preActivationGrads[model.layerStartIndices[layerIndex] + i]);
            // }

            Gradient.TanhGradJob gradJob = new()
            {
                dActivation = new NativeSlice<float>(model.activationGrads, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                preActivation = new NativeSlice<float>(model.preActivations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                dPreActivation = new NativeSlice<float>(model.preActivationGrads, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex])
            };

            int numOutputItems = model.layerSizes[layerIndex];
            JobHandle handle = gradJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();

            if (debug && metricsLog)
            {
                // MeasureMagnitude("TanhPreActGrads", model.layerSizes[layerIndex], model.layerStartIndices[layerIndex], pre, model.preActivationGrads, metricsLog);
            }
        }

        public static void CalcReLUGrads(ref SubModel model, int layerIndex, bool debug = false, MetricsLog metricsLog = null)
        {
            // List<float> pre = new();
            // if (debug && metricsLog)
            // {
            //     for (int i = 0; i < model.layerSizes[layerIndex]; i++) pre.Add(model.preActivationGrads[model.layerStartIndices[layerIndex] + i]);
            // }

            Gradient.ReLUGradJob gradJob = new()
            {
                dActivation = new NativeSlice<float>(model.activationGrads, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                preActivation = new NativeSlice<float>(model.preActivations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                dPreActivation = new NativeSlice<float>(model.preActivationGrads, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex])
            };

            int numOutputItems = model.layerSizes[layerIndex];
            JobHandle handle = gradJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();

            if (debug && metricsLog)
            {
                // MeasureMagnitude("ReLUPreActGrads", model.layerSizes[layerIndex], model.layerStartIndices[layerIndex], pre, model.preActivationGrads, metricsLog);
            }
        }

        public static void CalcLinearGrads(ref SubModel model, int layerIndex)
        {
            for (int i = 0; i < model.layerSizes[layerIndex]; i++)
            {
                model.preActivationGrads[model.layerStartIndices[layerIndex] + i] = model.activationGrads[model.layerStartIndices[layerIndex] + i];
            }
        }

        public static void CalcSoftmaxGrads(ref SubModel model, int layerIndex)
        {
            Gradient.SoftmaxGradJob gradJob = new()
            {
                dActivation = new NativeSlice<float>(model.activationGrads, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                softmaxActivation = new NativeSlice<float>(model.activations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                dPreActivation = new NativeSlice<float>(model.preActivationGrads, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                length = model.layerSizes[layerIndex]
            };

            int numOutputItems = model.layerSizes[layerIndex];
            JobHandle handle = gradJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();
        }

        public static void CalcLayerActivationGrads(ref SubModel model, int layerIndex, bool debug=false, MetricsLog metricsLog = null)
        {
            // if (debug) {
            //     List<float> weightValues = new();
            //     for (int i = model.weightStartIndices[layerIndex]; i < model.weightStartIndices[layerIndex] + model.weightSizes[layerIndex]; i++)
            //     {
            //         weightValues.Add(model.weights[i]);
            //     }
            //     List<float> preActivationGrads = new();
            //     for (int i = model.layerStartIndices[layerIndex + 1]; i < model.layerStartIndices[layerIndex + 1] + model.layerSizes[layerIndex + 1]; i++)
            //     {
            //         preActivationGrads.Add(model.preActivationGrads[i]);
            //     }
            //     List<float> activationGrads = new();
            //     for (int i = model.layerStartIndices[layerIndex]; i < model.layerStartIndices[layerIndex] + model.layerSizes[layerIndex]; i++)
            //     {
            //         activationGrads.Add(model.activationGrads[i]);
            //     }
            //     UnityEngine.Debug.Log($"[INFO] [A] Calculating layer activation grads for layer {layerIndex}. \nArray sizes: {model.layerSizes[layerIndex]}, {model.layerSizes[layerIndex + 1]}, {model.weightSizes[layerIndex]}, \nWeight Values: {string.Join(", ", weightValues)}, \nPreActivationGrads: {string.Join(", ", preActivationGrads)}, \nActivationGrads: {string.Join(", ", activationGrads)}");
            // }

            // List<float> pre = new();
            // if (debug && metricsLog)
            // {
            //     for (int i = 0; i < model.layerSizes[layerIndex]; i++) pre.Add(model.activationGrads[model.layerStartIndices[layerIndex] + i]);
            // }

            Gradient.LayerActivationGradJob gradJob = new()
            {
                W = new NativeSlice<float>(model.weights, model.weightStartIndices[layerIndex], model.weightSizes[layerIndex]), // NxM
                dNextLayer = new NativeSlice<float>(model.preActivationGrads, model.layerStartIndices[layerIndex + 1], model.layerSizes[layerIndex + 1]), // Nx1
                dPrevLayer = new NativeSlice<float>(model.activationGrads, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]), // Mx1
                rowsW = model.layerSizes[layerIndex + 1], // N
                colsW = model.layerSizes[layerIndex] // M
            };

            int numOutputItems = model.layerSizes[layerIndex];
            JobHandle handle = gradJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();

            if (debug && metricsLog)
            {
                // MeasureMagnitude("Activation Grads", model.layerSizes[layerIndex], model.layerStartIndices[layerIndex], pre, model.activationGrads, metricsLog);
            }
        }

        public static void CalcLayerBiasGrads(ref SubModel model, int layerIndex, bool debug=false, MetricsLog metricsLog = null)
        {
            // List<float> pre = new();
            // if (debug && metricsLog)
            // {
            //     for (int i = 0; i < model.layerSizes[layerIndex]; i++) pre.Add(model.biasGrads[model.layerStartIndices[layerIndex] + i]);
            // }

            Gradient.LayerBiasesGradJob gradJob = new()
            {
                dPreActivations = new NativeSlice<float>(model.preActivationGrads, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]), // Nx1
                dBias = new NativeSlice<float>(model.biasGrads, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex])
            };

            int numOutputItems = model.layerSizes[layerIndex];
            JobHandle handle = gradJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();

            if (debug && metricsLog)
            {
                // MeasureMagnitude("Bias Grads", model.layerSizes[layerIndex], model.layerStartIndices[layerIndex], pre, model.biasGrads, metricsLog);
            }
        }

        public static void CalcAddLayerBiasGrads(ref SubModel model, int layerIndex, int minibatchSize = 1, bool debug=false, MetricsLog metricsLog = null)
        {
            // List<float> pre = new();
            // if (debug && metricsLog)
            // {
            //     for (int i = 0; i < model.layerSizes[layerIndex]; i++) pre.Add(model.biasGrads[model.layerStartIndices[layerIndex] + i]);
            // }

            Gradient.LayerAddBiasesGradJob gradJob = new()
            {
                dPreActivations = new NativeSlice<float>(model.preActivationGrads, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]), // Nx1
                dBias = new NativeSlice<float>(model.biasGrads, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                minibatchSize = minibatchSize
            };

            int numOutputItems = model.layerSizes[layerIndex];
            JobHandle handle = gradJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();

            if (debug && metricsLog)
            {
                // MeasureMagnitude("Bias Grads", model.layerSizes[layerIndex], model.layerStartIndices[layerIndex], pre, model.biasGrads, metricsLog);
            }
        }

        public static void CalcLayerWeightGrads(ref SubModel model, int layerIndex, bool debug=false, MetricsLog metricsLog = null)
        {
            // List<float> pre = new();
            // if (debug && metricsLog)
            // {
            //     for (int i = 0; i < model.weightSizes[layerIndex]; i++) pre.Add(model.weightGrads[model.weightStartIndices[layerIndex] + i]);
            // }

            Gradient.LayerWeightsGradJob gradJob = new()
            {
                dNextPreActivations = new NativeSlice<float>(model.preActivationGrads, model.layerStartIndices[layerIndex + 1], model.layerSizes[layerIndex + 1]),
                prevActivationsT = new NativeSlice<float>(model.activations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                dWeights = new NativeSlice<float>(model.weightGrads, model.weightStartIndices[layerIndex], model.weightSizes[layerIndex]), 
                colsW = model.layerSizes[layerIndex]
            };

            int numOutputItems = model.weightSizes[layerIndex];
            JobHandle handle = gradJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();

            if (debug && metricsLog)
            {
                // MeasureMagnitude("Weight Grads", model.weightSizes[layerIndex], model.weightStartIndices[layerIndex], pre, model.weightGrads, metricsLog);
            }

            // List<float> weightValues = new();
            // for (int i = model.weightStartIndices[layerIndex]; i < model.weightStartIndices[layerIndex] + model.weightSizes[layerIndex]; i++)
            // {
            //     weightValues.Add(model.weights[i]);
            // }
            // List<float> preActivationGrads = new();
            // for (int i = model.layerStartIndices[layerIndex + 1]; i < model.layerStartIndices[layerIndex + 1] + model.layerSizes[layerIndex + 1]; i++)
            // {
            //     preActivationGrads.Add(model.preActivationGrads[i]);
            // }
            // List<float> activationGrads = new();
            // for (int i = model.layerStartIndices[layerIndex]; i < model.layerStartIndices[layerIndex] + model.layerSizes[layerIndex]; i++)
            // {
            //     activationGrads.Add(model.activationGrads[i]);
            // }
            // UnityEngine.Debug.Log($"[INFO] [B] Calculating layer weight grads for layer {layerIndex}. \nArray sizes: {model.layerSizes[layerIndex]}, {model.layerSizes[layerIndex + 1]}, {model.weightSizes[layerIndex]}, \nWeight Values: {string.Join(", ", weightValues)}, \nPreActivationGrads: {string.Join(", ", preActivationGrads)}, \nActivationGrads: {string.Join(", ", activationGrads)}");
        }

        public static void CalcAddLayerWeightGrads(ref SubModel model, int layerIndex, int minibatchSize = 1, bool debug=false, MetricsLog metricsLog = null)
        {
            // List<float> pre = new();
            // if (debug && metricsLog)
            // {
            //     for (int i = 0; i < model.weightSizes[layerIndex]; i++) pre.Add(model.weightGrads[model.weightStartIndices[layerIndex] + i]);
            // }

            Gradient.LayerAddWeightsGradJob gradJob = new()
            {
                dNextPreActivations = new NativeSlice<float>(model.preActivationGrads, model.layerStartIndices[layerIndex + 1], model.layerSizes[layerIndex + 1]),
                prevActivationsT = new NativeSlice<float>(model.activations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                dWeights = new NativeSlice<float>(model.weightGrads, model.weightStartIndices[layerIndex], model.weightSizes[layerIndex]), 
                colsW = model.layerSizes[layerIndex],
                minibatchSize = minibatchSize
            };

            int numOutputItems = model.weightSizes[layerIndex];
            JobHandle handle = gradJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();

            if (debug && metricsLog)
            {
                // MeasureMagnitude("Weight Grads", model.weightSizes[layerIndex], model.weightStartIndices[layerIndex], pre, model.weightGrads, metricsLog);
            }
        }

        public static void CalcMSELoss(ref SubModel model, NativeSlice<float> targets)
        {
            int lastIndex = (model.layerActivations[^1].ToLower().Equals("bernoulli")) ? 2 : 1; // TODO: make more generic?
            Gradient.MSEGradJob lossJob = new()
            {
                estimates = model.Output(lastIndex),
                targets = targets,
                gradients = new NativeSlice<float>(model.activationGrads, model.layerStartIndices[^lastIndex], model.layerSizes[^lastIndex]),
                length = targets.Length
            };

            int numOutputItems = model.layerSizes[^lastIndex];
            JobHandle handle = lossJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();
        }

        public static void CalcCrossEntropyLoss(ref SubModel model, NativeSlice<float> targets)
        {
            int lastIndex = (model.layerActivations[^1].ToLower().Equals("bernoulli")) ? 2 : 1; // TODO: make more generic?
            Gradient.CrossEntropyGradJob lossJob = new()
            {
                softmaxOut = model.Output(lastIndex),
                targets = targets,
                gradients = new NativeSlice<float>(model.activationGrads, model.layerStartIndices[^lastIndex], model.layerSizes[^lastIndex])
            };

            int numOutputItems = model.layerSizes[^lastIndex];
            JobHandle handle = lossJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();
        }

        public static void CalcScaledRewardLoss(ref SubModel model, NativeSlice<float> reward)
        {
            int lastIndex = (model.layerActivations[^1].ToLower().Equals("bernoulli")) ? 2 : 1; // TODO: make more generic?
            Gradient.ScaledoutputGradJob lossJob = new()
            {
                scalarReward = reward,
                estimates = model.Output(lastIndex),
                gradients = new NativeSlice<float>(model.activationGrads, model.layerStartIndices[^lastIndex], model.layerSizes[^lastIndex])
            };

            int numOutputItems = model.layerSizes[^lastIndex];
            JobHandle handle = lossJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();
        }

        #endregion

        #region Optimization

        public static void SGDBiasUpdate(ref SubModel model, int layerIndex, bool debug=false, MetricsLog metricsLog = null)
        {
            if (debug) UnityEngine.Debug.Log($"SGD bias update of model type {model.name} for layer {layerIndex} started.");
            if (model.optimizerArgs.lambda == 0 && debug) {UnityEngine.Debug.LogWarning("[WARNING] Missing gradmax argument for SGD update. Disabling clamping.");}

            // List<float> pre = new();
            // if (debug && metricsLog)
            // {
            //     for (int i = 0; i < model.layerSizes[layerIndex]; i++) pre.Add(model.biases[model.layerStartIndices[layerIndex] + i]);
            // }

            Optimizers.SGDUpdateJob updateJob = new()
            {
                param = new NativeSlice<float>(model.biases, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                grads = new NativeSlice<float>(model.biasGrads, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                lr = model.learningRate,
                gradmax = model.optimizerArgs.lambda
            };

            int numOutputItems = model.layerSizes[layerIndex];
            JobHandle handle = updateJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();

            if (debug && metricsLog)
            {
                // MeasureMagnitude("SGD Bias Update", model.layerSizes[layerIndex], model.layerStartIndices[layerIndex], pre, model.biases, metricsLog);
            }
        }

        public static void SGDWeightsUpdate(ref SubModel model, int layerIndex, bool debug=false, MetricsLog metricsLog = null)
        {
            if (debug) UnityEngine.Debug.Log($"[INFO] [C] ({model.name}) SGD weights update for layer {layerIndex} started. \nWeight start & size: {model.weightStartIndices[layerIndex]}, {model.weightSizes[layerIndex]}, \nBias start & size: {model.layerStartIndices[layerIndex]}, {model.layerSizes[layerIndex]}");
            if (model.optimizerArgs.lambda == 0) {UnityEngine.Debug.LogWarning("[WARNING] Missing gradmax argument for SGD update. Disabling clamping.");}

            // List<float> pre = new();
            // if (debug && metricsLog)
            // {
            //     for (int i = 0; i < model.layerSizes[layerIndex]; i++) pre.Add(model.biases[model.layerStartIndices[layerIndex] + i]);
            // }

            Optimizers.SGDUpdateJob updateJob = new()
            {
                param = new NativeSlice<float>(model.weights, model.weightStartIndices[layerIndex], model.weightSizes[layerIndex]),
                grads = new NativeSlice<float>(model.weightGrads, model.weightStartIndices[layerIndex], model.weightSizes[layerIndex]),
                lr = model.learningRate,
                gradmax = model.optimizerArgs.lambda
            };

            int numOutputItems = model.weightSizes[layerIndex];
            JobHandle handle = updateJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();

            if (debug && metricsLog)
            {
                // MeasureMagnitude("SGD Weight Update", model.weightSizes[layerIndex], model.weightStartIndices[layerIndex], pre, model.weights, metricsLog);
            }
        }

        public static void AdamBiasUpdate(ref SubModel model, int layerIndex, bool debug=false, MetricsLog metricsLog = null)
        {
            if (debug) UnityEngine.Debug.Log($"[INFO] Adam bias update of model type {model.name} for layer {layerIndex} started (step {model.adamStep}).");

            float AdamBeta1 = 0.9f, AdamBeta2 = 0.999f, AdamEps = 1e-8f; // TODO: make this dynamic

            int start = model.layerStartIndices[layerIndex];
            int size = model.layerSizes[layerIndex];

            Optimizers.AdamUpdateJob updateJob = new()
            {
                param = new NativeSlice<float>(model.biases, start, size),
                grads = new NativeSlice<float>(model.biasGrads, start, size),
                m = new NativeSlice<float>(model.mBiases, start, size),
                v = new NativeSlice<float>(model.vBiases, start, size),
                lr = model.learningRate,
                beta1 = AdamBeta1,
                beta2 = AdamBeta2,
                eps = AdamEps,
                bc1 = 1f - Mathf.Pow(AdamBeta1, model.adamStep),
                bc2 = 1f - Mathf.Pow(AdamBeta2, model.adamStep)
            };

            JobHandle handle = updateJob.Schedule(size, CalcBatchCount(size));
            handle.Complete();
        }

        public static void AdamWeightsUpdate(ref SubModel model, int layerIndex, bool debug=false, MetricsLog metricsLog = null)
        {
            if (debug) UnityEngine.Debug.Log($"[INFO] [C] ({model.name}) Adam weights update for layer {layerIndex} started (step {model.adamStep}).");

            float AdamBeta1 = 0.9f, AdamBeta2 = 0.999f, AdamEps = 1e-8f; // TODO: make this dynamic

            int start = model.weightStartIndices[layerIndex];
            int size = model.weightSizes[layerIndex];

            Optimizers.AdamUpdateJob updateJob = new()
            {
                param = new NativeSlice<float>(model.weights, start, size),
                grads = new NativeSlice<float>(model.weightGrads, start, size),
                m = new NativeSlice<float>(model.mWeights, start, size),
                v = new NativeSlice<float>(model.vWeights, start, size),
                lr = model.learningRate,
                beta1 = AdamBeta1,
                beta2 = AdamBeta2,
                eps = AdamEps,
                bc1 = 1f - Mathf.Pow(AdamBeta1, model.adamStep),
                bc2 = 1f - Mathf.Pow(AdamBeta2, model.adamStep)
            };

            JobHandle handle = updateJob.Schedule(size, CalcBatchCount(size));
            handle.Complete();
        }

        #endregion

        // public static float[] Snapshot(NativeArray<float> src, int )
        // public static void // MeasureMagnitude(string calculation, int size, int start, List<float> preValues, NativeSlice<float> postValues, MetricsLog metricsLog) // TODO: remove index
        // {
        //     List<float> pre = new();
        //     for (int i = 0; i < size; i++) pre.Add(preValues[i]); // TODO: Consider removing this redundancy

        //     List<float> post = new();
        //     for (int i = 0; i < size; i++) post.Add(postValues[start + i]);

        //     float change_magnitude = 0f;
        //     for (int i = 0; i < size; i++) change_magnitude += pre[i] - post[i];

        //     metricsLog.Add($"{calculation} Magnitude", change_magnitude);     
        // }
    }
}
