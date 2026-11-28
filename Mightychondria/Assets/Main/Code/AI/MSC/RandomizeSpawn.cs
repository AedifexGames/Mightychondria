using UnityEngine;

public class RandomSpawnPosition : MonoBehaviour
{
    [Header("Spawn area")]
    [SerializeField] private float minX = -10f;
    [SerializeField] private float maxX = 10f;
    [SerializeField] private float minZ = -4f;
    [SerializeField] private float maxZ = 8f;

    [Header("Placement")]
    [Tooltip("Off: fixed height (old behaviour). On: drop onto whatever surface is below, so coins can land on top of obstacles.")]
    [SerializeField] private bool placeOnSurfaces = false;
    [SerializeField] private float yPosition = 1.4f;          // used when placeOnSurfaces is off
    [SerializeField] private float hoverHeight = 0.6f;        // height above the surface when placeOnSurfaces is on
    [SerializeField] private float rayStartHeight = 50f;

    [Header("Overlap check")]
    [Tooltip("Layers the goal must not overlap (obstacles, walls, hazards).")]
    [SerializeField] private LayerMask blockingLayers;
    [Tooltip("Layers it is allowed to land on (placeOnSurfaces only).")]
    [SerializeField] private LayerMask surfaceLayers;
    [Tooltip("Layers that make a landing spot invalid (e.g. Hazard).")]
    [SerializeField] private LayerMask forbiddenSurfaceLayers;
    [SerializeField] private float clearance = 0.5f;          // free radius required around the goal
    [SerializeField] private int maxAttempts = 30;

    private Vector3 lastValid;
    private bool hasValid;

    private void Awake()
    {
        transform.position = new Vector3(10f, yPosition, -8f); // outside the area -> respawns on first Update
    }

    private void Update()
    {
        Vector3 p = transform.position;
        if (p.x < minX || p.x > maxX || p.z < minZ || p.z > maxZ)
            Respawn();
    }

    public void Respawn()
    {
        for (int i = 0; i < maxAttempts; i++)
        {
            if (TryCandidate(out Vector3 pos))
            {
                transform.position = pos;
                lastValid = pos;
                hasValid = true;
                return;
            }
        }

        // Nothing free found: reuse the last good spot rather than spawning inside something.
        if (hasValid) transform.position = lastValid;
        Debug.LogWarning($"[{name}] No free spawn position after {maxAttempts} attempts.");
    }

    private bool TryCandidate(out Vector3 pos)
    {
        float x = Random.Range(minX, maxX);
        float z = Random.Range(minZ, maxZ);

        if (placeOnSurfaces)
        {
            Vector3 origin = new Vector3(x, rayStartHeight, z);
            LayerMask anySurface = surfaceLayers | forbiddenSurfaceLayers | blockingLayers;

            if (!UnityEngine.Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayStartHeight * 2f,
                    anySurface, QueryTriggerInteraction.Ignore))
            {
                pos = default;
                return false;
            }

            int hitBit = 1 << hit.collider.gameObject.layer;
            if ((forbiddenSurfaceLayers.value & hitBit) != 0 || (surfaceLayers.value & hitBit) == 0)
            {
                pos = default;
                return false;
            }

            pos = hit.point + Vector3.up * hoverHeight;
        }
        else
        {
            pos = new Vector3(x, yPosition, z);
        }

        // Triggers ignored so the goal's own (trigger) collider and other coins don't count.
        bool blocked = UnityEngine.Physics.CheckSphere(pos, clearance, blockingLayers, QueryTriggerInteraction.Ignore);
        return !blocked;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 c = new Vector3((minX + maxX) / 2f, placeOnSurfaces ? 0f : yPosition, (minZ + maxZ) / 2f);
        Gizmos.DrawWireCube(c, new Vector3(maxX - minX, 0.1f, maxZ - minZ));
        Gizmos.DrawWireSphere(transform.position, clearance);
    }
}
