using Agents.Input;
using Physics;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using static Codice.Client.Commands.WkTree.WorkspaceTreeNode;

namespace Agents.Modules
{
    [RequireComponent(typeof(RigidbodyManager))]
    public class DashModule : BaseModule
    {
        #region Variables
        /// <summary>
        /// Our Rigidbody Manager to use to actually move the agent.
        /// </summary>
        protected RigidbodyManager rb;
        /// <summary>
        /// The power of the dash.
        /// </summary>
        [SerializeField] protected float dashForce = 1f;
        [SerializeField] protected float dashUpperThreshold = 0.5f;
        [SerializeField] protected float dashTime = 0.3f;
        [SerializeField] protected float dashCooldown = 1.5f;
        [SerializeField] protected bool dashReady = true;
        public Vector3 forwardVector = Vector3.zero;
        public UnityEvent onDash;

        private float _dashTimeCache;
        #endregion

        #region Functions
        public override void Execute(AgentInput input)
        {
            //If the input is acceptable
            if (keys.Contains(input.ID))
            {
                if (input.State == InputState.ActiveInitial)
                {
                    _dashTimeCache = Time.time;
                }
                else if (input.State == InputState.InactiveInitial && Time.time - _dashTimeCache < dashUpperThreshold && dashReady) 
                {
                    //Add our dash force
                    rb.AddForce("Dash",
                        //Quaternion.Euler(transform.rotation.eulerAngles.x, transform.rotation.eulerAngles.y, 0f) * forwardVector * dashForce,
                        transform.forward * dashForce,
                        dashTime);
                    onDash?.Invoke();
                    StartCoroutine(DashCooldown());
                }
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

        protected IEnumerator DashCooldown()
        {
            dashReady = false;
            yield return new WaitForSeconds(dashCooldown);
            dashReady = true;
        }
        #endregion
    }
}