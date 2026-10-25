using Physics;
using UnityEngine;

[RequireComponent(typeof(RigidbodyManager))]
public class OrientPlayer : MonoBehaviour
{
    RigidbodyManager manager;
    private void Start()
    {
        manager = GetComponent<RigidbodyManager>();
    }
    // Update is called once per frame
    void Update()
    {
        if (!manager.HasForce("WalkModule")) return;
        var velocity = manager.GetForce("WalkModule").ApplyVelocity;
        if (velocity.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.LookRotation(velocity.normalized);
        }
    }
}
