using Agents.Input;
using Physics;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Agents.Modules
{
    [RequireComponent(typeof(RigidbodyManager))]
    public class JumpModule : BaseModule
    {
        #region Variables
        /// <summary>
        /// Our Rigidbody Manager to use to actually move the agent.
        /// </summary>
        protected RigidbodyManager rb;

        [SerializeField] protected float jumpForceMin = 1f;
        [SerializeField] protected float jumpForceMax = 1f;

        [SerializeField] protected float jumpMinCharge = 0.5f;
        [SerializeField] protected float jumpMaxCharge = 2f;

        [SerializeField] protected float jumpTimeMin = 0.4f;
        [SerializeField] protected float jumpTimeMax = 1f;
        private float _dashTimeCache;

        [SerializeField] private GameObject maxIndicator;
        [SerializeField] private GameObject minIndicator;

        public Vector3 forwardVector = Vector3.forward;
        private bool _jumpCharging = false;
        public bool IsCharging() { return _jumpCharging; }
        public UnityEvent onChargeBegin;
        public UnityEvent onChargeEnd;
        #endregion

        #region Functions
        public override void Execute(AgentInput input)
        {
            //If the input is acceptable
            if (keys.Contains(input.ID))
            {
                if (input.State == InputState.ActiveInitial)
                {
                    BeginCharge();
                }
                if (input.State == InputState.InactiveInitial) 
                {
                    EndCharge();
                    if (Time.time - _dashTimeCache > jumpMinCharge)
                    {
                        float charge = Mathf.Min(Time.time - _dashTimeCache, jumpMaxCharge);
                        float percent = charge / jumpMaxCharge;
                        float force = percent * (jumpForceMax - jumpForceMin) + jumpForceMin;
                        float time = percent * (jumpTimeMax - jumpTimeMin) + jumpTimeMin;
                        //Add our dash force
                        rb.AddForce("Jump",
                            Quaternion.Euler(transform.rotation.eulerAngles.x, transform.rotation.eulerAngles.y, 0f) * forwardVector * force,
                            time);
                    }
                }
            }
        }

        void BeginCharge()
        {
            _dashTimeCache = Time.time;
            _jumpCharging = true;
            StartCoroutine(DisplayIndicator());
            onChargeBegin.Invoke();
        }

        void EndCharge()
        {
            _jumpCharging = false;
            StopAllCoroutines();
            onChargeEnd.Invoke();
        }

        protected IEnumerator DisplayIndicator()
        {
            yield return new WaitForSeconds(jumpMinCharge);
            if (_jumpCharging)
            {
                var obj = GameObject.Instantiate(minIndicator);
                obj.transform.position = transform.position;
                //obj.transform.parent = transform;
            }
            yield return new WaitForSeconds(jumpMaxCharge - jumpMinCharge);
            if (_jumpCharging)
            {
                var obj = GameObject.Instantiate(maxIndicator);
                obj.transform.position = transform.position;
                //obj.transform.parent = transform;
            }
        }
        protected override IEnumerator UpdateModule()
        {
            yield return null;
        }
        protected override void InitializeModule()
        {
            rb = GetComponent<RigidbodyManager>();
        }

        #endregion
    }
}