using UnityEngine;

public class DeathManager : MonoBehaviour
{
    [SerializeField] LayerMask hazardMask;
    [SerializeField] Transform respawnPoint;
    public int score;
    private void OnCollisionEnter(Collision collision)
    {
        if ((hazardMask.value & (1 << collision.collider.gameObject.layer)) != 0)
        {
            score++;
            transform.position = respawnPoint.position;
            // LevelResetter.instance.ResetLevel();
        }
    }
}
