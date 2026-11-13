using System.Collections.Generic;
using UnityEngine;

public class PlayerPowerupManager : MonoBehaviour
{
    [SerializeField] LayerMask powerupMask;
    public List<PowerupSO> powerups = new List<PowerupSO>();

    private void OnCollisionEnter(Collision collision)
    {
        if ((powerupMask.value & (1 << collision.gameObject.layer)) != 0)
        {
            PowerupContainer pc = collision.gameObject.GetComponent<PowerupContainer>();
            if (pc != null)
            {
                var p = pc.powerup;
                AddPowerup(p);
            }
            collision.gameObject.SetActive(false);
        }
    }
    private void OnTriggerEnter(Collider other)
    {
        if ((powerupMask.value & (1 << other.gameObject.layer)) != 0)
        {
            PowerupContainer pc = other.gameObject.GetComponent<PowerupContainer>();
            if (pc != null)
            {
                var p = pc.powerup;
                AddPowerup(p);
            }
            other.gameObject.SetActive(false);
        }
    }

    void AddPowerup(PowerupSO p)
    {
        powerups.Add(p);
        BasePowerup bp = (BasePowerup)gameObject.AddComponent(p.powerupType);
        if (bp == null) return;
        bp.ActivatePowerup();
    }
}
