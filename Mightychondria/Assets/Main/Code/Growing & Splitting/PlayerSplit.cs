using Agents;
using UnityEngine;

public class PlayerSplit : MonoBehaviour
{
    [SerializeField] LayerMask foodMask;
    public int currentFood;
    [SerializeField] private Vector3 baseSize = Vector3.one;
    [SerializeField] private Vector3 maxSize;
    private Vector3 currentSize;
    [SerializeField] private int maxFood = 5;
    [SerializeField] private int foodNeededToSplit = 4;

    private void Start()
    {
        currentSize = baseSize;
        UpdateModelSize();
    }

    private void CollectFood()
    {
        currentFood++;
        UpdateModelSize();
        TrySplit();
    }

    private void UpdateModelSize()
    {
        float step = (float)currentFood / (float)maxFood;
        Vector3 dif = maxSize - baseSize;
        Vector3 newSize = baseSize + (step * dif);
        newSize = Vector3.Min(newSize, maxSize);
        transform.localScale = newSize;
    }

    public void TrySplit()
    {
        if (currentFood >= foodNeededToSplit)
        {
            Split();
        }
    }

    private void Split()
    {
        currentFood = 0;
        UpdateModelSize();
        GameManager.instance.OnPlayerSplit(GetComponent<Core>().GetCellNumber(), transform);
    }
    
    private void OnCollisionEnter(Collision collision)
    {
        if ((foodMask.value & (1 << collision.gameObject.layer)) != 0)
        {
            CollectFood();
            collision.gameObject.SetActive(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if ((foodMask.value & (1 << other.gameObject.layer)) != 0)
        {
            CollectFood();
            other.gameObject.SetActive(false);
        }
    }
}
