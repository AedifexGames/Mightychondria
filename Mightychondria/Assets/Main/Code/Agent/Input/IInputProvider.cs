using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Agents.Input
{
    public interface IInputProvider
    {
        /// <summary>
        /// Send the specified input to our recipients.
        /// </summary>
        /// <param name="input">The given input.</param>
        void FeedInput(AgentInput input);
    }
}