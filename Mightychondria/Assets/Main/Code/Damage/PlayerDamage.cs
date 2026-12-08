using Agents;
using Physics;
using UnityEngine;

[RequireComponent(typeof(RigidbodyManager))]
public class PlayerDamage : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        if (collision?.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            // Avoid friendly fire
            if (collision?.gameObject.GetComponent<Core>().GetCellNumber() == GetComponent<Core>().GetCellNumber()) return;
            
            bool otherIsJumping = collision.gameObject.GetComponent<RigidbodyManager>().HasForce("Jump");
            bool selfIsJumping = GetComponent<RigidbodyManager>().HasForce("Jump");
            if (selfIsJumping && !otherIsJumping)
            {
                collision.gameObject.SetActive(false);
                GameManager.instance.OnPlayerKilled(collision.gameObject.GetComponent<Core>().GetCellNumber(), GetComponent<Core>().GetCellNumber());
            }
        }
    }
}
