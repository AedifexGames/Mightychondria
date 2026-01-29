using UnityEngine;

public class CollectableManager : MonoBehaviour
{
    [SerializeField] LayerMask collectableMask;
    public int score;
    private void OnCollisionEnter(Collision collision)
    {
        if ((collectableMask.value & (1 << collision.gameObject.layer)) != 0)
        {
            score++;
            Destroy(collision.gameObject);
        }
    }
    private void OnTriggerEnter(Collider other)
    {
        if ((collectableMask.value & (1 << other.gameObject.layer)) != 0)
        {
            score++;
            Destroy(other.gameObject);
        }
    }
}
