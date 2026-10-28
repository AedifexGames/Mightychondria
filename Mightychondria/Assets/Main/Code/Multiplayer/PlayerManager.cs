using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class PlayerManager : SingletonBehaviour<PlayerManager>
{
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private int maxPlayers = 4;
    private int _currentPlayerCount = 0;
    public static UnityEvent<int> onPlayerJoin = new UnityEvent<int>();

    private void Start()
    {
        // Enable joining for all players
        var playerInputManager = GetComponent<PlayerInputManager>();
        playerInputManager.EnableJoining();
    }

    // Called when a player joins
    public void OnPlayerJoined(PlayerInput playerInput)
    {
        int playerIndex = playerInput.playerIndex;
        Debug.Log($"Player {playerIndex} joined!");
        _currentPlayerCount++;
        onPlayerJoin?.Invoke(playerIndex);
    }

    public void OnPlayerLeft(PlayerInput playerInput)
    {
        _currentPlayerCount--;
    }

    public int GetPlayerCount() { return _currentPlayerCount; }
}