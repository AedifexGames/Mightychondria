using System;
using System.ComponentModel;
using System.Data.Common;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine;
using static UnityEditor.Rendering.CameraUI;
using static UnityEngine.Rendering.VirtualTexturing.Debugging;
using ReadOnlyAttribute = Unity.Collections.ReadOnlyAttribute;
using Unity.Collections.LowLevel.Unsafe;
using System.Collections.Generic;
using NUnit.Framework.Constraints;

public static class mlpOps
{

    #region Additions
    /// <summary>
    /// Job struct for matrix addition
    /// </summary>
    /// <instruction>
    /// var job = new MatAddJob { A = A, B = B, C = C }
    /// JobHandle handle = job.Schedule(iterationCount, batchSize);
    /// handle.Complete();
    /// Where iterationCount = # of elements in A & batchSize = # of i's per worker chunk
    /// </instruction>
    // Allow reordering of operations and flexible float precision
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    public struct MatAddJob : IJobParallelFor // Unity's Job System interface for runnning a loop in parallel across multiple worker threads
    {
        // Temp arrays
        [ReadOnly] public NativeArray<float> A;
        [ReadOnly] public NativeArray<float> B;
        [WriteOnly] public NativeArray<float> C;

        public void Execute(int i)
        {
            C[i] = A[i] + B[i];
        }
    }

    /// <summary>
    /// Job struct for adding a vector to a matrix
    /// </summary>
    /// <instruction>
    /// var job = new MatVecAddJob { A = A, B = B, C = C }
    /// JobHandle handle = job.Schedule(iterationCount, batchSize);
    /// handle.Complete();
    /// Where iterationCount = batch * vecSize & batchSize = # of i's per worker chunk
    /// </instruction>
    // Allow reordering of operations and flexible float precision
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    public struct MatVecAddJob : IJobParallelFor
    {
        // Temp arrays
        [ReadOnly] public NativeArray<float> A; // Matrix
        [ReadOnly] public NativeArray<float> B; // Vector
        [WriteOnly] public NativeArray<float> C; // Final Matrix

        public int vecSize;
        public void Execute(int i)
        // i = index in X & Y
        {
            int j = i % vecSize; // Moving down column (j) [repeating] while moving across matrix rows [continuous]
            C[i] = A[i] + B[j];
        }
    }
    #endregion

    #region Multiplication
    /// <summary>
    /// Job struct for matrix multiplication
    /// </summary>
    /// <instruction>
    /// var job = new MatMulJob { A = A, B = B, C = C }
    /// JobHandle handle = job.Schedule(iterationCount, batchSize);
    /// handle.Complete();
    /// Where iterationCount = rowsA (times executes/index) & batchSize = # of i's per worker chunk
    /// </instruction>
    // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
    // FloatPrecision.Low uses lower precision where possible with faster math
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    public struct MatMulJob : IJobParallelFor
    // Runs the job in parallel
    {
        // Temp arrays
        [ReadOnly] public NativeArray<float> A; // MxK
        [ReadOnly] public NativeArray<float> BT; // KxN Transpose = NxK
        [WriteOnly] public NativeArray<float> C; // MxN
        public int colsA, colsC; // K (shared inner dimension) and N (columns of output)

        public void Execute(int i)
        // Called once per index. Different i (row in C) across threads.
        // i = row index in C & A
        {
            // Move i rows down
            int Arow = i * colsA;
            int Crow = i * colsC;

            // Iterate columns
            for (int j = 0; j < colsC; j++)
            {
                int BTrow = j * colsA; // (colsA is rows for transpose)
                float sum = 0f;

                // Burst auto-vectorizes:
                for (int k = 0; k < colsA; k++)
                {
                    // Move along rows of A while moving down columns of B, taking their product & adding for each row-column pair
                    sum += A[Arow + k] * BT[BTrow + k]; // Dot product
                }

                C[Crow + j] = sum; // Fill product matrix
            }
        }
    }
    #endregion

    #region AddMulCombos
    // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
    // FloatPrecision.Low uses lower precision where possible with faster math
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    public struct MatMulAddVecJob : IJobParallelFor
    {
        // Temp arrays
        [ReadOnly] public NativeArray<float> A; // NxM
        [ReadOnly] public NativeArray<float> BT; // MxK Transpose = KxM [MAY NEED TO REMOVE TRANSPOSE]
        [ReadOnly] public NativeArray<float> Vec; // M Vector
        [WriteOnly] public NativeArray<float> C; // NxK
        public int colsA, colsC;
        public void Execute(int i)
        {
            // Move i rows down
            int Arow = i * colsA;
            int Crow = i * colsC;

            // Iterate columns
            for (int j = 0; j < colsC; j++)
            {
                int BTrow = j * colsA; // (colsA is rows for transpose)
                float sum = 0f;

                // Burst auto-vectorizes:
                for (int k = 0; k < colsA; k++)
                {
                    // Move along rows of A while moving down columns of B, taking their product & adding for each row-column pair
                    sum += A[Arow + k] * BT[BTrow + k]; // Dot product
                }

                C[Crow + j] = sum + Vec[j]; // Fill product matrix (with bias)
            }
        }
    }


    // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
    // FloatPrecision.Low uses lower precision where possible with faster math
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    public struct MatMulVecAddVecJob : IJobParallelFor
    {
        // Temp arrays
        [ReadOnly] public NativeSlice<float> W; // NxM
        [ReadOnly] public NativeSlice<float> A; // Mx1
        [ReadOnly] public NativeSlice<float> B; // Nx1 
        [WriteOnly] public NativeSlice<float> AN; // Nx1
        public int rowsA, colsA;
        public void Execute(int i)
        {
            // rowsA = N, colsA = M
            // Move i rows down
            int Arow = i * colsA;

            // Iterate columns
            float sum = 0f;
            for (int j = 0; j < colsA; j++) { sum += W[Arow + j] * A[j]; } // Dot product
            AN[i] = sum + B[i]; // add bias after multiplication
        }
    }
    #endregion

    #region Activations

    // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
    // FloatPrecision.Low uses lower precision where possible with faster math
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    public struct ReLUJob : IJobParallelFor
    {
        // Temp arrays
        [ReadOnly] public NativeSlice<float> In; // MxK
        [WriteOnly] public NativeSlice<float> Out;
        public void Execute(int i)
        {
            // Clip negatives at every index
            Out[i] = (In[i] < 0f) ? 0f : In[i];
        }
    }

    // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
    // FloatPrecision.Low uses lower precision where possible with faster math
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    public struct tanhJob : IJobParallelFor
    {
        // Temp arrays
        [ReadOnly] public NativeSlice<float> In; // MxK
        [WriteOnly] public NativeSlice<float> Out;
        public void Execute(int i)
        {
            // Clip negatives at every index
            Out[i] = (float)Math.Tanh(In[i]);
        }
    }


    /// <summary>
    ///  Softmax activation function.
    ///  Exponentiates each value, then divides by the sum of exponentiated values to get a probability distribution across the output layer.
    ///  
    /// </summary>

    // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
    // FloatPrecision.Low uses lower precision where possible with faster math
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    public struct Softmax : IJob
    {
        // Temp arrays
        [ReadOnly] public NativeSlice<float> In; // MxK
        [WriteOnly] public NativeSlice<float> Out;
        public float temperature;
        public void Execute()
        {
            int n = In.Length;
            if (temperature < 0f || temperature > 1f) { UnityEngine.Debug.LogError("[ERROR] Temperature in Softmax must be in range [0,1]"); }

            if (temperature > 0f)
            {
                // Subtract max for numerical stability
                float max = In[0];
                for (int i = 1; i < n; i++) { if (In[i] / temperature > max) { max = In[i] / temperature; } }

                // Exponentiate and sum
                float sum = 0f;
                NativeArray<float> expValues = new NativeArray<float>(n, Allocator.Temp);
                for (int i = 0; i < n; i++)
                {
                    expValues[i] = Mathf.Exp((In[i] / temperature) - max);
                    sum += expValues[i];
                }

                float invSum = 1f / sum; // Invert sum for multiplication
                                         // Normalize to get probabilities
                for (int i = 0; i < n; i++)
                {
                    Out[i] = expValues[i] * invSum; // Multiply by inverted sum instead of dividing for better performance
                }
                expValues.Dispose(); // Free temporary array
            }
            else
            {
                float max = In[0];
                for (int i = 1; i < n; i++) { if (In[i] > max) { max = In[i]; } } // Find max
                for (int i = 0; i < n; i++) { Out[i] = (In[i] == max) ? 1 : 0; } // Set max to 100% probable
            }
        }
    }

    #endregion

    #region Output Manipulation

    /// <summary>
    /// Samples an index from a list of probabilities which add to 1
    /// </summary>
    /// <param name="probabilities"></param>
    /// <param name="numValues"></param>
    /// <returns></returns>
    /// 
    // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
    // FloatPrecision.Low uses lower precision where possible with faster math
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]

    public struct SampleBernoulli : IJob
    {

        [ReadOnly] public NativeSlice<float> probabilities;
        [WriteOnly] public NativeReference<int> selectedIndex;
        public int numValues;
        public void Execute()
        {
            selectedIndex.Value = 0;
            float r = UnityEngine.Random.Range(0f, 1f);
            float rollingSum = 0f;
            for (int i = 0; i < numValues; i++)
            {
                rollingSum += probabilities[i];
                if (r <= rollingSum) { selectedIndex.Value = i; break; }
            }
        }
    }

    #endregion

    #region Derivatives

    /// <summary>
    /// Propagate gradient to previous layer
    /// dPrevLayer = W^T * dNextLayer
    /// W is NxM, dNextLayer is Nx1, so W^T is MxN and dPrevLayer is Mx1
    /// Schedule(M, 4) one element of dPrevLayer per index, with batch size of 4
    /// </summary>

    // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
    // FloatPrecision.Low uses lower precision where possible with faster math
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    public struct LayerGradJob : IJobParallelFor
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
    public struct WeightGradJob : IJobParallelFor
    {
        [ReadOnly] public NativeSlice<float> dNextLayer; // derivative of the next layer
        [ReadOnly] public NativeSlice<float> preActivationsT; // activations from the previous layer
        [WriteOnly] public NativeSlice<float> dWeights; // output array for weight gradients
        public int colsW;
        public void Execute(int i)
        {
            // index = row * colsW + col
            int row = i / colsW;
            int col = i % colsW;
            dWeights[i] = dNextLayer[row] * preActivationsT[col];
        }
    }


    /// <summary>
    /// Bias gradient
    /// dBias[i] = dNextLayer[i] (sum for batches)
    /// </summary>

    // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
    // FloatPrecision.Low uses lower precision where possible with faster math
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    public struct BiasGradJob : IJobParallelFor
    {
        [ReadOnly] public NativeSlice<float> dNextLayer; // derivative of the next layer
        [WriteOnly] public NativeSlice<float> dBias; // output array for bias gradients
        public void Execute(int i)
        {
            dBias[i] = dNextLayer[i];
        }
    }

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
        [ReadOnly] public NativeSlice<float> dIn; // MxK
        [ReadOnly] public NativeSlice<float> preActivation; // MxK
        [NativeDisableContainerSafetyRestriction]
        [WriteOnly] public NativeSlice<float> dOut;
        public void Execute(int i)
        {
            dOut[i] = (preActivation[i] > 0f) ? dIn[i] : 0f; // Derivative is 1 for positive inputs, 0 for negative inputs
        }
    }


    // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
    // FloatPrecision.Low uses lower precision where possible with faster math
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    public struct tanhGradJob : IJobParallelFor
    {
        [ReadOnly] public NativeSlice<float> dIn; // MxK
        [ReadOnly] public NativeSlice<float> preActivation; // MxK
        [NativeDisableContainerSafetyRestriction]
        [WriteOnly] public NativeSlice<float> dOut;
        public void Execute(int i)
        {
            float t = (float)Math.Tanh(preActivation[i]); // Compute tanh of pre-activation
            dOut[i] = dIn[i] * (1f - t * t); // d/dx[tanh(x)] = 1 - tanh(x)^2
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
        [ReadOnly] public NativeSlice<float> predicted; // Mx1
        [ReadOnly] public NativeArray<float> actual; // Mx1
        [WriteOnly] public NativeSlice<float> gradients; // Mx1
        public int length;
        public void Execute(int i)
        {
            float invN = 1f / length; // Precompute 1/N for efficiency
            gradients[i] = 2f * invN * (predicted[i] - actual[i]); // Compute gradient for each output
        }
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
        [ReadOnly] public NativeSlice<float> actual; // Mx1
        [WriteOnly] public NativeSlice<float> gradients; // Mx1
        public void Execute(int i)
        {
            gradients[i] = softmaxOut[i] - actual[i]; // Compute gradient for each output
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
        [ReadOnly] public NativeSlice<float> predicted; // Mx1
        [WriteOnly] public NativeSlice<float> gradients; // Mx1
        public void Execute(int i)
        {
            float t = predicted[i];
            gradients[i] = -scalarReward[0] * t * (1f - t * t); // include d(tanh)/dx
            // gradients[i] = -scalarReward[0] * predicted[i]
        }
    }

    #endregion

    #region Weight Updates

    /// <summary>
    /// SGD gradient update
    /// param[i] -= lr * grad[i]
    /// Schedule(param.Length, 64)
    /// </summary>

    // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
    // FloatPrecision.Low uses lower precision where possible with faster math
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    public struct SGDUpdateJob : IJobParallelFor
    {
        public NativeSlice<float> param;
        [ReadOnly] public NativeSlice<float> grads; // MxK
        public float lr;
        public float gradmax;
        public int l;
        public void Execute(int i)
        {
            float g = grads[i];
            if (gradmax != 0f) { g = Mathf.Clamp(g, -gradmax, gradmax); } // Clip gradients to prevent exploding gradient
            UnityEngine.Debug.Log("[INFO] SGDUpdateJob {"+l+": "+i+"} grads: " + g);
            // Remark: Stochasticity is added via calculation of gradients
            param[i] = param[i] - lr * g;
        }
    }

    #endregion

    #region Passes

    /// <summary>
    /// Forward pass
    /// Runs a full forward pass through MLP, returning all intermediate values needed for backprop
    /// 
    /// weights[l]: NativeArray for layer l's weight matrix
    /// biases[l]: NativeArray for layer l's bias vector
    /// layerSizes: array of ints [inputSize, hidden0Size, hidden1Size, ..., outputSize]
    /// </summary>
    /// <returns>
    /// h[l] = pre-activation as layer l, length = layerSizes[l+1]
    /// a[l] = post-activation as layer l, length = layerSizes[l+1]
    /// a[0] = first hidden layer output
    /// </returns>
    /// To add batching, change this about the parameters:
    ///  NativeArray<float>[] inputs, // Length = batch size, each element is input vector for one sample
    public static void ForwardPass(
        ref mlpInstance mlp,
        NativeArray<float> inputs,
        float temperature,
        int batchSize
        )
    {
        // Start with input

        // Make operation job
        MatMulVecAddVecJob matMulAddJob = new MatMulVecAddVecJob
        {
            W = new NativeSlice<float>(mlp.weights, 0, mlp.numNodes * mlp.numInputs),
            A = inputs,
            B = new NativeSlice<float>(mlp.biases, 0, mlp.numNodes),
            AN = new NativeSlice<float>(mlp.preActivations, 0, mlp.numNodes),
            colsA = mlp.numInputs
        };

        JobHandle handle = matMulAddJob.Schedule(mlp.numOutputs, 64);
        handle.Complete();
        UnityEngine.Debug.Log("Completed first layer matmul + bias add");

        // Make activation job
        tanhJob activationJob = new tanhJob
        {
            In = new NativeSlice<float>(mlp.preActivations, 0, mlp.numNodes),
            Out = new NativeSlice<float>(mlp.activations, 0, mlp.numNodes)
        };

        handle = activationJob.Schedule(mlp.numNodes, 64);
        handle.Complete();
        UnityEngine.Debug.Log("Completed first layer activation");

        for (int l = 1; l < mlp.numLayers; l++)
        {
            // For each layer, compute pre-activation and post-activation
            int weightIndex = (mlp.numInputs * mlp.numNodes) + ((l - 1) * mlp.numNodes * mlp.numNodes);
            int weightLength = mlp.numNodes * mlp.numNodes;
            int prevActIndex = (l - 1) * mlp.numNodes;
            int prevActLength = mlp.numNodes;
            int biasIndex = l * mlp.numNodes;
            int biasLength = mlp.numNodes;
            int preActIndex = l * mlp.numNodes;
            int preActLength = mlp.numNodes;
            int actIndex = l * mlp.numNodes;
            int actLength = mlp.numNodes;
            // Make operation job
            matMulAddJob = new MatMulVecAddVecJob
            {
                W = new NativeSlice<float>(mlp.weights, weightIndex, weightLength),
                A = new NativeSlice<float>(mlp.activations, prevActIndex, prevActLength),
                B = new NativeSlice<float>(mlp.biases, biasIndex, biasLength),
                AN = new NativeSlice<float>(mlp.preActivations, preActIndex, preActLength),
                colsA = mlp.numNodes
            };

            handle = matMulAddJob.Schedule(mlp.numNodes, 64);
            handle.Complete();
            Debug.Log("Completed {" + l + "} layer matmul + bias add");

            // Make activation job
            activationJob = new tanhJob
            {
                In = new NativeSlice<float>(mlp.preActivations, preActIndex, preActLength),
                Out = new NativeSlice<float>(mlp.activations, actIndex, preActLength)
            };

            handle = activationJob.Schedule(mlp.numNodes, 64);
            handle.Complete();
            Debug.Log("Completed {" + l + "} layer activation");
        }

        // Output layer
        // Make operation job
        matMulAddJob = new MatMulVecAddVecJob
        {
            W = new NativeSlice<float>(mlp.weights,
                (mlp.numInputs * mlp.numNodes) + ((mlp.numLayers - 1) * mlp.numNodes * mlp.numNodes),
                mlp.numOutputs * mlp.numNodes),
            A = new NativeSlice<float>(mlp.activations,
                (mlp.numLayers - 1) * mlp.numNodes,
                mlp.numNodes),
            B = new NativeSlice<float>(mlp.biases,
                (mlp.numLayers) * mlp.numNodes,
                mlp.numOutputs),
            AN = new NativeSlice<float>(mlp.preActivations,
                (mlp.numLayers) * mlp.numNodes,
                mlp.numOutputs),
            colsA = mlp.numNodes
        };

        handle = matMulAddJob.Schedule(mlp.numOutputs, 64);
        handle.Complete();
        Debug.Log("Completed output layer matmul + bias add");

        // Use linear identity activation for output layer 
        // Represents direction vector
        // Copy preActivation straight across into activation
        tanhJob outputAct = new tanhJob
        {
            In = new NativeSlice<float>(mlp.preActivations,
            mlp.numLayers * mlp.numNodes,
            mlp.numOutputs), // MxK
            Out = new NativeSlice<float>(mlp.activations,
            mlp.numLayers * mlp.numNodes,
            mlp.numOutputs)
        };

        handle = outputAct.Schedule(mlp.numOutputs, 64);
        handle.Complete();
        Debug.Log("Completed output layer activation (tanh)");
    }

    //NativeReference<int> selectedIndex = new NativeReference<int>();
    //SampleBernoulli finalJob = new SampleBernoulli
    //{
    //    probabilities = outputs,
    //    selectedIndex = selectedIndex,
    //    numValues = mlp.numOutputs
    //};

    //handle = activationJob.Schedule(mlp.numNodes, 64);
    //    handle.Complete();
    //    Debug.Log("Completed output selection");

    //    return outputs[selectedIndex.Value];


    // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
    // FloatPrecision.Low uses lower precision where possible with faster math
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    public static void BackPass(
        ref mlpInstance mlp,
        int batchSize,
        NativeArray<float> loss,
        NativeArray<int> lossPartitions, // length of each parition in successive, contiguous memory
        NativeArray<float> inputs // the ForwardPass input
        )
    {
        int H = mlp.numNodes;
        int O = mlp.numOutputs;
        int I = mlp.numInputs;
        int L = mlp.numLayers;

        // Partial of output layer with respect to loss
        var outputNode = NodeBlock(L, mlp);

        int sum = 0;
        for (int i = 0; i < lossPartitions.Length; i++) { sum += (int)lossPartitions[i]; }
        if (sum != O) { Debug.LogError("[ERROR] Loss partitions do not sum to output size"); }

        int skip = 0;
        for (int i = 0; i < lossPartitions.Length; i++)
        {
            skip += (i == 0) ? 0 : lossPartitions[i-1];
            ScaledoutputGradJob lossJob = new ScaledoutputGradJob
            {
                predicted = new NativeSlice<float>(mlp.activations,
                    outputNode.start + skip,
                    lossPartitions[i]),
                scalarReward = new NativeSlice<float>(loss, i, 1),
                gradients = new NativeSlice<float>(mlp.layerGrads,
                    outputNode.start + skip,
                    lossPartitions[i]),
            };

            JobHandle lossHandle = lossJob.Schedule(lossPartitions[i], 64);
            lossHandle.Complete();
            Debug.Log("Completed "+i+"th loss partition gradient calculation");
        }

        // Partial of biases of output layer with respect to loss
        BiasGradJob lastBiasesJob = new BiasGradJob
        {
            dNextLayer = new NativeSlice<float>(mlp.layerGrads,
                outputNode.start,
                outputNode.length), // derivative of the next layer
            dBias = new NativeSlice<float>(mlp.biasGrads,
                outputNode.start,
                outputNode.length) // output array for bias gradients
        };

        JobHandle handle = lastBiasesJob.Schedule(O, 64);
        handle.Complete();
        Debug.Log("Completed last layer bias gradient calculation");

        // Partial of weights from last layer to output layer with respect to loss
        var lastHiddenNode = NodeBlock(L - 1, mlp);
        var outBlock = OutputBlock(mlp);
        WeightGradJob lastWeightsJob = new WeightGradJob
        {
            dNextLayer = new NativeSlice<float>(mlp.layerGrads,
                outputNode.start,
                outputNode.length), // derivative of the next layer
            preActivationsT = new NativeSlice<float>(mlp.preActivations,
                lastHiddenNode.start,
                lastHiddenNode.length), // activations from the previous layer
            dWeights = new NativeSlice<float>(mlp.weightGrads,
                outBlock.start,
                outBlock.length), // output array for weight gradients
            colsW = H
        };

        handle = lastWeightsJob.Schedule(outBlock.length, 64);
        handle.Complete();
        Debug.Log("Completed last layer weight gradient calculation");

        for (int l = 0; l < L; l++) // Should handle input layer as well.
        {
            int k = L - 1 - l; // Reverse layer index for backprop
            var kNode = NodeBlock(k, mlp);
            var kNextNode = (k == L - 1) ? outputNode : NodeBlock(k + 1, mlp);
            var kNextFeed = (k == L - 1) ? outBlock : FeedIntoBlock(k + 1, mlp);
            var feedIntok = FeedIntoBlock(k, mlp);
            int beforeStart = (k == 0) ? 0 : NodeBlock(k - 1, mlp).start;
            int beforeLength = (k == 0) ? I : H;

            NativeSlice<float> dA_k = new NativeSlice<float>(mlp.layerGrads, kNode.start, kNode.length);

            // Partial of layer l with respect to loss
            LayerGradJob layerJob = new LayerGradJob
            {
                W = new NativeSlice<float>(mlp.weights, kNextFeed.start, kNextFeed.length), // NxM
                dNextLayer = new NativeSlice<float>(mlp.layerGrads, kNextNode.start, kNextNode.length), // Nx1
                dPrevLayer = dA_k, // Mx1
                rowsW = kNextNode.length, // N
                colsW = H // M
            };

            handle = layerJob.Schedule(H, 64);
            handle.Complete();
            Debug.Log("Completed {" + l + "} layer bias gradient calculation");

            // Partial derivative of ReLU of layer l with respect to loss
            tanhGradJob actGradJob = new tanhGradJob
            {
                dIn = dA_k,
                preActivation = new NativeSlice<float>(mlp.preActivations, kNode.start, kNode.length),
                dOut = dA_k
            };

            handle = actGradJob.Schedule(H, 64);
            handle.Complete();
            Debug.Log("Completed {" + l + "} layer activation gradient calculation");

            // Partial of biases of layer l with respect to loss
            BiasGradJob biasJob = new BiasGradJob
            {
                dNextLayer = dA_k, // derivative of the next layer
                dBias = new NativeSlice<float>(mlp.biasGrads, kNode.start, kNode.length) // output array for bias gradients
            };

            handle = biasJob.Schedule(H, 64);
            handle.Complete();
            Debug.Log("Completed {" + l + "} layer bias gradient calculation");

            // Partial of weights of layer l-1 (or input) to layer l with respect to loss
            WeightGradJob weightsJob = new WeightGradJob
            {
                dNextLayer = dA_k, // derivative of the next layer
                preActivationsT = (k == 0) ? inputs : new NativeSlice<float>(mlp.activations, beforeStart, beforeLength), // activations from the previous layer
                dWeights = new NativeSlice<float>(mlp.weightGrads, feedIntok.start, feedIntok.length), // output array for weight gradients
                colsW = beforeLength
            };

            handle = weightsJob.Schedule(feedIntok.length, 64);
            handle.Complete();
            Debug.Log("Completed {" + l + "} layer bias gradient calculation");
        }
        ;

    }

    public static void Update(
        ref mlpInstance mlp,
        float lr,
        float gradmax
        )
    {
        int H = mlp.numNodes;
        int O = mlp.numOutputs;
        int L = mlp.numLayers;

        var outputNode = NodeBlock(L, mlp);
        SGDUpdateJob lastBiasesJob = new SGDUpdateJob
        {
            param = new NativeSlice<float>(mlp.biases,
                outputNode.start,
                outputNode.length),
            grads = new NativeSlice<float>(mlp.biasGrads,
                outputNode.start,
                outputNode.length),
            lr = lr,
            gradmax = gradmax,
            l = -1
        };

        JobHandle handle = lastBiasesJob.Schedule(O, 64);
        handle.Complete();
        Debug.Log("Updated last layer biases");

        var outputFeed = OutputBlock(mlp);
        SGDUpdateJob lastWeightsJob = new SGDUpdateJob
        {
            param = new NativeSlice<float>(mlp.weights,
                outputFeed.start,
                outputFeed.length),
            grads = new NativeSlice<float>(mlp.weightGrads,
                outputFeed.start,
                outputFeed.length),
            lr = lr,
            gradmax = gradmax,
            l = -1
        };

        handle = lastWeightsJob.Schedule(outputFeed.length, 64);
        handle.Complete();
        Debug.Log("Updated last layer weights");

        for (int k = 0; k < L; k++) // Should handle input layer as well.
        {
            var kNode = NodeBlock(k, mlp);
            var feedIntok = FeedIntoBlock(k, mlp);

            SGDUpdateJob biasJob = new SGDUpdateJob
            {
                param = new NativeSlice<float>(mlp.biases,
                kNode.start,
                kNode.length),
                grads = new NativeSlice<float>(mlp.biasGrads,
                kNode.start,
                kNode.length),
                lr = lr,
                gradmax = gradmax,
                l = k
            };

            handle = biasJob.Schedule(H, 64);
            handle.Complete();
            Debug.Log("Updated {" + k + "} layer biases");

            SGDUpdateJob weightJob = new SGDUpdateJob
            {
                param = new NativeSlice<float>(mlp.weights,
                    feedIntok.start,
                    feedIntok.length),
                grads = new NativeSlice<float>(mlp.weightGrads,
                    feedIntok.start,
                    feedIntok.length),
                lr = lr,
                gradmax = gradmax,
                l = k
            };

            handle = weightJob.Schedule(feedIntok.length, 64);
            handle.Complete();
            Debug.Log("Updated {" + k + "} layer weights");
        }
        ;
    }
    #endregion

    #region Helpers

    private static (int start, int length) NodeBlock(int i, mlpInstance mlp)
    {
        if (i < 0 || i > mlp.numLayers)
        {
            Debug.LogError("[ERROR] NodeBlock index out of range.");
            return (-1, -1);
        }
        if (i == mlp.numLayers) return (mlp.numLayers * mlp.numNodes, mlp.numOutputs);
        return (i * mlp.numNodes, mlp.numNodes);
    }

    private static (int start, int length) FeedIntoBlock(int i, mlpInstance mlp)
    {
        if (i < 0 || i > mlp.numLayers - 1)
        {
            Debug.LogError("[ERROR] FeedIntoBlock index out of range. If you meant the output weights, use OutputBlock().");
            return (-1, -1);
        }
        if (i == 0) return (0, mlp.numInputs * mlp.numNodes);
        return (mlp.numInputs * mlp.numNodes + (i - 1) * mlp.numNodes * mlp.numNodes, mlp.numNodes * mlp.numNodes);
    }

    private static (int start, int length) OutputBlock(mlpInstance mlp)
    {
        int start = mlp.numWeights - (mlp.numOutputs * mlp.numNodes);
        int length = mlp.numOutputs * mlp.numNodes;
        return (start, length);
    }

    private static string PrintNativeSlice<T>(NativeSlice<T> slice) where T : struct
    {
        string output = "[";
        for (int i = 0; i < slice.Length; i++)
        {
            output += slice[i].ToString();
            if (i < slice.Length - 1) output += ", ";
        }
        output += "]";
        return output;
    }

    #endregion
}


/// TODO
/// [] add batching
/// [x] add update function
/// [] record important stats to be visualized
///    - [] loss
///    - [] gradient info
/// [x] Gaussian initialization
/// [] He initialization
/// [] UC-Adjoint
/// [] Ensure proper disposal & scheduling values
/// 
