using Agents;
using Agents.Input;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class UISelectionModule : BaseModule
{
    public int playerID;

    public override void Execute(AgentInput input)
    {
        if (keys.Contains(input.ID) && input.State == InputState.ActiveInitial)
        {
            if (CharacterSelectMenuManager.instance != null)
                CharacterSelectMenuManager.instance.SelectIndicator(playerID);
        }
    }

    protected override void InitializeModule()
    {
        PlayerInput pi = transform.parent.GetComponent<PlayerInput>();
        playerID = pi.playerIndex;
    }

    protected override IEnumerator UpdateModule()
    {
        yield return 0;
    }
}
