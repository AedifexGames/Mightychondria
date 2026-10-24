using Physics;
using UnityEngine;

[RequireComponent(typeof(RigidbodyManager))]
public class PlayerDamage : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        if (collision?.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            bool otherIsJumping = collision.gameObject.GetComponent<RigidbodyManager>().HasForce("Jump");
            bool selfIsJumping = GetComponent<RigidbodyManager>().HasForce("Jump");
            if (selfIsJumping && !otherIsJumping)
            {
                collision.gameObject.SetActive(false);
            }
        }
    }
}
