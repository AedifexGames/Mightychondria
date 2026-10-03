//using Aedifex.Input;
using Unity.Collections;
using UnityEngine;
using AI.Controller;
//using Candelum.Input;

namespace Agents.Input
{
    public class AIInputProvider : InputProvider, IControllerInputReceiver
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