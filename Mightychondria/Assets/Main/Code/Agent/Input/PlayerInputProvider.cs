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
        public int playerIndex;

        public GameObject GetReceipient(int i) {
            if (i >= recipients.Count) return null;
            if (recipients[i] == null) return null;
            return recipients[i].gameObject; }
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
            playerIndex = _playerInput.playerIndex;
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

        public void AddReceipient(Core c)
        {
            recipients.Add(c);
            c.playerIndex = playerIndex;
        }
        public void AddReceipient(Core c, int i)
        {
            recipients.Add(c);
            c.playerIndex = i;
        }

        public void RemoveNullReceipients()
        {
            recipients.RemoveAll(x => x == null);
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