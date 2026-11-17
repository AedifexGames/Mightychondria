using UnityEngine;
using Unity.Collections;
using System.Collections.Generic;

namespace AI.Controller
{
    public struct ControllerInput
    {
        public Vector2 movement;
        public bool buttonA;
        // public bool buttonB;
    }

    public struct ControllerDelta
    {
        public int movementDelta;
        public int buttonADelta;
        // public int buttonBDelta;
    }
    
    public static class Mediator
    {
        // public struct EmbeddingOutput
        // {
        //     public Vector3 lastEmbeddingVector;
        // }

        public static ControllerInput GetControllerInput(float[] modelOutput, string modelName)
        {
            switch (modelName)
            {
                case "actor":
                    ControllerInput controllerInput = new()
                    {
                        movement = new Vector2(
                                modelOutput[0], 
                                modelOutput[1]
                            ).normalized // direction
                            * ((modelOutput[2] > 0f) 
                                ? Mathf.Abs(modelOutput[2]) * 1f // magnitude times scalar
                                : 0f // negative means stop
                            ),
                        buttonA = false // modelOutput[3] > 0f, // positive means pressed, negative means not pressed
                        // buttonB = modelOutput[4] > 0f // positive means pressed, negative means not pressed
                    };
                    // UnityEngine.Debug.Log($"[INFO]: controller received ({controllerInput.movement.x}, {controllerInput.movement.y}), {controllerInput.buttonA}");
                    return controllerInput;
                default:
                    Debug.LogError("[ERROR] Unknown model name: " + modelName);
                    return new ControllerInput(); // Return a default value to satisfy the method's return type
            }
        }

        public static ControllerInput GetControllerInputVerbose(float dir1, float dir2, bool buttonAPress)
        {
            float dirMagnitude = Mathf.Sqrt(dir1 * dir1 + dir2 * dir2);
            ControllerInput controllerInput = new()
            {
                movement = new Vector2(
                        dir1, 
                        dir2
                    ).normalized // direction
                    * ((dirMagnitude < 1e-3f) 
                        ? 0f // negative means stop
                        : dirMagnitude * 1f // magnitude times scalar
                    ),
                buttonA = buttonAPress // modelOutput[3] > 0f, // positive means pressed, negative means not pressed
                // buttonB = modelOutput[4] > 0f // positive means pressed, negative means not pressed
            };
            UnityEngine.Debug.Log($"[INFO]: controller received ({controllerInput.movement.x}, {controllerInput.movement.y}), {controllerInput.buttonA}");
            return controllerInput;
        }

        public static ControllerDelta GetInputDelta(ref ControllerInput previous, ref ControllerInput current, bool debug = false)
        {
            ControllerDelta delta = new ControllerDelta
            {
                movementDelta = (previous.movement == Vector2.zero) == (current.movement == Vector2.zero)
                    ? 0
                    : previous.movement == Vector2.zero 
                        ? 1 
                        : -1,
                buttonADelta = (current.buttonA == previous.buttonA) 
                    ? 0 // no change
                    : previous.buttonA
                        ? -1 // newly released
                        : 1, // newly pressed
                // buttonBDelta = (current.buttonB == previous.buttonB) 
                //     ? 0 // no change
                //     : previous.buttonB
                //         ? -1 // newly released
                //         : 1 // newly pressed
            };
            if (debug) UnityEngine.Debug.Log($"Movement delta: {delta.movementDelta} from {previous.movement} to {current.movement} \nObserver: Vector2.zero = {Vector2.zero}, \nBool comparisons: {previous.movement == Vector2.zero}, {current.movement == Vector2.zero}, and {(previous.movement == Vector2.zero) == (current.movement == Vector2.zero)}");

            return delta;

        }
    }

    public interface IControllerInputReceiver
    {
        public abstract void InputControls(ref ControllerInput input, ref ControllerDelta delta);
    }
}