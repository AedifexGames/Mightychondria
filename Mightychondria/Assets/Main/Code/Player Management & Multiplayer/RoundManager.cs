using Agents;
using Agents.Input;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public class RoundManager : SingletonBehaviour<RoundManager>
{
    List<PlayerInputProvider> pips = new List<PlayerInputProvider>();
    public List<Transform> spawnPoints = new List<Transform>();
    public GameObject playerPrefab;

    private void Start()
    {
        pips = FindObjectsByType<PlayerInputProvider>(FindObjectsSortMode.None).ToList<PlayerInputProvider>();
        for (int i = 0; i < pips.Count; i++)
        {
            if (spawnPoints.Count <= i) break;

            var obj = GameObject.Instantiate(playerPrefab);
            obj.transform.position = spawnPoints[i].transform.position;
            obj.transform.parent = transform;

            pips[i].AddReceipient(obj.GetComponent<Core>());
            pips[i].RemoveNullReceipients();
            pips[i].GetComponent<ColorPlayerByNumber>().UpdateColor();
        }
    }

    private void OnEnable()
    {
#if UNITY_EDITOR
        PlayerManager.onPlayerJoin.AddListener(JoinPlayerLive);
#endif
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        PlayerManager.onPlayerJoin.RemoveListener(JoinPlayerLive);
#endif
    }

    private void JoinPlayerLive(int playerNum)
    {
        var livePips = FindObjectsByType<PlayerInputProvider>(FindObjectsSortMode.None).ToList<PlayerInputProvider>();
        Debug.Log(livePips.Count);
        for (int i = 0; i < livePips.Count; i++)
        {
            if (pips.Contains(livePips[i])) continue;

            pips.Add(livePips[i]);

            var obj = GameObject.Instantiate(playerPrefab);
            obj.transform.position = spawnPoints[playerNum].transform.position;
            obj.transform.parent = transform;

            pips[^1].AddReceipient(obj.GetComponent<Core>(), playerNum);
            pips[^1].RemoveNullReceipients();

            GameManager.instance.OnPlayerJoin(playerNum);
        }
    }

}
