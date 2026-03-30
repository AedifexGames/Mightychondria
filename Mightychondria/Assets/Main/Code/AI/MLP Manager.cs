using UnityEngine;

public class MLPManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private int increment = 0;
    [SerializeField] private int interval = 10; // Run every 10 frames
    void Start()
    {
        // Check if training or running inference
        // Check if weights can be loaded or new MLP needs to be made
    }

    // Update is called once per frame
    void Update()
    {
        // Either ever X frames or every X miliseconds
        if (increment % interval != 0) { return; } 
        increment++;

        // GetInput()

        // ForwardPass()

        //


    }

    void SaveWeights()
    {
        // Code to save the weights of the MLP to a file or PlayerPrefs
    }

    void LoadWeights()
    {
        // Code to load the weights of the MLP from a file or PlayerPrefs
    }
}
