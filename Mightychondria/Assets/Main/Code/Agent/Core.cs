using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Agents.Input;

namespace Agents
{
    public class Core : MonoBehaviour
    {
        #region Variables
        /// <summary>
        /// A list of all modules to pass input to.
        /// </summary>
        private readonly List<BaseModule> _modules = new List<BaseModule>();
        private int cellNumber;
        public bool playerControlled = false;
        public int GetCellNumber()
        {
            return cellNumber;
        }
        public void SetCellNumber(int cellNumber)
        {
            this.cellNumber = cellNumber;
        }
        #endregion
        
        #region Functions
        #region Behavior Management
        /// <summary>
        /// Adds the provided module to our list of modules.
        /// </summary>
        /// <param name="module">The module to add.</param>
        public void InitializeModule(BaseModule module)
        {
            //If we haven't added this module to our list already, then add it
            if(!_modules.Contains(module))
                _modules.Add(module);
        }
        #endregion
        
        #region Input Management
        /// <summary>
        /// Passes along provided input to all modules.
        /// </summary>
        /// <param name="input">The input to process.</param>
        public void ProcessInput(AgentInput input)
        {
            foreach (var module in _modules)
            {
                module.Execute(input);
            }
        }
        #endregion
        #endregion
    }
}