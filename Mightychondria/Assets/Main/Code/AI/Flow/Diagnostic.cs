using UnityEngine;

namespace AI.Flow
{
    public static class Diagnostic
    {
        public static void PrintModelInfo(mlpInstance model)
        {
            Debug.Log($"[INFO] Model Name: {model.name}");
            Debug.Log($"[INFO] Number of Layers: {model.layers.Length}");
            for (int i = 0; i < model.layers.Length; i++)
            {
                var layer = model.layers[i];
                Debug.Log($"[INFO] Layer {i + 1}: Type={layer.Type}, Size={layer.Size}");
            }
        }
    }
}