using Agents;
using Agents.Input;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using AI.Controller;

public class RoundManager : SingletonBehaviour<RoundManager>
{
    List<InputProvider> ips = new List<InputProvider>();
    public List<Transform> spawnPoints = new List<Transform>();
    public GameObject playerPrefab;

    private void Start()
    {
        ips = FindObjectsByType<InputProvider>(FindObjectsSortMode.None).ToList<InputProvider>();
        for (int i = 0; i < ips.Count; i++)
        {
            if (spawnPoints.Count <= i) break;

            var obj = GameObject.Instantiate(playerPrefab);
            obj.transform.position = spawnPoints[i].transform.position;
            obj.transform.parent = transform;

            // ConnectLearning(obj, ips[i]); // Record human input
            ips[i].AddReceipient(obj.GetComponent<Core>());
            ips[i].RemoveNullReceipients();
            ips[i].GetComponent<PlayerManager>().CreatePlayer(ips[i].GetCellNumber());
        }
    }

    private void OnEnable()
    {
#if UNITY_EDITOR
        MultiplayerManager.onPlayerJoin.AddListener(JoinPlayerLive);
#endif
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        MultiplayerManager.onPlayerJoin.RemoveListener(JoinPlayerLive);
#endif
    }

    private void JoinPlayerLive(int playerNum)
    {
        var livePips = FindObjectsByType<PlayerInputProvider>(FindObjectsSortMode.None).ToList<PlayerInputProvider>();
        Debug.Log(livePips.Count);
        for (int i = 0; i < livePips.Count; i++)
        {
            if (ips.Contains(livePips[i])) continue;

            ips.Add(livePips[i]);

            var obj = GameObject.Instantiate(playerPrefab);
            obj.transform.position = spawnPoints[playerNum].transform.position;
            obj.transform.parent = transform;

            // ConnectLearning(obj, ips[^1]); // Record human input
            ips[^1].AddReceipient(obj.GetComponent<Core>());
            ips[^1].RemoveNullReceipients();
            ips[^1].GetComponent<PlayerManager>().CreatePlayer(playerNum);

            //GameManager.instance.OnCellJoin(playerNum);
        }
    }

    // private void ConnectLearning(GameObject character, InputProvider provider)
    // {
    //     SACAgent agent = character.GetComponentInChildren<SACAgent>();
    //     if (agent == null) return;
    //     if (TrainingHost.Instance != null && TrainingHost.Instance.TrainingMode) { agent.enabled = false; return; }
 
    //     bool human = provider is PlayerInputProvider;
    //     agent.SetHumanControlled(human);
    //     if (human) provider.AddReceipient(agent); // The player's input reaches the agent as well as the Core
    //     else agent.SetInputProvider(provider);    // The CPU's actions go out through this provider to the Core
    // }

}
