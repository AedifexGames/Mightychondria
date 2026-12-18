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

        public override void AddReceipient(Core c)
        {
            base.AddReceipient(c);
            c.playerControlled = true;
        }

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
            InputAction dashAction = _gameplayActionMap.FindAction("Dash");
            if (moveAction != null)
            {
                moveAction.started += OnMoveStarted;
                moveAction.performed += OnMovePerformed;
                moveAction.canceled += OnMoveCanceled;
                dashAction.started += OnDashStarted;
                dashAction.canceled += OnDashCanceled;
            }
        }

        private void Unsubscribe()
        {
            if (_gameplayActionMap == null) return;

            InputAction moveAction = _gameplayActionMap.FindAction("Move");
            InputAction dashAction = _gameplayActionMap.FindAction("Dash");
            if (moveAction != null)
            {
                moveAction.started -= OnMoveStarted;
                moveAction.performed -= OnMovePerformed;
                moveAction.canceled -= OnMoveCanceled;
                dashAction.started -= OnDashStarted;
                dashAction.canceled -= OnDashCanceled;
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

        private void OnDashStarted(InputAction.CallbackContext context)
        {
            FeedInput(new AgentInput("Dash",
                InputState.ActiveInitial,
                Vector2.zero));
        }

        private void OnDashPerformed(InputAction.CallbackContext context)
        {
            FeedInput(new AgentInput("Dash",
                InputState.Active,
                Vector2.zero));
        }

        private void OnDashCanceled(InputAction.CallbackContext context)
        {
            FeedInput(new AgentInput("Dash",
                InputState.InactiveInitial,
                Vector2.zero));
        }
        #endregion
    }
}