//using Aedifex.Input;
using Unity.Collections;
using UnityEngine;
using AI.Controller;
//using Candelum.Input;

namespace Agents.Input
{
    public class AIInputProvider : InputProvider, IControllerInputReceiver
    {
        [SerializeField] private bool debug = false;
        #region Input Callbacks
        private void OnMoveStarted(ref ControllerInput input)
        {
            if (debug) UnityEngine.Debug.Log($"OnMoveStarted: {input.movement}");
            FeedInput(new AgentInput("Movement",
                InputState.ActiveInitial,
                input.movement));
        }

        private void OnMovePerformed(ref ControllerInput input)
        {
            if (debug) UnityEngine.Debug.Log($"OnMovePerformed: {input.movement}");
            FeedInput(new AgentInput("Movement",
                InputState.Active,
                input.movement));
        }

        private void OnMoveCanceled()
        {
            if (debug) UnityEngine.Debug.Log($"OnMoveCanceled");
            FeedInput(new AgentInput("Movement",
                InputState.InactiveInitial,
                Vector2.zero));
        }

        private void OnDashStarted()
        {
            if (debug) UnityEngine.Debug.Log($"OnDashStarted");
            FeedInput(new AgentInput("Dash",
                InputState.ActiveInitial,
                Vector2.zero));
        }

        private void OnDashPerformed()
        {
            if (debug) UnityEngine.Debug.Log($"OnDashPerformed");
            FeedInput(new AgentInput("Dash",
                InputState.Active,
                Vector2.zero));
        }

        private void OnDashCanceled()
        {
            if (debug) UnityEngine.Debug.Log($"OnDashCanceled");
            FeedInput(new AgentInput("Dash",
                InputState.InactiveInitial,
                Vector2.zero));
        }
        #endregion

        #region Mediator


        public void InputControls(ref ControllerInput input, ref ControllerDelta delta)
        {
            if (debug) UnityEngine.Debug.Log($"Received input controls: \nInput: {input.movement}, {input.buttonA}, \nDelta: {delta.movementDelta}, {delta.buttonADelta}");
            
            if (delta.movementDelta == 0)
            { if (input.movement != Vector2.zero)
                { OnMovePerformed(ref input); }
            } else { if (delta.movementDelta != 0)
                { if (delta.movementDelta == 1)
                    { OnMoveStarted(ref input); }
                } if (delta.movementDelta == -1)
                    { OnMoveCanceled(); }
            } 

            if (delta.buttonADelta != 0)
            { if (delta.buttonADelta == 1)
                { OnDashStarted(); }
              if (delta.buttonADelta == -1)
                { OnDashCanceled(); }
            } 

            // if (delta.buttonBDelta != 0)
            // { if (delta.buttonBDelta == 1)
            //     { OnDashStarted(); }
            //   if (delta.buttonBDelta == -1)
            //     { OnDashCanceled(); }
            // }
        }

        #endregion
    }
}