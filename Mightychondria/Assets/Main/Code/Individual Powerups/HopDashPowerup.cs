using Agents.Modules;
using Physics;
using UnityEngine;

[RequireComponent(typeof(DashModule))]
public class HopDashPowerup : BasePowerup
{
    public float jumpForce = 11f;
    public float decay = 450f;
    private DashModule dashModule;
    private RigidbodyManager rb;
    private void Start()
    {
        dashModule = GetComponent<DashModule>();
        rb = GetComponent<RigidbodyManager>();
    }

    public override void ActivatePowerup()
    {
        Start();
        dashModule.onDash.AddListener(Hop);
    }

    public override void DeactivatePowerup()
    {
        dashModule.onDash.RemoveListener(Hop);
    }

    private void OnDisable()
    {
        DeactivatePowerup();
    }

    public void Hop()
    {
        rb.AddForce("Hop", Vector3.up * jumpForce, decay);
    }
}
