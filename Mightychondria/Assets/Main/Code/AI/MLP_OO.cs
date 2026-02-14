//using UnityEngine;

//public class MLP : MonoBehaviour
//{
//    #region Variables
//    // Frame delay interval
//    private int _frameDelay;
//    private int numInputs;
//    private int numLayers;
//    private int numNodes;
//    private int numOutputs;

//    //private Tenso[] layers;
//    #endregion

//    #region Setters and Getters
//    void setNumInputs(int numInputs) { if (numInputs < 0) { UnityEngine.Debug.LogError("[ERROR] numInputs cannot be negative."); } this.numInputs = numInputs;}
//    int getNumInputs() { return numInputs; }

//    void setNumLayers(int numLayers) { if (numLayers < 0) { UnityEngine.Debug.LogError("[ERROR] numLayers cannot be negative."); } this.numLayers = numLayers; }
//    int getNumLayers() { return numLayers; }

//    void setNumNodes(int numNodes) { if (numNodes < 0) { UnityEngine.Debug.LogError("[ERROR] numNodes cannot be negative."); } this.numNodes = numNodes; }
//    int getNumNodes() { return numNodes; }

//    void setNumOutputs(int numOutputs) { if (numOutputs < 0) { UnityEngine.Debug.LogError("[ERROR] numOutputs cannot be negative."); } this.numOutputs = numOutputs; }
//    int getNumOutputs() { return numOutputs; }
//    #endregion

//    /// <summary>
//    /// Creates the layers of the network from provided information. Defaults to previously set values.
//    /// </summary>
//    /// <param name="numInputs">[Optional] Number of inputs to MLP</param>
//    /// <param name="numLayers">[Optional] Nnumber of hidden layers between MLP input & output</param>
//    /// <param name="numNodes">[Optional] Number of nodes composing each hidden layer.</param>
//    /// <param name="numOutputs">[Optional] Number of outputs from MLP</param>
//    void createLayers(int numInputs=0, int numLayers=0, int numNodes=0, int numOutputs=0)
//    {
//        // Check arguments
//        if (numInputs < 0 || numLayers < 0 || numNodes < 0 || numOutputs < 0) { UnityEngine.Debug.LogWarning("[WARNING] MLP layer size values cannot be negative. Attempting previously specified values."); }
//        if (numInputs <= 0) { if (this.numInputs <= 0) { UnityEngine.Debug.LogError("[ERROR] numInputs has not been set to a positive value. Input an argument or use setNumInputs()."); } }
//        else { setNumInputs(numInputs); }
//        if (numLayers <= 0) { if (this.numLayers <= 0) { UnityEngine.Debug.LogError("[ERROR] numLayers has not been set to a positive value. Input an argument or use setNumLayers()."); } }
//        else { setNumLayers(numLayers); }
//        if (numNodes <= 0) { if (this.numNodes <= 0) { UnityEngine.Debug.LogError("[ERROR] numNodes has not been set to a positive value. Input an argument or use setNumNodes()."); } }
//        else { setNumNodes(numNodes); }
//        if (numOutputs <= 0) { if (this.numOutputs <= 0) { UnityEngine.Debug.LogError("[ERROR] numOutputs has not been set to a positive value. Input an argument or use setNumOutputs()."); } }
//        else { setNumOutputs(numOutputs); }


//    }

//    #region CoreLoop
//    // Start is called once before the first execution of Update after the MonoBehaviour is created
//    void Start()
//    {
        
//    }

//    // Run inference on MLP when called
//    void Inference()
//    {
        
//    }
//    #endregion

//}
