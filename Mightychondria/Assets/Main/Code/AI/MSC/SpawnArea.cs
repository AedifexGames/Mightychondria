using UnityEngine;

// One per map, marks where RandomSpawnPosition may place coins and powerups
public class SpawnArea : MonoBehaviour
{
    [SerializeField] private Vector3 size = new Vector3(20f, 0.1f, 12f);

    public Bounds Area => new Bounds(transform.position, size);

    public bool Contains(Vector3 position)
    {
        Bounds area = Area;
        return position.x >= area.min.x && position.x <= area.max.x && position.z >= area.min.z && position.z <= area.max.z;
    }

    // Each map has its own area, so only look in the given scene
    public static SpawnArea ForScene(UnityEngine.SceneManagement.Scene scene)
    {
        foreach (SpawnArea area in FindObjectsByType<SpawnArea>(FindObjectsSortMode.None))
            if (area.gameObject.scene == scene) return area;
        return null;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position, size);
    }
}