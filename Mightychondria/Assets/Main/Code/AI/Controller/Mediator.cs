using Assets.Main.Code.AI.Controller;
using Unity.Collections;
using UnityEngine;

namespace Assets.Main.Code.AI.Controller
{
    public static class Mediator
    {
        public struct ControllerInput
        {
            public Vector2 movement;
            public bool buttonA;
            public bool buttonB;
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

        public static ControllerInput InterpretOutput(ref SubModel model)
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

        public static ControllerDelta CalculateDelta(ref ControllerInput previous, ref ControllerInput current)
        {
            return new ControllerDelta
            {
                movementDelta = current.movement - previous.movement,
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
    }
}