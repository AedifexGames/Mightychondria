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

            pips[i].AddReceipient(obj.GetComponent<Core>());
        }
    }
}
