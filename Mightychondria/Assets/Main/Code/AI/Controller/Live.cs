// using UnityEngine;
// using System;
// using System.IO;
// using System.Collections.Generic;
// using Unity.Collections;
// using static UnityEditor.ShaderGraph.Internal.KeywordDependentCollection;
// using System.Linq;
// using Physics;
// using Assets.Main.Code.AI.Observation;

// namespace Assets.Main.Code.AI.Controller
// {
//     public class MLPManager : MonoBehaviour
//     {
//         // Start is called once before the first execution of Update after the MonoBehaviour is created
//         private int increment = 0;
//         private int updateIncrement = 0;
//         private readonly int[] mlpDefaultValues = { 8, 3, 4, 16 }; // in, out, layers, nodes
//         // DOUBLE CHECK THIS WITH ANDREW
//         // ALSO MAYBE MAKE SPECIFIC PATH FOR NEW MODELS AND HANDLE THEM METICULOUSLY 
//         private string modelPath = Path.Combine(Application.streamingAssetsPath, "modelStore/defaultModel.bin");
//         [SerializeField] private readonly int interval = 1; // Run every 10 frames
//         [SerializeField] private readonly int updateInterval = 1;
//         [SerializeField] private readonly float speed = 0.5f;

//         RigidbodyManager manager;

//         SubModel model;

//         Vector3 pastDiff;
//         Vector3 newDiff;
//         readonly float[] lastOutput = new float[] { 0, 0, 0 };

//         private void Awake()
//         {
//             // TODO: Overhaul

//             // SubModel model = new();
//             // if (File.Exists(modelPath))
//             // {
//             //     model = LoadWeights(modelPath);
//             //     Debug.Log("[INFO] Loaded model from path: " + modelPath);
//             // }
//             // else
//             // {
//             //     try
//             //     {
//             //         // Create folder if not already present
//             //         string folderPath = Path.Combine(Application.streamingAssetsPath, "modelStore");
//             //         if (!Directory.Exists(folderPath))
//             //         {
//             //             Directory.CreateDirectory(folderPath);
//             //             Debug.Log("[INFO] Created folder at path: " + folderPath);
//             //         }

//             //         // Create new location
//             //         // MAKE THIS AUTO CREATE THE NEXT MODEL VERSION
//             //         modelPath = Path.Combine(folderPath, "model1.bin");
//             //         using (FileStream fs = File.Create(modelPath)) { }
//             //         Debug.Log("[INFO] Created new model file at path: " + modelPath);
//             //     }
//             //     catch (Exception ex)
//             //     {
//             //         Debug.LogError("[EXCEPTION] Folder/file creation failed: " + ex.Message);
//             //     }

//             //     // Initialize model
//             //     model = new mlpInstance(mlpDefaultValues[0], mlpDefaultValues[1], mlpDefaultValues[2], mlpDefaultValues[3]);

//             //     mlpInstance.GaussianInitialization(ref model);
//             //     Debug.Log("[INFO] Initialized new model with default values. Model path: " + modelPath);

//             //     if (model.weights.IsCreated)
//             //     {
//             //         Debug.Log($"[MLP] Weights array is created. Length: {model.weights.Length}");
//             //         // Optionally print the first few weights to check if filled
//             //         int printCount = Mathf.Min(5, model.weights.Length);
//             //         string weightsPreview = "";
//             //         for (int i = 0; i < printCount; i++)
//             //             weightsPreview += model.weights[i] + (i < printCount - 1 ? ", " : "");
//             //         Debug.Log($"[MLP] First {printCount} weights: {weightsPreview}");
//             //     }
//             //     else
//             //     {
//             //         Debug.LogWarning("[MLP] Weights array is NOT created!");
//             //     }
//             // }
//         }

//         void Start()
//         {
//             // TODO: Overhaul

//             // Debug.Log("[INFO] MLPManager Start() called. Model path: " + modelPath);
//             // // Check if training or running inference
//             // // Check if weights can be loaded or new MLP needs to be made
//             // manager = GetComponent<RigidbodyManager>();
//             // if (!manager.HasForce("WalkModule"))
//             //     manager.AddForce("WalkModule", Vector3.zero, 0f);

//             // newDiff = envInterface.DistanceToCoin;
//             // Debug.Log("[INFO] MLPManager initialized. Model path: " + modelPath);
//         }


//         // Update is called once per frame
//         void Update()
//         {
//             // TODO: Overhaul

//             // // Either ever X frames or every X miliseconds
//             // if (increment % interval != 0) { increment++; return; }
//             // Debug.Log("[INFO] MLPManager hit pass interval");
//             // increment = 0;

//             // bool updateFrame = false;
//             // if (updateIncrement % updateInterval != 0) { updateIncrement++; }
//             // else { Debug.Log("[INFO] MLPManager hit update interval");
//             //     updateIncrement = 0;
//             //     updateFrame = true;
//             // }

//             // // GetInput()
//             // if (envInterface == null)
//             // {
//             //     Debug.LogError("[ERROR] Environment interface reference has not been set.");
//             //     return;
//             // }

//             // // Metrics
//             // //pastDiff5 = pastDiff4;
//             // //pastDiff4 = pastDiff3;
//             // //pastDiff3 = pastDiff2;
//             // //pastDiff2 = pastDiff;
//             // pastDiff = newDiff;
//             // newDiff = envInterface.DistanceToCoin;
//             // float pastDist = pastDiff.magnitude;
//             // float newDist = newDiff.magnitude;
//             // (float xDist, float yDist, float zDist) = getComponentDists(newDiff);
//             // (float pastXDist, float pastYDist, float pastZDist) = getComponentDists(pastDiff);
//             // //(float pastXDist2, float pastYDist2, float pastZDist2) = getComponentDists(pastDiff2);
//             // //(float pastXDist3, float pastYDist3, float pastZDist3) = getComponentDists(pastDiff3);
//             // //(float pastXDist4, float pastYDist4, float pastZDist4) = getComponentDists(pastDiff4);
//             // //(float pastXDist5, float pastYDist5, float pastZDist5) = getComponentDists(pastDiff5);

//             // // Construct input
//             // NativeArray<float> input = new NativeArray<float>(
//             //     new float[] { 
//             //         xDist, 
//             //         yDist, 
//             //         zDist,
//             //         pastXDist,
//             //         pastYDist,
//             //         pastZDist,
//             //         lastOutput[0],
//             //         lastOutput[1]
//             //     }, 
//             //     Allocator.Persistent
//             // );

//             // // ForwardPass()
//             // mlpOps.ForwardPass(ref model, input, 1, 1);

//             // // Get output
//             // int outputStart = model.totalNodes - model.numOutputs;
//             // //lastOutput5 = lastOutput4;
//             // //lastOutput4 = lastOutput3;
//             // //lastOutput3 = lastOutput2;
//             // //lastOutput2 = lastOutput;
//             // for (int i=0; i<2; i++) {

//             //     lastOutput[i] = model.activations[outputStart + i];
//             // }
//             // Vector3 outputVec = new Vector3(lastOutput[0], 0, lastOutput[1]);
//             // //Vector3 direction = outputVec.normalized;
//             // Debug.Log("[INFO] Output vector: " + outputVec + ", Speed: " + lastOutput[2]+0.5f);

//             // // Perform action
//             // // PROTO MOVEMENT -- FIX WITH AIInputProvider
//             // Vector3 initialVelocity = outputVec * (lastOutput[2] + 0.5f);
//             // float decayRate = 0.4f;
//             // manager.AddForce("WalkModule", initialVelocity, decayRate);

//             // if (updateFrame)
//             // {
//             //     // Backpass()
//             //     Vector3 desiredDir = newDiff.magnitude > 0 ? newDiff.normalized : newDiff;
//             //     int scalar = 100;
//             //     float converge_direction = cosineSimilarity(outputVec, desiredDir);
//             //     float maximize_speed = (pastDist - newDist) / (interval * speed); // normalize by max distance coverage
//             //     //float loss = scalar * (converge_direction + maximize_speed);
//             //     Debug.Log("[INFO] loss = " + converge_direction + ", " + maximize_speed);
//             //     // PROTO LOSS
//             //     NativeArray<float> rewardNaArr = new NativeArray<float>(new float[] { converge_direction, scalar * maximize_speed }, Allocator.TempJob);
//             //     NativeArray<int> partitions = new NativeArray<int>(new int[] { 2, 1 }, Allocator.TempJob);
//             //     mlpOps.BackPass(ref model, 1, rewardNaArr, partitions, input);
//             //     input.Dispose();
//             //     rewardNaArr.Dispose();

//             //     // Update()
//             //     mlpOps.Update(ref model, 0.1f, 5.0f);
//             // }
//             // else { input.Dispose(); }
//         }

//         private void OnDestroy()
//         {
//             if (model.weights.IsCreated) model.Dispose();
//         }

//     }
// }