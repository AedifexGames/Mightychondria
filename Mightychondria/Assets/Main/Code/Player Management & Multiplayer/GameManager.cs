using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : SingletonBehaviour<GameManager>
{
    public GameState currentGameState;

    private int _currentRound = -1;

    private List<PlayerState> _playerStates = new List<PlayerState>();

    public List<PlayerState> PlayerStates { get { return _playerStates; } }

    private bool _useTutorial = false;

    private int currentPlayerCount;
    private int livePlayerCount;

    [SerializeField] private string interroundMenuName = "InterroundMenu";

    public MapSO[] maps;
    public MapSO currentMap;
    
    // TEMP
    private void Start()
    {
        BeginGameLoop();
    }
    public void BeginGameLoop()
    {
        for (int i = 0; i < PlayerManager.instance.GetPlayerCount(); i++) OnPlayerJoin(i);

        //if (_useTutorial) ChangeGameState(GameState.Tutorial);
        //else ChangeGameState(GameState.Round);
    }

    public void OnPlayerKilled(int victimID, int killerID)
    {
        livePlayerCount--;
        print("Killer ID: " + killerID);
        PlayerAddWin(killerID);
        if (livePlayerCount <= 1)
        {
            OnRoundEnd();
        }
    }

    public void OnRoundEnd()
    {
        List<int> victorIDs = GetVictorWithMostWins();
        switch (victorIDs.Count)
        {
            case 0: // No winners
                // Go to next round
                _currentRound++;
                ChangeGameState(GameState.RoundEnd);
                break;
            case 1: // One winner
                // Go to victory screen
                ChangeGameState(GameState.Result);
                break;
            default: // Tiebreaker
                // Go to tiebreaker round or just do another round?
                ChangeGameState(GameState.Tiebreaker);
                break;
        }
    }

    public void ChangeGameState(GameState s)
    {
        currentGameState = s;
        switch (s)
        {
            case GameState.Round:
                BeginNewRound();
                break;
            case GameState.RoundEnd:
                DisplayInterroundMenu();
                break;
        }
    }

    public void DisplayInterroundMenu()
    {
        Time.timeScale = 0f;
        SceneManager.LoadScene(interroundMenuName, LoadSceneMode.Additive);
    }
    public void UnloadInterroundMenu()
    {
        Time.timeScale = 1f;
        if (SceneManager.GetSceneByName(interroundMenuName).isLoaded)
            SceneManager.UnloadSceneAsync(interroundMenuName);
    }

    public void BeginNewRound()
    {
        UnloadCurrentMap();
        UnloadInterroundMenu();
        LoadNewMap();
        
    }
    public void UnloadCurrentMap()
    {
        SceneManager.UnloadSceneAsync(currentMap.SceneName);
    }
    public void LoadNewMap()
    {
        int mapIndex = Random.Range(0, maps.Length);
        currentMap = maps[mapIndex];
        SceneManager.LoadScene(currentMap.SceneName, LoadSceneMode.Additive);
    }

    /// <summary>
    /// Returns the number of players who have enough rounds to gain victory
    /// </summary>
    /// <returns>The player ID and number of wins, stored as a Vector2Int</returns>
    public List<Vector2Int> GetVictors()
    {
        List<Vector2Int> victors = new List<Vector2Int>();
        // If any players have won enough rounds to gain the victory, then let them win
        foreach (PlayerState state in _playerStates)
        {
            if (state.numberOfWins >= GameConfig.WinsToVictory)
            {
                victors.Add(new Vector2Int(state.id, state.numberOfWins));
            }
        }
        return victors;
    }

    public List<int> GetVictorWithMostWins()
    {
        List<Vector2Int> victors = GetVictors();
        // null is invalid error code
        if (victors.Count == 0) return new List<int>();
        if (victors.Count == 1) return new List<int>{ victors[0].x };

        int highestNumberOfWins = victors[0].y;
        List<int> result = new List<int> { victors[0].x };

        for (int i = 1; i < victors.Count; i++)
        {
            if (victors[i].y > highestNumberOfWins)
            {
                result.Clear();
                highestNumberOfWins = victors[i].y;
                result.Add(victors[i].x);
            }
            else if (victors[i].y == highestNumberOfWins)
            {
                result.Add(victors[i].x);
            }
        }

        return result;
    }

    public void OnPlayerJoin(int id)
    {
        _playerStates.Add(new PlayerState(id));
        currentPlayerCount++;
        livePlayerCount++;
    }

    public void OnPlayerLeave(int id)
    {
        foreach (PlayerState state in _playerStates)
        {
            if (state.id == id)
            {
                _playerStates.Remove(state);
            }
        }
    }

    public void UpdatePlayerSkin(int id, int skin)
    {
        for (int i = 0; i < _playerStates.Count; i++)
        {
            if (_playerStates[i].id == id)
            {
                PlayerState s = _playerStates[i];
                s.skin = skin;
                _playerStates[i] = s;
            }
        }
    }

    public void PlayerGainPowerup(int id, PowerupSO p)
    {
        for (int i = 0; i < _playerStates.Count; i++)
        {
            if (_playerStates[i].id == id)
            {
                PlayerState s = _playerStates[i];
                int r = s.AddPowerup(p);
                _playerStates[i] = s;

                // If we lost a powerup
                if (r == 1)
                {
                    // Notify the player or something ?
                }
            }
        }
    }

    public void PlayerAddWin(int id)
    {
        for (int i = 0; i < _playerStates.Count; i++)
        {
            if (_playerStates[i].id == id)
            {
                PlayerState s = _playerStates[i];
                s.numberOfWins++;
                _playerStates[i] = s;
            }
        }
    }
}

public static class GameConfig
{
    public static int MaxPowerups = 3;
    public static int WinsToVictory = 8;
}

public struct PlayerState
{
    public int id;
    public int numberOfWins;
    public int skin;
    private List<PowerupSO> _powerups;

    public List<PowerupSO> GetPowerups() {  return _powerups; }

    public int AddPowerup(PowerupSO p)
    {
        _powerups.Add(p);
        // Rolling powerup removal
        if (_powerups.Count > GameConfig.MaxPowerups) { _powerups.RemoveAt(0); return 1; }
        return 0;
    }

    public PlayerState(int _id, int _numberOfWins, int _skin)
    {
        id = _id;
        numberOfWins = _numberOfWins;
        skin = _skin;
        _powerups = new List<PowerupSO>();
    }

    public PlayerState(int _id)
    {
        id = _id;
        numberOfWins = 0;
        skin = 0;
        _powerups = new List<PowerupSO>();
    }
}

public enum GameState
{
    MainMenu,
    PlayerSelectMenu,
    GamemodeSelectMenu,
    Tutorial,
    Round,
    RoundEnd,
    Result,
    Tiebreaker
}