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
            //collision.gameObject.SetActive(false);
        }
    }
    private void OnTriggerEnter(Collider other)
    {
        if ((collectableMask.value & (1 << other.gameObject.layer)) != 0)
        {
            score++;
            //other.gameObject.SetActive(false);
        }
    }
}
