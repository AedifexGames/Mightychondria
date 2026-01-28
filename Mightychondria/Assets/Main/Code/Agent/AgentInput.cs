using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Agents.Input
{
    /// <summary>
    /// Input information to be interpreted by agent modules.
    /// </summary>
    [Serializable]
    public class AgentInput
    {
        /// <summary>
        /// The unique identifier or name of this input.
        /// </summary>
        public string ID;
        /// <summary>
        /// The activity state of this input.
        /// </summary>
        public InputState State;
        /// <summary>
        /// The numerical value associated with this input.
        /// </summary>
        public Vector2 Value;

        public AgentInput(string id, InputState state, Vector2 value)
        {
            ID = id;
            State = state;
            Value = value;
        }
    }
}