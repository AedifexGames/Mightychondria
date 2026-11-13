using Agents.Modules;
using UnityEngine;

[RequireComponent(typeof(DashModule))]
public class HopDashPowerup : BasePowerup
{
    float jumpForce = .05f;
    private DashModule dashModule;
    private void Start()
    {
        dashModule = GetComponent<DashModule>();
    }

    public override void ActivatePowerup()
    {
        Start();
        dashModule.forwardVector = dashModule.forwardVector + (Vector3.up * jumpForce);
    }

    public override void DeactivatePowerup()
    {
        dashModule.forwardVector = dashModule.forwardVector - (Vector3.up * jumpForce);
    }
}
