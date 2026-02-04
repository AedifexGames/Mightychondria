using System.Data;
using System.Diagnostics;
using UnityEngine;

public class Tensor
{
    #region Variables
    private float[] matrix;
    private int height;
    private int width;
    #endregion

    void CreateMatrix(int rows, int cols)
    {
        height = rows;
        width = cols;
        matrix = new float[rows * cols];
    }

    float IndexMatrix(int row, int col)
    {
        // Edge case management
        if (matrix == null) { UnityEngine.Debug.LogError("[ERROR] Matrix uncreated."); return 0; };
        if (row < 0 || col < 0) { UnityEngine.Debug.LogError("[ERROR] Row or Col cannot be < 0."); return 0; };
        if (row >= height || col >= width) { UnityEngine.Debug.LogError("[ERROR] Row or Col cannot exceed matrix height or width respectively."); return 0; };

        return matrix[row * width + col];
    }

}
