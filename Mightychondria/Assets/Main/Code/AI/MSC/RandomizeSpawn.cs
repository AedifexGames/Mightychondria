using UnityEngine;

public class RandomSpawnPosition : MonoBehaviour
{
    [SerializeField] private float minX = -10f;
    [SerializeField] private float maxX = 10f;
    [SerializeField] private float minZ = -4f;
    [SerializeField] private float maxZ = 8f;

    [SerializeField] private float yPosition = 1.4f;

    private void Awake()
    {

        transform.position = new Vector3(10f, yPosition, -8f);
    }

    private void Update()
    {

        if (transform.position.x < minX || transform.position.x > maxX || transform.position.z < minZ || transform.position.z > maxZ)
        {
            float randomX = Random.Range(minX, maxX);
            float randomZ = Random.Range(minZ, maxZ);

            transform.position = new Vector3(randomX, yPosition, randomZ);
        }
    }
}
