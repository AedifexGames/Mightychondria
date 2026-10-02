using Assets.Main.Code.AI.Controller;
using Unity.Collections;
using UnityEngine;

namespace Assets.Main.Code.AI.Observation
{
    public static class Mediator
    {
        public struct ControllerOutput
        {
            public Vector2 lastMovementOutput;
            public bool lastButtonAOutput;
            public bool lastButtonBOutput;
        }

        public struct ControllerDelta
        {
            public Vector2 movementDelta;
            public int buttonADelta;
            public int buttonBDelta;
        }

        // public struct EmbeddingOutput
        // {
        //     public Vector3 lastEmbeddingVector;
        // }

        public static ControllerOutput InterpretOutput(ref SubModel model)
        {
            NativeSlice<float> lastLayer = model.Output();
            switch (model.name)
            {
                case "SAC":
                    return new ControllerOutput
                    {
                        lastMovementOutput = new Vector2(
                                lastLayer[0], 
                                lastLayer[1]
                            ).normalized // direction
                            * ((lastLayer[2] > 0f) 
                                ? Mathf.Abs(lastLayer[2]) // magnitude
                                : 0f // negative means stop
                            ),
                        lastButtonAOutput = lastLayer[2] > 0f, // positive means pressed, negative means not pressed
                        lastButtonBOutput = lastLayer[3] > 0f // positive means pressed, negative means not pressed
                    };
                default:
                    Debug.LogError("[ERROR] Unknown model name: " + model.name);
                    return new ControllerOutput(); // Return a default value to satisfy the method's return type
            }
        }

        public static ControllerDelta CalculateDelta(ref ControllerOutput previous, ref ControllerOutput current)
        {
            return new ControllerDelta
            {
                movementDelta = current.lastMovementOutput - previous.lastMovementOutput,
                buttonADelta = (current.lastButtonAOutput == previous.lastButtonAOutput) 
                    ? 0 // no change
                    : (previous.lastButtonAOutput)
                        ? -1 // newly released
                        : 1, // newly pressed
                buttonBDelta = (current.lastButtonBOutput == previous.lastButtonBOutput) 
                    ? 0 // no change
                    : (previous.lastButtonBOutput)
                        ? -1 // newly released
                        : 1 // newly pressed
            };
        }
    }
}