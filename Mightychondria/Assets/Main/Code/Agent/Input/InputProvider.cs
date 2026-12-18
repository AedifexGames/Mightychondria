using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Agents.Input
{
    public abstract class InputProvider : MonoBehaviour, IInputProvider
    {
        /// <summary>
        /// Cores that receive input from this provider.
        /// </summary>
        [SerializeField] protected List<Core> recipients = new List<Core>();

        public int cellNumber;
        public void SetCellNumber(int i)
        {
            cellNumber = i;
        }
        public int GetCellNumber()
        {
            return cellNumber;
        }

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

        public GameObject GetReceipient(int i)
        {
            if (i >= recipients.Count) return null;
            if (recipients[i] == null) return null;
            return recipients[i].gameObject;
        }

        public GameObject GetLastRecipient()
        {
            return recipients[^1].gameObject;
        }

        public virtual void AddReceipient(Core c)
        {
            recipients.Add(c);
        }

        public void RemoveNullReceipients()
        {
            recipients.RemoveAll(x => x == null);
        }
    }
}