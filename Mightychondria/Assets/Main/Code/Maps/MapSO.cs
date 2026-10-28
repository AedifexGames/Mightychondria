using UnityEngine;
using UnityEngine.SceneManagement;

[CreateAssetMenu(fileName = "MapSO", menuName = "Scriptable Objects/MapSO")]
public class MapSO : ScriptableObject
{
    [SerializeField] private SceneReference _scene;
    [SerializeField] private int _maxPlayers;
    /// <summary>
    /// The scene asset associated with this room.
    /// </summary>
    public Scene Map => SceneManager.GetSceneByPath(_scene.ScenePath);
    /// <summary>
    /// The file path of the scene asset associated with this room.
    /// </summary>
    public string MapPath => _scene.ScenePath;
}
