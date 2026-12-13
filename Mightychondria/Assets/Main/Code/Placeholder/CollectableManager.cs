using UnityEngine;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public class CollectableManager : MonoBehaviour
{
    [SerializeField] LayerMask collectableMask;
    [SerializeField] LayerMask powerupMask;
    public int score;
    public int powerups;
    public int splits; // Added by Brandon: for reward tracking

    // Added by Brandon: which powerups this player holds, oldest first (mirrors CellState's rolling limit)
    [Tooltip("Matches GameConfig.MaxPowerups.")]
    public int maxHeldPowerups = 3;
    private readonly List<string> heldPowerups = new();
    public IReadOnlyList<string> HeldPowerups => heldPowerups;
    public event System.Action<string> OnPowerupGained;

    private static readonly Regex cloneSuffix = new(@"\s*\(Clone\)", RegexOptions.Compiled);
    private static readonly Regex numberSuffix = new(@"\s*\(\d+\)\s*$", RegexOptions.Compiled);


    private void OnCollisionEnter(Collision collision)
    {
        if ((powerupMask.value & (1 << collision.collider.gameObject.layer)) != 0)
        {
            powerups++;
            GainPowerup(PowerupKey(collision.collider));
            return;
        }
        if ((collectableMask.value & (1 << collision.collider.gameObject.layer)) != 0)
        {
            score++;
            //collision.gameObject.SetActive(false);
        }
    }
    private void OnTriggerEnter(Collider other)
    {
        if ((powerupMask.value & (1 << other.gameObject.layer)) != 0)
        {
            powerups++;
            GainPowerup(PowerupKey(other));
            return;
        }
        if ((collectableMask.value & (1 << other.gameObject.layer)) != 0)
        {
            score++;
            //other.gameObject.SetActive(false);
        }
    }

    public void OnSplit()
    {
        splits++;
    }

    public void GainPowerup(string powerupId)
    {
        if (string.IsNullOrWhiteSpace(powerupId)) return;
        heldPowerups.Add(powerupId);
        while (heldPowerups.Count > Mathf.Max(1, maxHeldPowerups)) heldPowerups.RemoveAt(0); // Rolling removal like CellState.AddPowerup
        OnPowerupGained?.Invoke(powerupId);
    }

    public void RemovePowerup(string powerupId)
    {
        heldPowerups.Remove(powerupId);
    }

    public void ClearPowerups()
    {
        heldPowerups.Clear();
    }

    public static string PowerupKey(Collider collider)
    {
        if (collider == null) return "";
        GameObject source = collider.attachedRigidbody != null ? collider.attachedRigidbody.gameObject : collider.gameObject;
        string name = cloneSuffix.Replace(source.name, "");
        return numberSuffix.Replace(name, "").Trim();
    }
}
