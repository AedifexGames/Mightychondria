using UnityEngine;
using AI.Calculation;
using AI.Saving;
using AI.Observation;
using System.Collections.Generic;
using Unity.Collections;

namespace AI.Controller
{
    public class Controller : MonoBehaviour
    {
        [SerializeField] private int framesPerInference = 10;
        private int frameCounter = 0;
        // TODO: Add sophisticated model selection logic
        [SerializeField] private ModelSpecAsset modelSpec;
        private SubModel model;
        private ReplayBuffer buffer;
        IControllerInputReceiver inputReceiver;
        ControllerInput lastControllerInput;
        float[] modelOutput;
        List<float> translatedState;
        StateParameters stateParameters;

        private void Awake()
        {
            // Initialize Model
            model = new SubModel(modelSpec);
            Initialization.GaussianInitialization(ref model, 0.1f);

            // TODO: Initialize Input Provider
            // ! Important

            
            // Initialize Buffer
            buffer = new ReplayBuffer(1000);

            // Get initial state
            stateParameters = new StateParameters
            {
                player = GetComponent<Rigidbody>(),
                radius = 10,
                edgeCount = 16 // TODO: Don't hardcode these
            };
            State currentState = ObservationManager.GetState(stateParameters);
            translatedState = ObservationManager.TranslateState(currentState);
        }

        private void Update()
        {
            if (frameCounter % framesPerInference != 0) {frameCounter++; return;} else {frameCounter = 0;}

            // Run Inference
            model.ForwardPass(ObservationManager.StateActionPair(translatedState, modelOutput));
            modelOutput = model.Output().ToArray();

            // Connect to Input Provider
            // ? Do I need to use ref here?
            ControllerInput input = Mediator.GetControllerInput(modelOutput, model.name);
            ControllerDelta delta = Mediator.GetInputDelta(ref lastControllerInput, ref input);
            inputReceiver.InputControls(ref input, ref delta);

            // Get next state
            State nextState = ObservationManager.GetState(stateParameters);
            List<float> nextTranslatedState = ObservationManager.TranslateState(nextState);

            // Save to Buffer
            Sample sample = new Sample
            {
                translatedState_t = translatedState,
                action_t = modelOutput,
                reward = Reward.CalculateReward(translatedState, modelOutput),
                translatedState_t_plus_1 = nextTranslatedState
            };
            buffer.Add(sample);

            // Cleanup for next iteration
            translatedState = nextTranslatedState;

            // TODO: Check for training
        }
    }
}