using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class CharacterSelectMenuManager : MonoBehaviour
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
        JoinPlayer();
        JoinPlayer();
    }

    public void JoinPlayer()
    {
        AddPlayer(numPlayers);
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
        obj.transform.localPosition += new Vector3(characterSelectionLayoutGroup.cellSize.x / 2f, characterSelectionLayoutGroup.cellSize.y / 2f, 0);
        avatarDisplayGroups[numPlayers].SetActive(true);
    }

    void MoveIndicatorToButton(GameObject indicator, CharacterButton button)
    {
        if (button.occupied) return;
        indicator.transform.parent = button.transform;
        button.occupied = true;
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
        MoveIndicatorToButton(characterSelectionIndicators[playerNum], characterButtons[tentativeNum]);
    }
}