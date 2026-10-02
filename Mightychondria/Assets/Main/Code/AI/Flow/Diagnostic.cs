using Assets.Main.Code.AI.Controller;
using UnityEngine;

namespace Assets.Main.Code.AI.Controller
{
    public partial struct SubModel
    {
        public static void PrintModelInfo(SubModel model)
        {
            Debug.Log($"[INFO] Model Name: {model.name}");
            Debug.Log($"[INFO] Number of Layers: {model.layerTypes.Count}");
            for (int i = 0; i < model.layerTypes.Count; i++)
            {
                string type = model.layerTypes[i];
                if (type.ToLower() == "linear")
                {
                Debug.Log($"[INFO] Layer {i + 1}: Type={type}, Size={model.layerSizes[i]}");
                } else {
                    Debug.Log($"[INFO] Layer {i + 1}: Type={type}");
                }
            }
        }
    }
}