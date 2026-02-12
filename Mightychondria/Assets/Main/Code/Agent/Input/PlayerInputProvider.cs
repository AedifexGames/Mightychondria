using System;
using System.Collections;
using System.Collections.Generic;
//using Aedifex.Input;
using UnityEngine;
using UnityEngine.InputSystem;
//using Candelum.Input;

namespace Agents.Input
{
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerInputProvider : InputProvider
    {
        #region Variables
        /// <summary>
        /// Our player controls input actions object.
        /// </summary>
        private InputActionMap _gameplayActionMap;
        private PlayerInput _playerInput;
        #endregion

        #region Functions

        #region Event Functions
        private void Awake()
        {
            InitializeInput();
        }
        private void OnEnable()
        {
            Subscribe();
        }
        private void OnDisable()
        {
            Unsubscribe();
        }
        #endregion

        /// <summary>
        /// Initialize our input provider with the player controls.
        /// </summary>
        private void InitializeInput()
        {
            _playerInput = GetComponent<PlayerInput>();
            _gameplayActionMap = _playerInput.actions.FindActionMap("Gameplay");
        }

        private void Subscribe()
        {
            if (_gameplayActionMap == null) return;

            //Movement
            InputAction moveAction = _gameplayActionMap.FindAction("Move");
            if (moveAction != null)
            {
                moveAction.started += OnMoveStarted;
                moveAction.performed += OnMovePerformed;
                moveAction.canceled += OnMoveCanceled;
            }
        }

        private void Unsubscribe()
        {
            if (_gameplayActionMap == null) return;

            var moveAction = _gameplayActionMap.FindAction("Move");
            if (moveAction != null)
            {
                moveAction.started -= OnMoveStarted;
                moveAction.performed -= OnMovePerformed;
                moveAction.canceled -= OnMoveCanceled;
            }
        }
        #endregion

        #region Input Callbacks
        private void OnMoveStarted(InputAction.CallbackContext context)
        {
            FeedInput(new AgentInput("Movement",
                InputState.ActiveInitial,
                context.ReadValue<Vector2>()));
        }

        private void OnMovePerformed(InputAction.CallbackContext context)
        {
            FeedInput(new AgentInput("Movement",
                InputState.Active,
                context.ReadValue<Vector2>()));
        }

        private void OnMoveCanceled(InputAction.CallbackContext context)
        {
            FeedInput(new AgentInput("Movement",
                InputState.InactiveInitial,
                Vector2.zero));
        }
        #endregion
    }
}