using System.Collections;
using System.Collections.Generic;
using Agents.Input;
using Physics;
using UnityEngine;

namespace Agents.Modules
{
    [RequireComponent(typeof(RigidbodyManager))]
    public class MovementModule : BaseModule
    {
        #region Variables
        /// <summary>
        /// Our Rigidbody Manager to use to actually move the agent.
        /// </summary>
        protected RigidbodyManager rb;
        /// <summary>
        /// The speed to move at.
        /// </summary>
        [SerializeField] protected float moveSpeed = 1f;
        /// <summary>
        /// Our stored input received from the Core.
        /// </summary>
        private Vector2 _moveInput;
        /// <summary>
        /// Multiply the movement by this number.
        /// </summary>
        protected float movementMultiplier = 1f;

        public float GetMovementMultiplier() => movementMultiplier;

        public void SetMovementMultiplier(float f)
        {
            movementMultiplier = f;
        }

        public float GetMoveSpeed() => moveSpeed;

        public void SetMoveSpeed(float f)
        {
            moveSpeed = f;
        }
        /// <summary>
        /// Our current movement input.
        /// </summary>
        /// <returns></returns>
        public Vector2 GetMoveInput() => _moveInput;
        #endregion

        #region Functions
        public override void Execute(AgentInput input)
        {
            //If the input is acceptable
            if (keys.Contains(input.ID))
            {
                if (input.State == InputState.ActiveInitial)
                {
                    _moveInput = input.Value;
                    StartCoroutine(UpdateModule());
                }
                else if (input.State == InputState.Active)
                {
                    _moveInput = input.Value;
                }
                else if (input.State == InputState.InactiveInitial) 
                { 
                    _moveInput = Vector2.zero;
                    StopCoroutine(UpdateModule());
                }
            }
        }
        protected override IEnumerator UpdateModule()
        {
            while (true)
            {
                //Set our horizontal velocity to our input multiplied by our movement speed
                rb.SetForce("WalkModule",
                    new Vector3(_moveInput.x, 0, _moveInput.y) * moveSpeed * movementMultiplier);
                yield return null;
            }
        }
        protected override void InitializeModule()
        {
            rb = GetComponent<RigidbodyManager>();
        }
        #endregion
    }
}