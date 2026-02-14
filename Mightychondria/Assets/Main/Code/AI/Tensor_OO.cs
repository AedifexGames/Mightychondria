//using System.Linq;

//public class Tensor
//{
//    #region Variables
//    private float[] tensor;
//    private int[] dimensions;
//    private int dimensionality;

//    private int maxSize =  0;
//    #endregion

//    #region Matrix
//    // Get max tensor size
//    int getMaxSize() { return maxSize; }

//    // Set max tensor size
//    void setMaxSize(int max) {  maxSize = max; }

//    /// <summary>
//    /// Creates a tensor of arbitrary size and dimensions
//    /// </summary>
//    /// <remarks>
//    /// Holds scalars, vectors, matrices, and tensors
//    /// </remarks>
//    /// <param name="newDimensions">Integers of tensor dimension sizes.</param>
//    void CreateTensor(params int[] newDimensions)
//    {
//        // Record tensor meta data
//        dimensions = newDimensions;
//        dimensionality = newDimensions.Length;

//        int size = 1;
//        foreach (int dim in newDimensions)
//        {
//            // Remove invalid dimension from count
//            if (dim <= 0)
//            {
//                UnityEngine.Debug.LogWarning("[WARNING] Tensor dimensions should not <= 0. This dimension is removed and may interfere with expected operation behavior.");
//                dimensionality--;
//            }
//            else
//            {
//                // Caldulate size with valid dimensions 
//                size *= dim;
//            }
//        }

//        // Check size constraint
//        if (maxSize > 0)
//        {
//            if (size >= maxSize) { UnityEngine.Debug.LogError("[ERROR] Inidividual tensor size has reached set max size constraint."); }
//            else if (size >= maxSize * 0.75) { UnityEngine.Debug.LogWarning("[WARNING] Individual tensor size near set max size constraint. Contiguous memory may be unavailable."); }
//        }

//        // Remove invalid dimensions
//        dimensions = dimensions.Where(n => n <= 0).ToArray();

//        // Initiate tensor with appropriate size
//        tensor = new float[size];
//    }


//    /// <summary>
//    /// Retreives the value stored in a tensor at a provided location within it's dimensions.
//    /// </summary>
//    /// <param name="indices">Integer dimension positions within tensor.</param>
//    /// <returns>Floating point value from tensor.</returns>
//    float IndexTensor(params int[] indices)
//    {
//        // Edge case management
//        if (tensor == null) { UnityEngine.Debug.LogError("[ERROR] Tensor uncreated."); return 0; };
//        if (indices.Length != dimensionality) { UnityEngine.Debug.LogError("[ERROR] Indice count does not match tensor dimensionality"); return 0; };
//        for (int i=0; i<dimensionality; i++)
//        { // Check index validity
//            if (indices[i] < 0) { UnityEngine.Debug.LogError("[ERROR] Index cannot be < 0."); return 0; };
//            if (indices[i] >= dimensions[i]) { UnityEngine.Debug.LogError("[ERROR] Index cannot exceed respective tensor dimension sizes."); return 0; };
//        }

//        // Calculate flattened index position
//        int flatIndex = 1;
//        for (int i = 0; i < dimensionality; i++) 
//        {
//            // Add last element
//            if (i == dimensionality - 1) { flatIndex += indices[i]; }
//            // Move along entire dimensions
//            else { flatIndex += (indices[i] * dimensions[i]); }
//        }

//        return flatIndex;
//    }
//    #endregion

//    #region Operations
//    //static void Add(Tenso t1, Tenso t2)
//    //{

//    //}

//    //static void Multiply(Tenso t1, Tenso t2)
//    //{

//    //}

//    /// <summary>
//    /// Transposes the stored tensor
//    /// </summary>
//    /// <param name="axis">An inte</param>
//    void Transpose(params int[] axis)
//    {

//        if (dimensionality < 3) 
//        {
//            if (axis.Length > 0) { UnityEngine.Debug.LogWarning("[WARNING] Axis parameters unneeded for tensors of dimensionality < 3."); }

//        }
//        else
//        {
//            if (axis.Length != dimensionality) { UnityEngine.Debug.LogWarning("[ERROR] Axis parameters required for tensors of dimensionality >= 3"); }
//        }
//    }

//    /// <summary>
//    /// Indexes the stored untransposed tensor 
//    /// </summary>
//    /// <remark>*as if the stored tensor were in transpose form*</remark>
//    /// <param name="indices">An integer array of dimension positions within transposed tensor.</param>
//    /// <returns></returns>
//    float IndexTranspose(params int[] indices)
//    {

//        return 0;
//    }

//    #endregion

//}
