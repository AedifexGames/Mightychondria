using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using UnityEngine;

namespace AI.Calculation
{
    public static class Gradient
    {
        /// <summary>
        /// Propagate gradient to previous layer
        /// dPrevLayer = W^T * dNextLayer
        /// W is NxM, dNextLayer is Nx1, so W^T is MxN and dPrevLayer is Mx1
        /// Schedule(M, 4) one element of dPrevLayer per index, with batch size of 4
        /// </summary>

        // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
        // FloatPrecision.Low uses lower precision where possible with faster math
        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
        public struct LayerActivationGradJob : IJobParallelFor
        {
            [ReadOnly] public NativeSlice<float> W; // NxM
            [ReadOnly] public NativeSlice<float> dNextLayer; // Nx1
            [NativeDisableContainerSafetyRestriction]
            [WriteOnly] public NativeSlice<float> dPrevLayer; // Mx1
            public int rowsW, colsW; // N and M
            public void Execute(int j) // j = index in dPrevLayer (0 to M-1) (column of W)
            {
                float sum = 0f;
                for (int i = 0; i < rowsW; i++) // Iterate over rows of W
                {
                    sum += W[i * colsW + j] * dNextLayer[i]; // W^T[j,i] = W[i,j]
                }
                dPrevLayer[j] = sum;
            }
        }


        /// <summary>
        /// Weight gradient for 1 layer
        /// dW = dNextLayer * previousActivations^T
        /// dNextLayer has length N, previousActivations has length M, so dW is NxM (reshaped from length N*M)
        /// Schedule(N, 1)
        /// </summary>

        // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
        // FloatPrecision.Low uses lower precision where possible with faster math
        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
        public struct LayerWeightsGradJob : IJobParallelFor
        {
            [ReadOnly] public NativeSlice<float> dNextPreActivations; // derivative of the next layer
            [ReadOnly] public NativeSlice<float> prevActivationsT; // activations from the previous layer
            [WriteOnly] public NativeSlice<float> dWeights; // output array for weight gradients
            public int colsW;
            public void Execute(int i)
            {
                // index = row * colsW + col
                int row = i / colsW;
                int col = i % colsW;
                dWeights[i] = dNextPreActivations[row] * prevActivationsT[col];
            }
        }

        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
        public struct LayerAddWeightsGradJob : IJobParallelFor
        {
            [ReadOnly] public NativeSlice<float> dNextPreActivations; // derivative of the next layer
            [ReadOnly] public NativeSlice<float> prevActivationsT; // activations from the previous layer
            [WriteOnly] public NativeSlice<float> dWeights; // output array for weight gradients
            public int colsW;
            public int minibatchSize;
            public void Execute(int i)
            {
                // index = row * colsW + col
                int row = i / colsW;
                int col = i % colsW;
                dWeights[i] += (dNextPreActivations[row] * prevActivationsT[col]) / minibatchSize;
            }
        }


        /// <summary>
        /// Bias gradient
        /// dBias[i] = dNextLayer[i] (sum for batches)
        /// </summary>

        // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
        // FloatPrecision.Low uses lower precision where possible with faster math
        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
        public struct LayerBiasesGradJob : IJobParallelFor
        {
            [ReadOnly] public NativeSlice<float> dPreActivations; // derivative of the layer pre-activations
            [WriteOnly] public NativeSlice<float> dBias; // output array for bias gradients
            public void Execute(int i)
            {
                dBias[i] = dPreActivations[i];
            }
        }

        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
        public struct LayerAddBiasesGradJob : IJobParallelFor
        {
            [ReadOnly] public NativeSlice<float> dPreActivations; // derivative of the layer pre-activations
            [WriteOnly] public NativeSlice<float> dBias; // output array for bias gradients
            public int minibatchSize;
            public void Execute(int i)
            {
                dBias[i] += dPreActivations[i] / minibatchSize;
            }
        }

        #region Activation Function Gradients

        /// <summary>
        /// ReLU derivative (element-wise)
        /// dOut[i] = In[i] * (preActivation[i] > 0) ? 1 : 0
        /// preActivation being the input to the ReLU function
        /// Schedule(length, 64)
        /// </summary>

        // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
        // FloatPrecision.Low uses lower precision where possible with faster math
        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
        public struct ReLUGradJob : IJobParallelFor
        {
            [ReadOnly] public NativeSlice<float> dActivation; // MxK
            [ReadOnly] public NativeSlice<float> preActivation; // MxK
            [NativeDisableContainerSafetyRestriction]
            [WriteOnly] public NativeSlice<float> dPreActivation;
            public void Execute(int i)
            {
                dPreActivation[i] = (preActivation[i] > 0f) ? dActivation[i] : 0f; // Derivative is 1 for positive inputs, 0 for negative inputs
            }
        }


        // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
        // FloatPrecision.Low uses lower precision where possible with faster math
        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
        public struct TanhGradJob : IJobParallelFor
        {
            [ReadOnly] public NativeSlice<float> dActivation; // MxK
            [ReadOnly] public NativeSlice<float> preActivation; // MxK
            [NativeDisableContainerSafetyRestriction]
            [WriteOnly] public NativeSlice<float> dPreActivation;
            public void Execute(int i)
            {
                float t = (float)Math.Tanh(preActivation[i]); // Compute tanh of pre-activation
                dPreActivation[i] = dActivation[i] * (1f - t * t); // d/dx[tanh(x)] = 1 - tanh(x)^2
            }
        }


        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
        public struct SoftmaxGradJob : IJobParallelFor
        {
            [ReadOnly] public NativeSlice<float> dActivation; // MxK
            [ReadOnly] public NativeSlice<float> softmaxActivation; // MxK
            [NativeDisableContainerSafetyRestriction]
            [WriteOnly] public NativeSlice<float> dPreActivation;
            public int length;
            public void Execute(int j)
            {
                float sum = 0f;
                for (int i = 0; i < length; i++)
                {
                    sum += dActivation[i] * softmaxActivation[i];
                }
                dPreActivation[j] = softmaxActivation[j] * (dActivation[j] - sum);
            }
        }

        #endregion

        #region Loss Functions

        /// <summary>
        /// Mean Squared Error (MSE) gradient
        /// dL/dO[i] = (2/N) * (predicted[i] - actual[i])
        /// Schedule(length, 64)
        /// </summary>
        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]

        public struct MSEGradJob : IJobParallelFor
        {
            // These can be changed to arrays in order to implement batching
            [ReadOnly] public NativeSlice<float> estimates; // Mx1
            [ReadOnly] public NativeSlice<float> targets; // Mx1
            [WriteOnly] public NativeSlice<float> gradients; // Mx1
            public int length;
            public void Execute(int i)
            {
                float invN = 1f / length; 
                gradients[i] = 2f * invN * (estimates[i] - targets[i]); // Compute gradient for each output
            }
        }

        public static float CalcMSEGrad(float estimate, float target)
        {
            return 2f * (estimate - target);
        }

        /// <summary>
        /// Cross-entropy gradient with softmax
        /// dL/dO[i] = softmaxOut[i] - oneHotTarget[i].
        /// Schedule(length, 64)
        /// </summary>
        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]

        public struct CrossEntropyGradJob : IJobParallelFor
        {
            [ReadOnly] public NativeSlice<float> softmaxOut; // Mx1
            [ReadOnly] public NativeSlice<float> targets; // Mx1
            [WriteOnly] public NativeSlice<float> gradients; // Mx1
            public void Execute(int i)
            {
                gradients[i] = softmaxOut[i] - targets[i]; // Compute gradient for each output
            }
        }

        /// <summary>
        /// Policy-gradient-style scaled output gradient
        /// dL/dOutput[i] = reward * predicted[i]
        /// Scales the network's action by a reward/loss magnitude
        /// Instead ofo comparing against per-output targets
        /// Schedule(numoutputs, 64)
        /// </summary>
        [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
        public struct ScaledoutputGradJob : IJobParallelFor
        {
            [ReadOnly] public NativeSlice<float> scalarReward; // 1x1
            [ReadOnly] public NativeSlice<float> estimates; // Mx1
            [WriteOnly] public NativeSlice<float> gradients; // Mx1
            public void Execute(int i)
            {
                gradients[i] = -scalarReward[0] * estimates[i];
            }
        }

        #endregion
    }
}