using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class PlayerManager : SingletonBehaviour<PlayerManager>
{
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private int maxPlayers = 4;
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

        // Set spawn position
        //if (playerIndex < spawnPoints.Length)
        //{
        //    playerInput.transform.position = spawnPoints[playerIndex].position;
        //}

        // Set player color or identifier
        //var renderer = playerInput.GetComponentInChildren<Renderer>();
        //if (renderer != null)
        //{
        //    renderer.material.color = GetPlayerColor(playerIndex);
        //}

        onPlayerJoin?.Invoke(playerIndex);
        // Initialize player
        //var controller = playerInput.GetComponent<PlayerController>();
        //controller.SetPlayerIndex(playerIndex);
    }

    private Color GetPlayerColor(int index)
    {
        Color[] colors = { Color.red, Color.blue, Color.green, Color.yellow };
        return colors[index % colors.Length];
    }
}