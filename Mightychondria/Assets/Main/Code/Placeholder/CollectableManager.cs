using UnityEngine;

public class CollectableManager : MonoBehaviour
{
    [SerializeField] LayerMask collectableMask;
    [SerializeField] LayerMask powerupMask;
    public int score;
    public int powerups;
    private void OnCollisionEnter(Collision collision)
    {
        if ((powerupMask.value & (1 << collision.gameObject.layer)) != 0)
        {
            powerups++;
            return;
        }
        if ((collectableMask.value & (1 << collision.gameObject.layer)) != 0)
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
            return;
        }
        if ((collectableMask.value & (1 << other.gameObject.layer)) != 0)
        {
            score++;
            //other.gameObject.SetActive(false);
        }
    }
}
