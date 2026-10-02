//using Aedifex.Input;
using Assets.Main.Code.AI.Controller;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
// using  Assets.Main.Code.AI.Controller;
//using Candelum.Input;

namespace Agents.Input
{
    [RequireComponent(typeof(PlayerInput))]
    public class AIInputProvider : InputProvider
    {

        #region Input Callbacks
        private void OnMoveStarted(ref ControllerInput input)
        {
            FeedInput(new AgentInput("Movement",
                InputState.ActiveInitial,
                input.movement));
        }

        private void OnMovePerformed(ref ControllerInput input)
        {
            FeedInput(new AgentInput("Movement",
                InputState.Active,
                input.movement));
        }

        private void OnMoveCanceled()
        {
            FeedInput(new AgentInput("Movement",
                InputState.InactiveInitial,
                Vector2.zero));
        }

        private void OnDashStarted()
        {
            FeedInput(new AgentInput("Dash",
                InputState.ActiveInitial,
                Vector2.zero));
        }

        private void OnDashPerformed()
        {
            FeedInput(new AgentInput("Dash",
                InputState.Active,
                Vector2.zero));
        }

        private void OnDashCanceled()
        {
            FeedInput(new AgentInput("Dash",
                InputState.InactiveInitial,
                Vector2.zero));
        }
        #endregion

        #region Mediator
        
        public struct ControllerInput
        {
            public Vector2 movement;
            public bool buttonA;
            public bool buttonB;
        }

        public struct ControllerDelta
        {
            public int movementDelta;
            public int buttonADelta;
            public int buttonBDelta;
        }

        // public struct EmbeddingOutput
        // {
        //     public Vector3 lastEmbeddingVector;
        // }

        public static ControllerInput GetControllerInput(ref SubModel model)
        {
            NativeSlice<float> lastLayer = model.Output();
            switch (model.name)
            {
                case "SAC":
                    return new ControllerInput
                    {
                        movement = new Vector2(
                                lastLayer[0], 
                                lastLayer[1]
                            ).normalized // direction
                            * ((lastLayer[2] > 0f) 
                                ? Mathf.Abs(lastLayer[2]) // magnitude
                                : 0f // negative means stop
                            ),
                        buttonA = lastLayer[2] > 0f, // positive means pressed, negative means not pressed
                        buttonB = lastLayer[3] > 0f // positive means pressed, negative means not pressed
                    };
                default:
                    Debug.LogError("[ERROR] Unknown model name: " + model.name);
                    return new ControllerInput(); // Return a default value to satisfy the method's return type
            }
        }

        public static ControllerDelta GetInputDelta(ref ControllerInput previous, ref ControllerInput current)
        {
            return new ControllerDelta
            {
                movementDelta = (current.movement == Vector2.zero) == (previous.movement == Vector2.zero)
                    ? 0
                    : current.movement == Vector2.zero 
                        ? 1 
                        : -1,
                buttonADelta = (current.buttonA == previous.buttonA) 
                    ? 0 // no change
                    : previous.buttonA
                        ? -1 // newly released
                        : 1, // newly pressed
                buttonBDelta = (current.buttonB == previous.buttonB) 
                    ? 0 // no change
                    : previous.buttonB
                        ? -1 // newly released
                        : 1 // newly pressed
            };
        }

        public void InputControls(ref ControllerInput input, ref ControllerDelta delta)
        {
            // Example implementation for handling input controls
            if (delta.movementDelta == 0)
            { if (input.movement != Vector2.zero)
                { OnMovePerformed(ref input); }
            } else { if (delta.movementDelta != 0)
                { if (delta.movementDelta == 1)
                    { OnMoveStarted(ref input); }
                } if (delta.movementDelta == -1)
                    { OnMoveCanceled(); }
            } if (delta.buttonADelta != 0)
            { if (delta.buttonADelta == 1)
                { OnDashStarted(); }
              if (delta.buttonADelta == -1)
                { OnDashCanceled(); }
            } if (delta.buttonBDelta != 0)
            { if (delta.buttonBDelta == 1)
                { OnDashStarted(); }
              if (delta.buttonBDelta == -1)
                { OnDashCanceled(); }
            }
        }

        #endregion
    }
}