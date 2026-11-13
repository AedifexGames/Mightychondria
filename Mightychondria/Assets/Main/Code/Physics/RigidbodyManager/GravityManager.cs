using System;
using System.Collections;
using System.Collections.Generic;
using Agents.Listeners;
using UnityEngine;

namespace Physics
{
    [RequireComponent(typeof(RigidbodyManager))]
    [RequireComponent(typeof(GroundedListener))]
    public class GravityManager : MonoBehaviour
    {
        private RigidbodyManager _rb;
        private GroundedListener _groundedListener;
        [SerializeField] private float _maxGravity = 1f;
        [SerializeField] private float _gravityAcceleration = .1f;
        private float _currentFreeFallAcceleration;
        [SerializeField] private bool _inFreeFall;
        private float _freeFallTime;
        private void Start()
        {
            _rb = GetComponent<RigidbodyManager>();
            _groundedListener = GetComponent<GroundedListener>();
            _rb.AddForce("Gravity", new Vector3(0, -_maxGravity, 0), 0f);
        }

        private void FixedUpdate()
        {
            if (_groundedListener.Grounded())
            {
                _rb.SetForce("Gravity", Vector3.zero);
                return;
            }
            if (_rb.HasForce("Hop"))
            {
                if (_rb.GetForce("Hop").ApplyVelocity != Vector3.zero)
                {
                    _inFreeFall = false;
                    _rb.SetForce("Gravity", Vector3.zero);
                    return;
                }
            }
            if (_inFreeFall) return;
            _rb.SetForce("Gravity", Vector3.zero);
            StartCoroutine(FreeFall());
        }
        
        private IEnumerator FreeFall()
        {
            _inFreeFall = true;
            _freeFallTime = 0;
            _currentFreeFallAcceleration = 1f;
            while (!_groundedListener.Grounded() && _inFreeFall)
            {
                _freeFallTime += Time.fixedDeltaTime;
                _currentFreeFallAcceleration += _gravityAcceleration * Time.fixedDeltaTime;
                _rb.SetForce("Gravity", new Vector3(0, -_maxGravity * _currentFreeFallAcceleration, 0));
                yield return new WaitForFixedUpdate();
            }
            _inFreeFall = false;
        }
    }
}