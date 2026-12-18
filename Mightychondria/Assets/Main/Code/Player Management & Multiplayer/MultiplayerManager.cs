using Agents.Input;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class MultiplayerManager : SingletonBehaviour<MultiplayerManager>
{
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] public int maxPlayers = 4;
    private int _currentCellCount = 0;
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
        if (_currentCellCount >= maxPlayers) return;
        int playerIndex = playerInput.playerIndex;
        playerInput.GetComponent<InputProvider>().SetCellNumber(playerIndex);
        Debug.Log($"Player {playerIndex} joined!");
        _currentCellCount++;
        print("Current cells: " + _currentCellCount);
        onPlayerJoin?.Invoke(playerIndex);
    }

    public void OnPlayerLeft(PlayerInput playerInput)
    {
        //print("Player leave");
        //_currentCellCount--;
    }

    public int GetCellCount() { return _currentCellCount; }
}