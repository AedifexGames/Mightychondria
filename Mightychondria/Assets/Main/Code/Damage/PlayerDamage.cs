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
                int victimCell = collision.gameObject.GetComponent<Core>().GetCellNumber();
                GameManager.instance.OnPlayerKilled(victimCell, GetComponent<Core>().GetCellNumber());

                for (int i = 0; i < collision.gameObject.GetComponent<PlayerSplit>().currentFood + 1; i++)
                {
                    GetComponent<PlayerSplit>().CollectFood();
                }

                if (collision.gameObject.GetComponent<Core>().playerControlled)
                {
                    GameManager.instance.SwapPlayer(victimCell);
                }
            }
        }
    }
}

//using Agents;
//using Physics;
//using UnityEngine;
//using AI.Controller;
//using AI.Observation.Entity_Tracking;

//[RequireComponent(typeof(RigidbodyManager))]
//public class PlayerDamage : MonoBehaviour
//{
//    [SerializeField] private string killForceName = "Jump";
//    [SerializeField] private string playerLayerName = "Player";

//    private Core core;
//    private RigidbodyManager forces;
//    private DeathManager death;
//    private int playerLayer = -1;

//    private void Awake()
//    {
//        core = GetComponent<Core>();
//        forces = GetComponent<RigidbodyManager>();
//        death = GetComponent<DeathManager>();
//        playerLayer = LayerMask.NameToLayer(playerLayerName);
//    }

//    private void OnCollisionEnter(Collision collision)
//    {
//        TryKill(collision);
//    }

//    private void TryKill(Collision collision)
//    {
//        if (collision == null || !isActiveAndEnabled || core == null) return;

//        // The collider can sit on a child of the other player, resolve the player that owns it
//        GameObject hit = collision.collider != null ? collision.collider.gameObject : collision.gameObject;
//        if (hit == null) return;
//        if (playerLayer >= 0 && hit.layer != playerLayer && collision.gameObject.layer != playerLayer) return;

//        Core otherCore = hit.GetComponentInParent<Core>();
//        if (otherCore == null || otherCore == core) return;

//        GameObject victim = otherCore.gameObject;
//        if (!victim.activeInHierarchy) return;

//        // Avoid friendly fire
//        int victimCell = otherCore.GetCellNumber();
//        int killerCell = core.GetCellNumber();
//        if (victimCell == killerCell) return;

//        RigidbodyManager otherForces = victim.GetComponent<RigidbodyManager>();
//        bool otherIsJumping = otherForces != null && otherForces.HasForce(killForceName);
//        bool selfIsJumping = forces != null && forces.HasForce(killForceName);
//        if (!selfIsJumping || otherIsJumping) return;

//        DeathManager victimDeath = victim.GetComponent<DeathManager>();
//        if (victimDeath != null && victimDeath.IsDead) return; // Already handled this frame

//        bool trainingMode = TrainingHost.Instance != null && TrainingHost.Instance.TrainingMode;
//        if (victimDeath != null)
//        {
//            // Credits the kill to this player's DeathManager and disables (or respawns) the victim
//            // BigCharacter reports DeathManager deaths to GameManager outside training mode
//            victimDeath.Die(death);
//            ReportToGameManager(victimCell, killerCell);
//        }
//        else
//        {
//            victim.SetActive(false);
//            ReportToGameManager(victimCell, killerCell);
//        }

//        for (int i = 0; i < collision.gameObject.GetComponent<PlayerSplit>().currentFood + 1; i++)
//        {
//            GetComponent<PlayerSplit>().CollectFood();
//        }

//        KillFeed.Report(victim, gameObject, victimCell, killerCell);
//    }

//    private static void ReportToGameManager(int victimCell, int killerCell)
//    {
//        if (GameManager.instance == null) return;
//        GameManager.instance.OnPlayerKilled(victimCell, killerCell); // GameManager ignores ids it doesn't track
//    }
//}
