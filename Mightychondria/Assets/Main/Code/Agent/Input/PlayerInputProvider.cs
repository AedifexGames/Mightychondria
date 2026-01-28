using System;
using System.Collections;
using System.Collections.Generic;
//using Aedifex.Input;
using UnityEngine;
//using Candelum.Input;

namespace Agents.Input
{
    public class PlayerInputProvider : InputProvider
    {
        #region Variables
        /// <summary>
        /// Our player controls input actions object.
        /// </summary>
        private GameplayInputActions _controls;
        #endregion

        #region Functions

        #region Event Functions
        private void Awake()
        {
            InitializeInput();
        }
        private void OnEnable()
        {
            _controls.Enable();
        }
        private void OnDisable()
        {
            _controls.Disable();
        }
        #endregion
        
        /// <summary>
        /// Initialize our input provider with the player controls.
        /// </summary>
        private void InitializeInput()
        {
            //Create and enable our controls object
            _controls = new GameplayInputActions();
            _controls.Enable();
            //Add triggers to FeedInput when inputs are sent
            //Movement (Vector 2) Input
            _controls.Gameplay.Move.started += _ => FeedInput(
                new AgentInput("Movement",
                    InputState.ActiveInitial,
                    _.ReadValue<Vector2>()));
            _controls.Gameplay.Move.performed += _ => FeedInput(
                new AgentInput("Movement",
                    InputState.Active,
                    _.ReadValue<Vector2>()));
            _controls.Gameplay.Move.canceled += _ => FeedInput(
                new AgentInput("Movement",
                    InputState.InactiveInitial,
                    Vector2.zero)); //_.ReadValue<Vector2>()));

            //Jump Button Input
            //_controls.Agent.Jump.started += _ => FeedInput(
            //    new AgentInput("Jump",
            //        InputState.ActiveInitial,
            //        _.ReadValue<float>()));
            //_controls.Agent.Jump.performed += _ => FeedInput(
            //    new AgentInput("Jump",
            //        InputState.Active,
            //        _.ReadValue<float>()));
            //_controls.Agent.Jump.canceled += _ => FeedInput(
            //    new AgentInput("Jump",
            //        InputState.InactiveInitial,
            //        _.ReadValue<float>()));
        }
        #endregion
    }
}