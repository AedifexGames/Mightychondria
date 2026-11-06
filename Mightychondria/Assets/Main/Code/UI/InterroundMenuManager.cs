using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InterroundMenuManager : MonoBehaviour
{
    private List<Transform> _playerResultGroups = new List<Transform>();
    [SerializeField] private int _numWinsNeeded;

    private void Awake()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            _playerResultGroups.Add(transform.GetChild(i));
        }
    }

    private void Start()
    {
        InitializeAllPlayerWins();
    }

    Transform GetRoundIcon(int playerNum, int winNum)
    {
        if (winNum >= _numWinsNeeded || winNum < 0) return null;
        if (playerNum >= _playerResultGroups.Count || playerNum < 0) return null;

        return _playerResultGroups[playerNum].GetChild(1).GetChild(winNum);
    }

    void ColorRoundIcon(int playerNum, int winNum)
    {
        Transform roundIcon = GetRoundIcon(playerNum, winNum);
        if (roundIcon == null) return;

        roundIcon.GetComponent<Image>().color = Color.green;
    }

    void InitializePlayerWins(int playerNum, PlayerState state)
    {
        for (int i = 0; i < state.numberOfWins; i++)
        {
            ColorRoundIcon(playerNum, i);
        }
    }

    void InitializeAllPlayerWins()
    {
        var states = GameManager.instance.PlayerStates;
        for (int i = 0; i < states.Count; i++)
        {
            InitializePlayerWins(i, states[i]);
        }
    }
}
