using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using Unity.Collections;
using static UnityEditor.ShaderGraph.Internal.KeywordDependentCollection;
using System.Linq;
using Physics;


public class MLPManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private int increment = 0;
    private int updateIncrement = 0;
    private int[] mlpDefaultValues = { 8, 3, 4, 16 }; // in, out, layers, nodes
    // DOUBLE CHECK THIS WITH ANDREW
    // ALSO MAYBE MAKE SPECIFIC PATH FOR NEW MODELS AND HANDLE THEM METICULOUSLY 
    private string modelPath = Path.Combine(Application.streamingAssetsPath, "modelStore/defaultModel.bin");
    [SerializeField] private int interval = 1; // Run every 10 frames
    [SerializeField] private int updateInterval = 1;
    [SerializeField] private float speed = 0.5f;

    public mlpEnvInterface envInterface; // Reference to the environment interface
    RigidbodyManager manager;

    mlpInstance model;

    Vector3 pastDiff5;
    Vector3 pastDiff4;
    Vector3 pastDiff3;
    Vector3 pastDiff2;
    Vector3 pastDiff;
    Vector3 newDiff;
    float[] lastOutput5 = new float[] { 0, 0 };
    float[] lastOutput4 = new float[] { 0, 0 };
    float[] lastOutput3 = new float[] { 0, 0 };
    float[] lastOutput2 = new float[] { 0, 0 };
    float[] lastOutput = new float[] { 0, 0, 0 };

    private void Awake()
    {
        model = new mlpInstance();
        if (File.Exists(modelPath))
        {
            model = LoadWeights(modelPath);
            Debug.Log("[INFO] Loaded model from path: " + modelPath);
        }
        else
        {
            try
            {
                // Create folder if not already present
                string folderPath = Path.Combine(Application.streamingAssetsPath, "modelStore");
                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath);
                    Debug.Log("[INFO] Created folder at path: " + folderPath);
                }

                // Create new location
                // MAKE THIS AUTO CREATE THE NEXT MODEL VERSION
                modelPath = Path.Combine(folderPath, "model1.bin");
                using (FileStream fs = File.Create(modelPath)) { }
                Debug.Log("[INFO] Created new model file at path: " + modelPath);
            }
            catch (Exception ex)
            {
                Debug.LogError("[EXCEPTION] Folder/file creation failed: " + ex.Message);
            }

            // Initialize model
            model = new mlpInstance(mlpDefaultValues[0], mlpDefaultValues[1], mlpDefaultValues[2], mlpDefaultValues[3]);

            mlpInstance.GaussianInitialization(ref model);
            Debug.Log("[INFO] Initialized new model with default values. Model path: " + modelPath);

            if (model.weights.IsCreated)
            {
                Debug.Log($"[MLP] Weights array is created. Length: {model.weights.Length}");
                // Optionally print the first few weights to check if filled
                int printCount = Mathf.Min(5, model.weights.Length);
                string weightsPreview = "";
                for (int i = 0; i < printCount; i++)
                    weightsPreview += model.weights[i] + (i < printCount - 1 ? ", " : "");
                Debug.Log($"[MLP] First {printCount} weights: {weightsPreview}");
            }
            else
            {
                Debug.LogWarning("[MLP] Weights array is NOT created!");
            }
        }
    }

    void Start()
    {
        Debug.Log("[INFO] MLPManager Start() called. Model path: " + modelPath);
        // Check if training or running inference
        // Check if weights can be loaded or new MLP needs to be made
        manager = GetComponent<RigidbodyManager>();
        if (!manager.HasForce("WalkModule"))
            manager.AddForce("WalkModule", Vector3.zero, 0f);

        newDiff = envInterface.DistanceToCoin;
        Debug.Log("[INFO] MLPManager initialized. Model path: " + modelPath);
    }


    // Update is called once per frame
    void Update()
    {
        // Either ever X frames or every X miliseconds
        if (increment % interval != 0) { increment++; return; }
        Debug.Log("[INFO] MLPManager hit pass interval");
        increment = 0;

        bool updateFrame = false;
        if (updateIncrement % updateInterval != 0) { updateIncrement++; }
        else { Debug.Log("[INFO] MLPManager hit update interval");
            updateIncrement = 0;
            updateFrame = true;
        }

        // GetInput()
        if (envInterface == null)
        {
            Debug.LogError("[ERROR] Environment interface reference has not been set.");
            return;
        }

        // Metrics
        //pastDiff5 = pastDiff4;
        //pastDiff4 = pastDiff3;
        //pastDiff3 = pastDiff2;
        //pastDiff2 = pastDiff;
        pastDiff = newDiff;
        newDiff = envInterface.DistanceToCoin;
        float pastDist = pastDiff.magnitude;
        float newDist = newDiff.magnitude;
        (float xDist, float yDist, float zDist) = getComponentDists(newDiff);
        (float pastXDist, float pastYDist, float pastZDist) = getComponentDists(pastDiff);
        //(float pastXDist2, float pastYDist2, float pastZDist2) = getComponentDists(pastDiff2);
        //(float pastXDist3, float pastYDist3, float pastZDist3) = getComponentDists(pastDiff3);
        //(float pastXDist4, float pastYDist4, float pastZDist4) = getComponentDists(pastDiff4);
        //(float pastXDist5, float pastYDist5, float pastZDist5) = getComponentDists(pastDiff5);

        // Construct input
        NativeArray<float> input = new NativeArray<float>(
            new float[] { 
                xDist, 
                yDist, 
                zDist,
                pastXDist,
                pastYDist,
                pastZDist,
                lastOutput[0],
                lastOutput[1]
            }, 
            Allocator.Persistent
        );

        // ForwardPass()
        mlpOps.ForwardPass(ref model, input, 1, 1);

        // Get output
        int outputStart = model.totalNodes - model.numOutputs;
        //lastOutput5 = lastOutput4;
        //lastOutput4 = lastOutput3;
        //lastOutput3 = lastOutput2;
        //lastOutput2 = lastOutput;
        for (int i=0; i<2; i++) {

            lastOutput[i] = model.activations[outputStart + i];
        }
        Vector3 outputVec = new Vector3(lastOutput[0], 0, lastOutput[1]);
        //Vector3 direction = outputVec.normalized;
        Debug.Log("[INFO] Output vector: " + outputVec + ", Speed: " + lastOutput[2]+0.5f);

        // Perform action
        // PROTO MOVEMENT -- FIX WITH AIInputProvider
        Vector3 initialVelocity = outputVec * (lastOutput[2] + 0.5f);
        float decayRate = 0.4f;
        manager.AddForce("WalkModule", initialVelocity, decayRate);

        if (updateFrame)
        {
            // Backpass()
            Vector3 desiredDir = newDiff.magnitude > 0 ? newDiff.normalized : newDiff;
            int scalar = 100;
            float converge_direction = cosineSimilarity(outputVec, desiredDir);
            float maximize_speed = (pastDist - newDist) / (interval * speed); // normalize by max distance coverage
            //float loss = scalar * (converge_direction + maximize_speed);
            Debug.Log("[INFO] loss = " + converge_direction + ", " + maximize_speed);
            // PROTO LOSS
            NativeArray<float> rewardNaArr = new NativeArray<float>(new float[] { converge_direction, scalar * maximize_speed }, Allocator.TempJob);
            NativeArray<int> partitions = new NativeArray<int>(new int[] { 2, 1 }, Allocator.TempJob);
            mlpOps.BackPass(ref model, 1, rewardNaArr, partitions, input);
            input.Dispose();
            rewardNaArr.Dispose();

            // Update()
            mlpOps.Update(ref model, 0.1f, 5.0f);
        }
        else { input.Dispose(); }
    }


    public static void SaveWeights(string path, mlpInstance model)
    {
        // Code to save the weights of the MLP to a file or PlayerPrefs
        try
        {
            using (BinaryWriter writer = new BinaryWriter(File.Open(path, FileMode.Create)))
            {
                // Save hyperparameters
                writer.Write((int)model.numInputs);
                writer.Write((int)model.numLayers);
                writer.Write((int)model.numNodes);
                writer.Write((int)model.numOutputs);

                // Save weights
                foreach (float weight in model.weights)
                {
                    writer.Write((float)weight);
                }

                // Save biases
                foreach (float bias in model.biases)
                {
                    writer.Write((float)bias);
                }

                // Save activations
                foreach (float activation in model.activations)
                {
                    writer.Write((float)activation);
                }

                // Save preactivations IS THIS NEEDED?
                foreach (float preActivation in model.preActivations)
                {
                    writer.Write((float)preActivation);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("[EXCEPTION] SavingWeights failed: " + ex.Message);
        }
    }


    public static mlpInstance LoadWeights(string path)
    {
        // Code to load the weights of the MLP from a file or PlayerPrefs
        try
        {
            using (BinaryReader reader = new BinaryReader(File.Open(path, FileMode.Open)))
            {
                // Load hyperparameters
                int numInputs = reader.ReadInt32();
                int numLayers = reader.ReadInt32();
                int numNodes = reader.ReadInt32();
                int numOutputs = reader.ReadInt32();

                // Create mlp instance
                mlpInstance model = new mlpInstance(numInputs, numOutputs, numLayers, numNodes);

                // Load weights
                for (int i = 0; i < model.numWeights; i++)
                {
                    model.weights[i] = reader.ReadSingle();
                }

                // Load biases
                for (int i = 0; i < model.totalNodes; i++)
                {
                    model.biases[i] = reader.ReadSingle();
                }

                // Load activations
                for (int i = 0; i < model.totalNodes; i++)
                {
                    model.activations[i] = reader.ReadSingle();
                }

                // Load preactivations IS THIS NEEDED?
                for (int i = 0; i < model.totalNodes; i++)
                {
                    model.preActivations[i] = reader.ReadSingle();
                }

                return model;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("[EXCEPTION] LoadWeights failed: " + ex.Message);
            return new mlpInstance();
        }
    }

    public static (float, float, float) getComponentDists(Vector3 distVec)
    {
        return ( distVec.x, distVec.y, distVec.z );
    }

    public static float cosineSimilarity(Vector3 a, Vector3 b)
    {
        float dotProduct = Vector3.Dot(a, b);
        float magnitudeA = a.magnitude;
        float magnitudeB = b.magnitude;
        if (magnitudeA == 0 || magnitudeB == 0)
            return 0; // Handle the case where one of the vectors is zero
        return dotProduct / (magnitudeA * magnitudeB);
    }

    public static float gaussianCurve(float height, float width, float x)
    {
        return (float)(height * Math.Pow(Math.E, -(Math.Pow(x, 2) / (2 * Math.Pow(width, 2)))));
    }

    private void OnDestroy()
    {
        if (model.weights.IsCreated) model.Dispose();
    }

}
    
