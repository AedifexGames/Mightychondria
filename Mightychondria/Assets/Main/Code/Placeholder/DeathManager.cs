using UnityEngine;

// Edited to track killers
// No AI or Physics references, this assembly can't see them (AI references this one instead)
public class DeathManager : MonoBehaviour
{
    [SerializeField] LayerMask hazardMask;
    [SerializeField] Transform respawnPoint;
    [SerializeField] bool deferPlayerKillsToPlayerDamage = true;
    public bool eliminateOnDeath = true;
    public int score;
    public int kills;
    public int cellId = -1; // Set by GameManager when spawned
    public System.Func<bool> isAttacking; // Set by BigCharacter, true while the charged jump is active
    public bool IsDead { get; private set; }
    public DeathManager LastKiller { get; private set; }
    public event System.Action<DeathManager, DeathManager> OnDied; // victim, killer (null for hazards)

    private Rigidbody rb;
    private bool deferPlayerKills;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        deferPlayerKills = deferPlayerKillsToPlayerDamage && GetComponent("PlayerDamage") != null;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (IsDead) return;

        if ((hazardMask.value & (1 << collision.collider.gameObject.layer)) != 0)
        {
            Die(null);
            return;
        }

        // Jumped on another player
        if (deferPlayerKills) return;

        DeathManager other = collision.collider.GetComponentInParent<DeathManager>();
        if (other != null && other != this && !other.IsDead && IsAttacking() && !SameTeam(other))
        {
            other.Die(this);
        }
    }

    // Added by Brandon
    private void OnCollisionStay(Collision collision)
    {
        if (deferPlayerKills || IsDead || !IsAttacking()) return;
        DeathManager other = collision.collider.GetComponentInParent<DeathManager>();
        if (other != null && other != this && !other.IsDead && !SameTeam(other)) other.Die(this);
    }

    private bool SameTeam(DeathManager other)
    {
        return cellId >= 0 && other.cellId == cellId;
    }

    public bool IsAttacking()
    {
        return isAttacking != null && isAttacking();
    }

    // Called with BroadcastMessage by GameManager so neither assembly needs the other
    public void SetCellId(int id)
    {
        cellId = id;
    }

    public void Die(DeathManager killer)
    {
        if (IsDead) return;

        score++;
        LastKiller = killer;
        if (killer != null && killer != this) killer.kills++;
        
        OnDied?.Invoke(this, killer);

        if (eliminateOnDeath)
        {
            IsDead = true;
            gameObject.SetActive(false); // SACAgent still saves the final sample next frame
        }
        else if (respawnPoint != null)
        {
            transform.position = respawnPoint.position;
            if (rb != null) {rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;}
            // LevelResetter.instance.ResetLevel();
        }
    }

    public void Revive()
    {
        IsDead = false;
    }
}

// public class DeathManager : MonoBehaviour
// {
//     [SerializeField] LayerMask hazardMask;
//     [SerializeField] Transform respawnPoint;
//     public int score;
//     private void OnCollisionEnter(Collision collision)
//     {
//         if ((hazardMask.value & (1 << collision.collider.gameObject.layer)) != 0)
//         {
//             score++;
//             transform.position = respawnPoint.position;
//             // LevelResetter.instance.ResetLevel();
//         }
//     }
// }
