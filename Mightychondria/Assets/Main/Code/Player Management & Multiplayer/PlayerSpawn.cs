using UnityEngine;
using UnityEngine.InputSystem;
public class PlayerSpawn : MonoBehaviour
{
    public Transform[] SpawnPoints;
    private int _playerCount;

    public void OnPlayerJoined(PlayerInput playerInput)
    {
        playerInput.transform.position = SpawnPoints[_playerCount].transform.position;
        _playerCount++;
    }
}
