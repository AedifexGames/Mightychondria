using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Agents.Input
{
    public abstract class InputProviderAsset : ScriptableObject, IInputProvider
    {
        /// <summary>
        /// Cores that receive input from this provider.
        /// </summary>
        [SerializeField] protected List<Core> recipients = new List<Core>();

        /// <summary>
        /// Send the specified input to our recipients.
        /// </summary>
        /// <param name="input">The given input.</param>
        public void FeedInput(AgentInput input)
        {
            foreach (var core in recipients)
            {
                core.ProcessInput(input);
            }
        }
    }
}