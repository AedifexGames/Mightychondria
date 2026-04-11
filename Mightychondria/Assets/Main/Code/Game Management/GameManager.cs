using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : SingletonBehaviour<GameManager>
{
    public GameState currentGameState;

    private List<PlayerState> playerStates = new List<PlayerState>();

    public void OnRoundEnd()
    {
        List<int> victorIDs = GetVictorWithMostWins();
        switch (victorIDs.Count)
        {
            case 0: // No winners

                break;
            case 1: // One winner

                break;
            default: // Tiebreaker

                break;
        }
    }

    /// <summary>
    /// Returns the number of players who have enough rounds to gain victory
    /// </summary>
    /// <returns>The player ID and number of wins, stored as a Vector2Int</returns>
    public List<Vector2Int> GetVictors()
    {
        List<Vector2Int> victors = new List<Vector2Int>();
        // If any players have won enough rounds to gain the victory, then let them win
        foreach (PlayerState state in playerStates)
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
        if (victors.Count == 0) return null;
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
        playerStates.Add(new PlayerState(id));
    }

    public void OnPlayerLeave(int id)
    {
        foreach (PlayerState state in playerStates)
        {
            if (state.id == id)
            {
                playerStates.Remove(state);
            }
        }
    }

    public void UpdatePlayerSkin(int id, int skin)
    {
        for (int i = 0; i < playerStates.Count; i++)
        {
            if (playerStates[i].id == id)
            {
                PlayerState s = playerStates[i];
                s.skin = skin;
                playerStates[i] = s;
            }
        }
    }

    public void PlayerGainPowerup(int id, PowerupSO p)
    {
        for (int i = 0; i < playerStates.Count; i++)
        {
            if (playerStates[i].id == id)
            {
                PlayerState s = playerStates[i];
                int r = s.AddPowerup(p);
                playerStates[i] = s;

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
        for (int i = 0; i < playerStates.Count; i++)
        {
            if (playerStates[i].id == id)
            {
                PlayerState s = playerStates[i];
                s.numberOfWins++;
                playerStates[i] = s;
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
    Result
}