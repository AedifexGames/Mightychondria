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
using System.Collections.Generic;
using NUnit.Framework.Constraints;

namespace AI.Calculation
{
    public static class Common
    {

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
}