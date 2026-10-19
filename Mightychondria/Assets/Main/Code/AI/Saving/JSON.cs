using UnityEngine;

namespace AI.Saving
{
    public static class Directory
    {
        public static void CreateDirectoryIfNotExists(string path)
        {
            if (!System.IO.Directory.Exists(path))
            {
                System.IO.Directory.CreateDirectory(path);
                Debug.Log("[INFO] Created directory at path: " + path);
            }
        }

        // Convert SubModel to JSON string
        // public static string SubModelToJSON(SubModel subModel)
        // {
        //     // Discard grads, activations, etc

        // }
    }
}