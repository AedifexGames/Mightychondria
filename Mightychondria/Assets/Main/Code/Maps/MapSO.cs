using UnityEngine;
using UnityEngine.SceneManagement;

[CreateAssetMenu(fileName = "MapSO", menuName = "Scriptable Objects/MapSO")]
public class MapSO : ScriptableObject
{
    [SerializeField] private string _scene;
    [SerializeField] private int _maxPlayers;
    /// <summary>
    /// The scene asset associated with this room.
    /// </summary>
    public string SceneName => _scene;
}
