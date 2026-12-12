using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Physics
{
    [RequireComponent(typeof(Rigidbody))]
    public class RigidbodyManager : MonoBehaviour
    {
        private Rigidbody _rigidbody;
        public List<Force> Forces = new List<Force>();
        private Vector3 _minVelocity => _terminalVelocity * -1f;
        private Vector3 _maxVelocity => _terminalVelocity;
        [SerializeField] private Vector3 _terminalVelocity = new Vector3(10, 10, 10);
        
        public Force GetForce(string id)
        {
            Force f = Forces.Find(x => x.ID == id);
            if (f != null)
            {
                return f;
            }
            else
            {
                Debug.LogWarning("Force with ID " + id + " not found.");
            }

            return null;
        }

        public bool HasForce(string id)
        {
            return Forces.Find(x => x.ID == id) != null;
        }
        
        public void SetForce(string id, Vector3 applyVelocity)
        {
            Force f = Forces.Find(x => x.ID == id);
            if (f != null)
            {
                f.ApplyVelocity = applyVelocity;
            }
            else
            {
                Forces.Add(new Force(id, applyVelocity, 0));
            }
        }
        
        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            ApplyForces();
            UpdateForces();
        }

        private void ApplyForces()
        {
            _rigidbody.linearVelocity = new Vector3(0, _rigidbody.linearVelocity.y, 0);
            foreach (Force f in Forces)
            {
                _rigidbody.linearVelocity += f.ApplyVelocity;
            }
            _rigidbody.linearVelocity = new Vector3(
                Mathf.Clamp(_rigidbody.linearVelocity.x, _minVelocity.x, _maxVelocity.x),
                Mathf.Clamp(_rigidbody.linearVelocity.y, _minVelocity.y, _maxVelocity.y),
                Mathf.Clamp(_rigidbody.linearVelocity.z, _minVelocity.z, _maxVelocity.z));
            //Debug.Log("Linear velocity: " + _rigidbody.linearVelocity);
        }

        private void UpdateForces()
        {
            // Note: Could make forces buffer a class-level variable to avoid reallocating memory
            List<Force> toRemove = new List<Force>(); // Brandon - added force buffer
            foreach (Force f in Forces)
            {
                if (f.DecayRate == 0) continue;
                f.ApplyVelocity = Vector3.MoveTowards(f.ApplyVelocity, Vector3.zero, f.DecayRate * Time.fixedDeltaTime);
                // Debug.Log(f.ID + ": " + f.ApplyVelocity);
                if (f.ApplyVelocity.magnitude < .5f)
                {
                    // RemoveForce(f);
                    toRemove.Add(f); // Brandon - added force buffer
                }
            }

            foreach (Force f in toRemove) { RemoveForce(f); } // Brandon - added force buffer
        }

        public void RemoveForce(Force f)
        {
            if (!Forces.Contains(f))
            {
                return;
            }

            int index = Forces.IndexOf(f);
            Forces.RemoveAt(index);
            Forces.RemoveAll(item => item == null);
        }

        public void AddForce(string id, Vector3 force, float decay)
        {
            Forces.Add(new Force(id, force, decay));
        }
    }

    [System.Serializable]
    public class Force
    {
        public Vector3 ApplyVelocity;
        public float DecayRate;
        public string ID;

        public Force(string id, Vector3 applyVelocity, float decayRate)
        {
            ID = id;
            ApplyVelocity = applyVelocity;
            DecayRate = decayRate;
        }
    }
}