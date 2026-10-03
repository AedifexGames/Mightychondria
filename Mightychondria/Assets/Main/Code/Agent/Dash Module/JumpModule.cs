using Agents.Input;
using Physics;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Codice.Client.Commands.WkTree.WorkspaceTreeNode;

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
                else if (input.State == InputState.InactiveInitial && Time.time - _dashTimeCache > jumpMinCharge) 
                {
                    float charge = Mathf.Min(Time.time - _dashTimeCache, jumpMaxCharge);
                    float percent = (charge - jumpMinCharge) / (jumpMaxCharge - jumpMinCharge);
                    float force = percent * (jumpForceMax - jumpForceMin) + jumpForceMin;
                    float time = percent * (jumpTimeMax - jumpTimeMin) + jumpTimeMin;
                    //Add our dash force
                    rb.AddForce("Jump",
                        Quaternion.Euler(transform.rotation.eulerAngles.x, transform.rotation.eulerAngles.y, 0f) * Vector3.forward * force,
                        time);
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

        #endregion
    }
}