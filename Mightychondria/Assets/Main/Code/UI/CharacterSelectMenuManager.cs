using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class CharacterSelectMenuManager : SingletonBehaviour<CharacterSelectMenuManager>
{
    public List<CharacterButton> characterButtons = new List<CharacterButton>();

    public GameObject characterSelectionIndicatorPrefab;
    public List<GameObject> characterSelectionIndicators = new List<GameObject>();
    public GridLayoutGroup characterSelectionLayoutGroup;
    public Vector2Int characterSelectionGridSize = new Vector2Int(5, 2);

    public List<GameObject> avatarDisplayGroups;
    public int numPlayers = 0;

    public GameObject readyToPlayPromptGroup;

    CharacterButton GetFirstVacantCharacterButton() { foreach (CharacterButton characterButton in characterButtons) if (!characterButton.occupied) return characterButton; return null; }
    private void Start()
    {
        int n = MultiplayerManager.instance.GetCellCount();
        for (int i = 0; i < n; i++)
        {
            JoinPlayer(i);
        }
    }
    private void OnEnable()
    {
        MultiplayerManager.onPlayerJoin.AddListener(JoinPlayer);
    }
    private void OnDisable()
    {
        MultiplayerManager.onPlayerJoin.RemoveListener(JoinPlayer);
    }
    public void JoinPlayer(int i)
    {
        AddPlayer(i);
    }

    public void AddPlayer(int playerNumber)
    {
        numPlayers++;
        CharacterButton startingSelectionIndicatorPosition = GetFirstVacantCharacterButton();
        if (startingSelectionIndicatorPosition == null)
        {
            Debug.LogError("Could not add player");
            return;
        }
        startingSelectionIndicatorPosition.occupied = true;

        var obj = GameObject.Instantiate(characterSelectionIndicatorPrefab, startingSelectionIndicatorPosition.transform);
        characterSelectionIndicators.Add(obj);
        //obj.transform.localPosition += new Vector3(characterSelectionLayoutGroup.cellSize.x / 2f, characterSelectionLayoutGroup.cellSize.y / 2f, 0);
        avatarDisplayGroups[playerNumber].SetActive(true);
    }

    bool MoveIndicatorToButton(GameObject indicator, CharacterButton button)
    {
        if (button.occupied) return false;
        if (indicator.transform.parent.GetComponent<CharacterButton>().selected) return false;
        indicator.transform.parent = button.transform;
        indicator.transform.localPosition = Vector3.zero;
        //indicator.transform.localPosition += new Vector3(characterSelectionLayoutGroup.cellSize.x / 2f, characterSelectionLayoutGroup.cellSize.y / 2f, 0);
        button.occupied = true;
        return true;
    }

    public void MoveCharacterSelectionIndicator(int playerNum, Vector2 input)
    {
        int currentNum = characterSelectionIndicators[playerNum].transform.parent.GetComponent<CharacterButton>().id;
        int tentativeNum = currentNum;
        if (input.x > 0.1f)
        {
            if ((currentNum + 1) % characterSelectionGridSize.x != 0)
                tentativeNum = currentNum + 1;
        } 
        else if (input.x < -0.1f)
        {
            if ((currentNum + 1) % characterSelectionGridSize.x != 1)
                tentativeNum = currentNum - 1;
        } 
        else if (input.y > 0.1f)
        {
            if (currentNum >= characterSelectionGridSize.x)
                tentativeNum = currentNum - characterSelectionGridSize.x;
        } 
        else if (input.y < -0.1f)
        {
            if (currentNum < characterSelectionGridSize.x)
                tentativeNum = currentNum + characterSelectionGridSize.x;
        }
        if (MoveIndicatorToButton(characterSelectionIndicators[playerNum], characterButtons[tentativeNum]))
        {
            characterButtons[currentNum].occupied = false;
            currentNum = tentativeNum;
        }
        var img = avatarDisplayGroups[playerNum].transform.GetChild(0).GetComponent<Image>();
        img.sprite = characterButtons[currentNum].transform.GetChild(0).GetComponent<Image>().sprite;
        img.SetNativeSize();
    }

    public void SelectIndicator(int playerNum)
    {
        characterSelectionIndicators[playerNum].transform.parent.GetComponent<CharacterButton>().selected = true;
        characterSelectionIndicators[playerNum].GetComponent<Image>().color = Color.yellow;

        if (AllIndicatorsAreSelected()) readyToPlayPromptGroup.SetActive(true);
    }

    public bool AllIndicatorsAreSelected()
    {
        for (int i = 0; i < characterSelectionIndicators.Count; i++)
        {
            if (!characterSelectionIndicators[i].transform.parent.GetComponent<CharacterButton>().selected) return false;
        }
        return true;
    }

    public void BeginFirstRound()
    {
        GameManager.instance.BeginFirstRound();
    }
}