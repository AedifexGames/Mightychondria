using System;
using System.Collections;
using System.Collections.Generic;
using Agents.Input;
using UnityEngine;

namespace Agents
{
    public abstract class BaseModule : CoreDependent
    {
        #region Variables
        /// <summary>
        /// List of acceptable input IDs.
        /// </summary>
        [SerializeField] protected List<string> keys = new List<string>();
        /// <summary>
        /// Our parent Core.
        /// </summary>
        private Core _core;
        /// <summary>
        /// Our parent Core (get only).
        /// </summary>
        protected Core MyCore => _core;

        #endregion

        #region Functions
        private void Awake()
        {
            //Get our Core and assign ourselves to it
            _core = GetComponent<Core>();
            _core.InitializeModule(this);
            //Run local initialization
            InitializeModule();
        }
        /// <summary>
        /// Runs the module when given a certain input.
        /// </summary>
        /// <param name="input">The given input.</param>
        public abstract void Execute(AgentInput input);
        /// <summary>
        /// Called when the module is initialized.
        /// </summary>
        protected abstract void InitializeModule();
        /// <summary>
        /// Used to control the module's update loop.
        /// </summary>
        /// <returns></returns>
        protected abstract IEnumerator UpdateModule();
        #endregion
    }
}