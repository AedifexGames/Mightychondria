//using System.Collections;
//using System.Collections.Generic;
//using UnityEngine;
//using UnityEngine.InputSystem;

//namespace Agents.Input
//{
//    public class AIInputProvider : InputProvider
//    {
//        #region Variables
//        /// <summary>
//        /// Our player controls input actions object.
//        /// </summary>
//        private InputActionMap _gameplayActionMap;
//        private PlayerInput _playerInput;
//        private float _dashTimeCache;
//        #endregion

//        #region Functions

//        #region Event Functions
//        private void Awake()
//        {
//            InitializeInput();
//        }
//        private void OnEnable()
//        {
//            Subscribe();
//        }
//        private void OnDisable()
//        {
//            Unsubscribe();
//        }
//        #endregion

//        /// <summary>
//        /// Initialize our input provider with the player controls.
//        /// </summary>
//        private void InitializeInput()
//        {
//            _playerInput = GetComponent<PlayerInput>();
//            _gameplayActionMap = _playerInput.actions.FindActionMap("Gameplay");
//        }

//        private void Subscribe()
//        {
//            if (_gameplayActionMap == null) return;

//            //Movement
//            InputAction moveAction = _gameplayActionMap.FindAction("Move");
//            InputAction dashAction = _gameplayActionMap.FindAction("Dash");
//            if (moveAction != null)
//            {
//                moveAction.started += OnMoveStarted;
//                moveAction.performed += OnMovePerformed;
//                moveAction.canceled += OnMoveCanceled;
//                dashAction.started += OnDashStarted;
//                dashAction.performed += OnDashPerformed;
//                dashAction.canceled += OnDashCanceled;
//            }
//        }

//        private void Unsubscribe()
//        {
//            if (_gameplayActionMap == null) return;

//            InputAction moveAction = _gameplayActionMap.FindAction("Move");
//            InputAction dashAction = _gameplayActionMap.FindAction("Dash");
//            if (moveAction != null)
//            {
//                moveAction.started -= OnMoveStarted;
//                moveAction.performed -= OnMovePerformed;
//                moveAction.canceled -= OnMoveCanceled;
//                dashAction.started -= OnDashStarted;
//                dashAction.performed -= OnDashPerformed;
//                dashAction.canceled -= OnDashCanceled;
//            }
//        }
//        #endregion

//        #region Input Callbacks
//        private void OnMoveStarted(InputAction.CallbackContext context)
//        {
//            FeedInput(new AgentInput("Movement",
//                InputState.ActiveInitial,
//                context.ReadValue<Vector2>()));
//        }

//        private void OnMovePerformed(InputAction.CallbackContext context)
//        {
//            FeedInput(new AgentInput("Movement",
//                InputState.Active,
//                context.ReadValue<Vector2>()));
//        }

//        private void OnMoveCanceled(InputAction.CallbackContext context)
//        {
//            FeedInput(new AgentInput("Movement",
//                InputState.InactiveInitial,
//                Vector2.zero));
//        }

//        private void OnDashStarted(InputAction.CallbackContext context)
//        {
//            FeedInput(new AgentInput("Dash",
//                InputState.ActiveInitial,
//                Vector2.zero));
//            _dashTimeCache = Time.time;
//        }

//        private void OnDashPerformed(InputAction.CallbackContext context)
//        {
//            FeedInput(new AgentInput("Dash",
//                InputState.Active,
//                Vector2.zero));
//        }

//        private void OnDashCanceled(InputAction.CallbackContext context)
//        {
//            FeedInput(new AgentInput("Dash",
//                InputState.InactiveInitial,
//                Vector2.one * (Time.time - _dashTimeCache)));
//        }
//        #endregion
//    }
//}
//}