using UnityEngine;
using Agents.Modules;
[RequireComponent(typeof(MovementModule))]
public class MoveSpeedPowerup : BasePowerup
{
    MovementModule movementModule;
    public float multiplier = 1.5f;
    private void Start()
    {
        movementModule = GetComponent<MovementModule>();
    }
    public override void ActivatePowerup()
    {
        Start();
        movementModule.SetMovementMultiplier(movementModule.GetMovementMultiplier() * multiplier);
    }

    public override void DeactivatePowerup()
    {
        movementModule.SetMovementMultiplier(movementModule.GetMovementMultiplier() / multiplier);
    }
}
