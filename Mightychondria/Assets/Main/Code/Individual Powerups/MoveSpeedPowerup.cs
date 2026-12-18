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
        movementModule.SetMoveSpeed(movementModule.GetMoveSpeed() * multiplier);
    }

    public override void DeactivatePowerup()
    {
        movementModule.SetMoveSpeed(movementModule.GetMoveSpeed() / multiplier);
    }
}
