// using UnityEngine;
// using AI.Calculation;
// using AI.Saving;
// using AI.Observation;
// using System.Collections.Generic;
// using Unity.Collections;

// namespace AI.Controller
// {
//     public class Controller : MonoBehaviour
//     {
//         [SerializeField] private int framesPerInference = 10;
//         private int frameCounter = 0;
//         [SerializeField] private ModelSpecAsset modelSpec;
//         private SubModel model;
//         private ReplayBuffer buffer;
//         IControllerInputReceiver inputReceiver;
//         [SerializeField] ControllerInput lastControllerInput;
//         float[] modelOutput;
//         [SerializeField] int rayCastRadius;
//         [SerializeField] int rayCastCount;
//         List<float> translatedState;
//         StateParameters stateParameters;
//         [SerializeField] bool training;

//         private void Awake()
//         {
//             // Initialize Model
//             // TODO: Add sophisticated model selection logic
//             model = new SubModel(modelSpec);
//             Initialization.GaussianInitialization(ref model, 0.1f);
            
//             // Initialize Buffer
//             buffer = new ReplayBuffer(1000);

//             // Get initial state
//             stateParameters = new StateParameters
//             {
//                 player = GetComponent<Rigidbody>(),
//                 radius = rayCastRadius,
//                 edgeCount = rayCastCount
//             };
//             State currentState = ObservationManager.GetState(stateParameters);
//             translatedState = ObservationManager.TranslateState(currentState);
//         }

//         private void Update()
//         {
//             if (frameCounter % framesPerInference != 0) {frameCounter++; return;} else {frameCounter = 0;}

//             // Run Inference
//             model.ForwardPass(ObservationManager.StateActionPair(translatedState, modelOutput));
//             modelOutput = model.Output().ToArray();

//             // Connect to Input Provider
//             // ? Do I need to use ref here?
//             ControllerInput input = Mediator.GetControllerInput(modelOutput, model.name);
//             ControllerDelta delta = Mediator.GetInputDelta(ref lastControllerInput, ref input);
//             inputReceiver.InputControls(ref input, ref delta);

//             // Get next state
//             State nextState = ObservationManager.GetState(stateParameters);
//             List<float> nextTranslatedState = ObservationManager.TranslateState(nextState);

//             // Save to Buffer
//             Sample sample = new Sample
//             {
//                 translatedState_t = translatedState,
//                 action_t = modelOutput,
//                 reward = 0f,
//                 translatedState_t_plus_1 = nextTranslatedState,
//                 done = ObservationManager.IsDone(nextState)
//             };
//             buffer.Add(sample);

//             // Cleanup for next iteration
//             translatedState = nextTranslatedState;

//             if (training)
//             {
                
//             }
//         }
//     }
// }