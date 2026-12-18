using Agents;
using System.Collections.Generic;
using UnityEngine;

public class PlayerPowerupManager : MonoBehaviour
{
    [SerializeField] LayerMask powerupMask;
    public List<PowerupSO> powerups = new List<PowerupSO>();
    int cellNum = 0;
    public GameObject powerupIndicator;

    private void Start()
    {
        cellNum = gameObject.GetComponent<Core>().GetCellNumber();
        foreach (var p in GameManager.instance.CellStates[cellNum].GetPowerups())
        {
            powerups.Add(p);
            BasePowerup bp = (BasePowerup)gameObject.AddComponent(p.powerupType);
            if (bp == null) return;
            bp.ActivatePowerup();
        }
        DisplayPowerupIndicator();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if ((powerupMask.value & (1 << collision.gameObject.layer)) != 0)
        {
            PowerupContainer pc = collision.gameObject.GetComponent<PowerupContainer>();
            if (pc != null)
            {
                PowerupSO p = (pc.powerup == null) ? GetRandomPowerup() : pc.powerup;
                AddPowerup(p);
                DisplayPowerupIndicator();
            }
            collision.gameObject.SetActive(false);
        }
    }

    public PowerupSO GetRandomPowerup()
    {
        bool possible = false;
        foreach (var i in GameManager.instance.possiblePowerups) {
            if (!powerups.Contains(i)) possible = true;
        }
        if (!possible) return null;

        PowerupSO p = GameManager.instance.possiblePowerups[Random.Range(0, GameManager.instance.possiblePowerups.Count)];
        if (p == null) return null;
        if (powerups.Contains(p)) return GetRandomPowerup();
        return p;
    }

    private void OnTriggerEnter(Collider other)
    {
        if ((powerupMask.value & (1 << other.gameObject.layer)) != 0)
        {
            PowerupContainer pc = other.gameObject.GetComponent<PowerupContainer>();
            if (pc != null)
            {
                PowerupSO p = (pc.powerup == null) ? GetRandomPowerup() : pc.powerup;
                AddPowerup(p);
                DisplayPowerupIndicator();
            }
            other.gameObject.SetActive(false);
        }
    }

    void AddPowerup(PowerupSO p)
    {
        if (p == null) return;
        powerups.Add(p);
        BasePowerup bp = (BasePowerup)gameObject.AddComponent(p.powerupType);
        if (bp == null) return;
        bp.ActivatePowerup();
        GameManager.instance.CellGainPowerup(cellNum, p);
    }

    void DisplayPowerupIndicator()
    {
        GameObject obj = Instantiate(powerupIndicator);
        //obj.transform.parent = transform;
        obj.transform.position = transform.position;
        obj.GetComponent<PowerupIndicator>().Initialize(cellNum);

    }
}
