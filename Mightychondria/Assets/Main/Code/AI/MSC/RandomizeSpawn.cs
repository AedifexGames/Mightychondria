using UnityEngine;

// Objects placed inside the map's SpawnArea stay where they are
// Objects placed outside it get a random valid spot when the map loads (every round), or if they leave it later
public class RandomSpawnPosition : MonoBehaviour
{
    [Header("Spawn area")]
    [Tooltip("Leave empty to use the SpawnArea in this object's scene. The min/max values below are only used if there is none.")]
    [SerializeField] private SpawnArea spawnArea;
    [SerializeField] private float minX = -10f;
    [SerializeField] private float maxX = 10f;
    [SerializeField] private float minZ = -4f;
    [SerializeField] private float maxZ = 8f;

    [Header("Placement")]
    [Tooltip("Off: fixed height. On: drop onto whatever surface is below, so coins can land on top of obstacles.")]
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

    private float MinX => spawnArea != null ? spawnArea.Area.min.x : minX;
    private float MaxX => spawnArea != null ? spawnArea.Area.max.x : maxX;
    private float MinZ => spawnArea != null ? spawnArea.Area.min.z : minZ;
    private float MaxZ => spawnArea != null ? spawnArea.Area.max.z : maxZ;

    private void Start()
    {
        if (spawnArea == null) spawnArea = SpawnArea.ForScene(gameObject.scene);

        // Placed inside the area: keep it there. Placed outside: scatter it.
        if (IsInside(transform.position)) { lastValid = transform.position; hasValid = true; }
        else Respawn();
    }

    private void Update()
    {
        if (!IsInside(transform.position)) Respawn(); // Fell or got knocked out of the area
    }

    private bool IsInside(Vector3 position)
    {
        return position.x >= MinX && position.x <= MaxX && position.z >= MinZ && position.z <= MaxZ;
    }

    public void Respawn()
    {
        for (int i = 0; i < maxAttempts; i++)
        {
            if (TryCandidate(out Vector3 position))
            {
                transform.position = position;
                lastValid = position;
                hasValid = true;
                return;
            }
        }

        // Nothing free found: reuse the last good spot rather than spawning inside something.
        if (hasValid) transform.position = lastValid;
        Debug.LogWarning($"[{name}] No free spawn position after {maxAttempts} attempts.");
    }

    private bool TryCandidate(out Vector3 position)
    {
        float x = Random.Range(MinX, MaxX);
        float z = Random.Range(MinZ, MaxZ);

        if (placeOnSurfaces)
        {
            Vector3 origin = new Vector3(x, rayStartHeight, z);
            LayerMask anySurface = surfaceLayers | forbiddenSurfaceLayers | blockingLayers;

            if (!UnityEngine.Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayStartHeight * 2f, anySurface, QueryTriggerInteraction.Ignore))
            {
                position = default;
                return false;
            }

            int hitBit = 1 << hit.collider.gameObject.layer;
            if ((forbiddenSurfaceLayers.value & hitBit) != 0 || (surfaceLayers.value & hitBit) == 0)
            {
                position = default;
                return false;
            }

            position = hit.point + Vector3.up * hoverHeight;
        }
        else
        {
            position = new Vector3(x, yPosition, z);
        }

        // Triggers ignored so the goal's own (trigger) collider and other coins don't count.
        bool blocked = UnityEngine.Physics.CheckSphere(position, clearance, blockingLayers, QueryTriggerInteraction.Ignore);
        return !blocked;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 center = new Vector3((MinX + MaxX) / 2f, placeOnSurfaces ? 0f : yPosition, (MinZ + MaxZ) / 2f);
        Gizmos.DrawWireCube(center, new Vector3(MaxX - MinX, 0.1f, MaxZ - MinZ));
        Gizmos.DrawWireSphere(transform.position, clearance);
    }
}