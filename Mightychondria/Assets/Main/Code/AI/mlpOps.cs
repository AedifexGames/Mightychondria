using System.ComponentModel;
using System.Data.Common;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using ReadOnlyAttribute = Unity.Collections.ReadOnlyAttribute;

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
        public int rowsA, colsA, rowsC;

        public void Execute(int i)
            // Called once per index. Different i (row in C) across threads.
            // i = row index in C & A
        {
            // Move i rows down
            int Arow = i * colsA;
            int Crow = i * rowsC;

            // Iterate columns
            for (int j = 0; j < rowsC; j++)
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
        [ReadOnly] public NativeArray<float> A; // MxK
        [ReadOnly] public NativeArray<float> BT; // KxN Transpose = NxK
        [ReadOnly] public NativeArray<float> Vec; // N Vector
        [WriteOnly] public NativeArray<float> C; // MxN
        public int rowsA, colsA, rowsC;
        public void Execute(int i)
        {
            // Move i rows down
            int Arow = i * colsA;
            int Crow = i * rowsC;

            // Iterate columns
            for (int j = 0; j < rowsC; j++)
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

    #region Activations

    // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
    // FloatPrecision.Low uses lower precision where possible with faster math
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    public struct ReLU : IJobParallelFor
    {
        // Temp arrays
        [ReadOnly] public NativeArray<float> A; // MxK
        [ReadOnly] public NativeArray<float> BT; // KxN Transpose = NxK
        [ReadOnly] public NativeArray<float> Vec; // N Vector
        [WriteOnly] public NativeArray<float> C; // MxN
        public int rowsA, colsA, rowsC;
        public void Execute(int i)
        {
            // Move i rows down
            int Arow = i * colsA;
            int Crow = i * rowsC;

            // Iterate columns
            for (int j = 0; j < rowsC; j++)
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

    #region Derivatives

    // FloatMode.Fast allows operation reording, fused multipl-add (FMA), and disables strict IEEE compliance
    // FloatPrecision.Low uses lower precision where possible with faster math
    [BurstCompile(FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    public struct Backpass : IJobParallelFor
    {
        // Temp arrays
        [ReadOnly] public NativeArray<float> A; // MxK
        [ReadOnly] public NativeArray<float> BT; // KxN Transpose = NxK
        [ReadOnly] public NativeArray<float> Vec; // N Vector
        [WriteOnly] public NativeArray<float> C; // MxN
        public int rowsA, colsA, rowsC;
        public void Execute(int i)
        {
            // Move i rows down
            int Arow = i * colsA;
            int Crow = i * rowsC;

            // Iterate columns
            for (int j = 0; j < rowsC; j++)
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
}
