using UnityEngine;
using System;
using Assets.Main.Code.AI.Controller;
using Unity.Collections;
using System.Linq;
using Unity.Jobs;

namespace Assets.Main.Code.AI.Calculation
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

        public static void CalcLayerPreactivations(ref SubModel model, int layerIndex)
        {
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
        }

        public static void CalcTanhActivations(ref SubModel model, int layerIndex)
        {
            Activation.TanhJob activationJob = new()
            {
                In = new NativeSlice<float>(model.preActivations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                Out = new NativeSlice<float>(model.activations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex])
            };

            int numOutputItems = model.layerSizes[layerIndex];
            JobHandle handle = activationJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();
        }

        public static void CalcReLUActivations(ref SubModel model, int layerIndex)
        {
            Activation.ReLUJob activationJob = new()
            {
                In = new NativeSlice<float>(model.preActivations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                Out = new NativeSlice<float>(model.activations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex])
            };

            int numOutputItems = model.layerSizes[layerIndex];
            JobHandle handle = activationJob.Schedule(numOutputItems, CalcBatchCount(numOutputItems));
            handle.Complete();
        }

        public static void CalcSoftmaxHead(ref SubModel model, int layerIndex, float temperature=0.1f)
        {
            if (model.layerSizes[layerIndex - 1] != model.layerSizes[layerIndex]) { Debug.LogError("[ERROR] Head layer size mismatch"); return; }

            Head.Softmax activationJob = new()
            {
                In = new NativeSlice<float>(model.preActivations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex - 1]),
                Out = new NativeSlice<float>(model.activations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex]),
                temperature = temperature
            };

            JobHandle handle = activationJob.Schedule();
            handle.Complete();
        }

        public static void CalcBernoulliHead(ref SubModel model, int layerIndex)
        {
            if (model.layerSizes[layerIndex] != 1) { Debug.LogError("[ERROR] Head layer size mismatch"); return; }

            Head.SampleBernoulli activationJob = new()
            {
                probabilities = new NativeSlice<float>(model.preActivations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex - 1]),
                selectedIndex = new NativeSlice<float>(model.activations, model.layerStartIndices[layerIndex], model.layerSizes[layerIndex])
            };

            JobHandle handle = activationJob.Schedule();
            handle.Complete();
        }
    }
}
