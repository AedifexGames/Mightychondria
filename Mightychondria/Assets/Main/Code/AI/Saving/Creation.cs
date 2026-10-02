using System.IO;
using Assets.Main.Code.AI.Controller;
using UnityEngine;

namespace Assets.Main.Code.AI.Saving
{
    public static class Creation
    {
        public static SubModel LoadModel() // string modelPath)
        {
            // TODO: Overhaul

            SubModel model = new();
            // if (File.Exists(modelPath))
            // {
            //     model = model.LoadWeights(modelPath);
            //     Debug.Log("[INFO] Loaded model from path: " + modelPath);
            // }
            // else
            // {
            //     CreateFileIfNotExists(modelPath);
            //     model.InitializeModel();
            //     Debug.Log("[INFO] Initialized new model with default values. Model path: " + modelPath);
            // }
            // return model;
            return model;
        }


        public static void CreateFileIfNotExists(string path)
        {
            if (!System.IO.File.Exists(path))
            {
                System.IO.File.Create(path).Dispose(); // Create the file and immediately close it
                Debug.Log("[INFO] Created file at path: " + path);
            }
        }

        public static void CreateDirectoryIfNotExists(string path)
        {
            if (!System.IO.Directory.Exists(path))
            {
                System.IO.Directory.CreateDirectory(path);
                Debug.Log("[INFO] Created directory at path: " + path);
            }
        }

        public static void GenerateModelFileName(string folderPath, string baseFileName, out string modelFilePath)
        {
            int version = 1;
            modelFilePath = Path.Combine(folderPath, $"{baseFileName}{version}.bin");

            while (System.IO.File.Exists(modelFilePath))
            {
                version++;
                modelFilePath = Path.Combine(folderPath, $"{baseFileName}{version}.bin");
            }
        }

        public static void CreateModelFileIfNotExists(string folderPath, string modelFileName)
        {
            CreateDirectoryIfNotExists(folderPath);
            string modelFilePath = Path.Combine(folderPath, modelFileName);
            CreateFileIfNotExists(modelFilePath);
        }
    }
}