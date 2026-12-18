using Agents;
using Agents.Input;
using AI.Controller;
using GluonGui;
using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEditor.PlayerSettings;

public class GameManager : SingletonBehaviour<GameManager>, ITrainingHost
{
    public GameState currentGameState;

    private int _currentRound = -1;

    private List<CellState> _cellStates = new List<CellState>();

    public List<CellState> CellStates { get { return _cellStates; } }

    private bool _useTutorial = false;

    [SerializeField] private GameObject clonePlayer;

    [SerializeField] private bool AITrainingModeOn;
    [SerializeField] private int numModels;

    public List<PowerupSO> possiblePowerups = new List<PowerupSO>();

    /// <summary>
    /// How many different cell species are alive in the current round
    /// </summary>
    [SerializeField] private int liveCellCount;
    private int tempLiveTrainingCells = 0;
    /// <summary>
    /// How many different players/agents are alive for each cell species in the current round
    /// </summary>
    [SerializeField] private List<int> livePlayerCounts = new List<int>();

    [SerializeField] private string interroundMenuName = "InterroundMenu";

    public MapSO[] maps;
    public MapSO currentMap;

    public bool TrainingMode => AITrainingModeOn; // Added by Brandon
    public int MapCount => maps.Length; // Added by Brandon
    public bool MapLoading { get; private set; } // Added by Brandon
    
    // TEMP
    private void Start()
    {
        BeginGameLoop();
    }
    private void OnEnable()
    {
        TrainingHost.Instance = this; // Added by Brandon
        MultiplayerManager.onPlayerJoin.AddListener(OnCellJoin);
    }
    private void OnDisable()
    {
        MultiplayerManager.onPlayerJoin.RemoveListener(OnCellJoin);
    }
    public void BeginGameLoop()
    {
        for (int i = 0; i < MultiplayerManager.instance.GetCellCount(); i++) OnCellJoin(i);
    }

    public void OnPlayerKilled(int victimID, int killerID)
    {
        if (victimID < 0 || victimID >= livePlayerCounts.Count) return; // Added by Brandon: PlayerDamage/BigCharacter can report cells this round doesn't track
        livePlayerCounts[victimID]--;
        //print(killerID + " killed " + victimID + ", who now has " + livePlayerCounts[victimID] + " cells remaining.");
        if (livePlayerCounts[victimID] <= 0)
        {
            //print(victimID + " is eliminated.");
            PlayerAddWin(killerID);
            OnCellEliminated(victimID);
        }
    }

    public void OnCellEliminated(int id)
    {
        liveCellCount--;
        if (liveCellCount <= 1)
        {
            OnRoundEnd();
        }
    }

    public void SwapPlayer(int id)
    {
        var aips = FindObjectsByType<AIInputProvider>(FindObjectsSortMode.None).ToList<AIInputProvider>();
        Core newHost = null;
        AIInputProvider aip = null;
        for (int i = 0; i < aips.Count; i++)
        {
            if (aips[i].cellNumber == id && aips[i].transform.GetChild(0).gameObject.activeInHierarchy)
            {
                newHost = aips[i].transform.GetChild(0).GetComponent<Core>();
                aip = aips[i];
                break;
            }
        }

        var pips = FindObjectsByType<PlayerInputProvider>(FindObjectsSortMode.None).ToList<PlayerInputProvider>();
        PlayerInputProvider pip = null;
        for (int i = 0; i < pips.Count; i++)
        {
            if (pips[i].cellNumber == id)
            {
                pip = pips[i];
                break;
            }
        }

        if (pip != null && aip != null && newHost != null)
        {
            pip.AddReceipient(newHost);
            Destroy(newHost.GetComponent<SACAgent>());
            newHost.transform.parent = RoundManager.instance.transform;
            aip.gameObject.SetActive(false);
        }
    }

    public int GetNumberOfPlayersByCell(int cellID)
    {
        if (cellID < 0) return 0;
        if (cellID >= livePlayerCounts.Count) return 0;
        return livePlayerCounts[cellID];
    }

    public void OnPlayerSplit(int splitterID, Transform splitterTransform)
    {
        livePlayerCounts[splitterID]++;
        splitterTransform.BroadcastMessage("OnSplit", SendMessageOptions.DontRequireReceiver); // Added by Brandon: reward for splitting
        var obj = GameObject.Instantiate(clonePlayer);
        obj.transform.parent = splitterTransform.parent;
        obj.transform.position = splitterTransform.position + Vector3.up;
        var pm = obj.GetComponent<PlayerManager>();
        pm.CreatePlayer(splitterID);
        obj.BroadcastMessage("SetCellId", splitterID, SendMessageOptions.DontRequireReceiver); // Added by Brandon: for tracking teams
    }

    public void OnRoundEnd()
    {
        //if (AITrainingModeOn) return; // Added by Brandon: MapCurriculum controls round flow during training.
        _currentRound++;
        ChangeGameState(GameState.RoundEnd);

        /*List<int> victorIDs = GetVictorWithMostWins();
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
        }*/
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

    public void BeginFirstRound()
    {
        //print(SceneManager.GetSceneByName("CharacterSelectMenu").isLoaded + " its loaded");
        

        liveCellCount = MultiplayerManager.instance.GetCellCount();
        livePlayerCounts.Clear();
        for (int i = 0; i < liveCellCount; i++) livePlayerCounts.Add(1);
        tempLiveTrainingCells = 0;

        LoadNewMap();
        SceneManager.UnloadSceneAsync("CharacterSelectMenu");
    }

    public void BeginNewRound()
    {
        //if (AITrainingModeOn) return; // Added by Brandon: I want MapCurriculum to control for pretraining
        liveCellCount = MultiplayerManager.instance.GetCellCount();
        livePlayerCounts.Clear();
        for (int i = 0; i < liveCellCount; i++) livePlayerCounts.Add(1);
        tempLiveTrainingCells = 0;

        UnloadCurrentMap();
        UnloadInterroundMenu();
        LoadNewMap();

        if (AITrainingModeOn) StartCoroutine(SpawnAgentsAsync());
    }

    IEnumerator SpawnAgentsAsync()
    {
        yield return new WaitForSeconds(1f);
        for (int i = 0; i < numModels; i++) SpawnAIAgent();
    }

    // public void SpawnAIAgent()
    public GameObject SpawnAIAgent() // Added by Brandon
    {
        if (liveCellCount >= MultiplayerManager.instance.maxPlayers) return null;
        int id = liveCellCount;
        //print("lcc: " + liveCellCount);
        liveCellCount++;
        tempLiveTrainingCells++;
        livePlayerCounts.Add(1);
        var points = RoundManager.instance.spawnPoints; // Added by Brandon
        Transform point = points[id % points.Count]; // Added by Brandon: fixed count and divide by 0
        Vector3 spread = Vector3.right * 1.5f * (id / points.Count); // Added by Brandon: prevents spawning agents on top of eachother
        var obj = GameObject.Instantiate(clonePlayer);
        // obj.transform.parent = RoundManager.instance.spawnPoints[id % (RoundManager.instance.spawnPoints.Count - 1)].parent;
        // obj.transform.position = RoundManager.instance.spawnPoints[id % (RoundManager.instance.spawnPoints.Count - 1)].position + Vector3.up;
        obj.transform.parent = point.parent; // Added by Brandon
        obj.transform.position = point.position + Vector3.up + spread; // Added by Brandon
        
        var pm = obj.GetComponent<PlayerManager>();
        pm.CreatePlayer(id);

        obj.BroadcastMessage("SetCellId", id, SendMessageOptions.DontRequireReceiver); // Added by Brandon: Handed over to DeathManager
        return obj; // Added by Brandon
    }
    public List<GameObject> SpawnTrainingAgents(int count)
    { // Added by Brandon
        liveCellCount = MultiplayerManager.instance.GetCellCount();
        livePlayerCounts.Clear();
        for (int i = 0; i < liveCellCount; i++) livePlayerCounts.Add(1);
        tempLiveTrainingCells = 0;

        var result = new List<GameObject>();
        for (int i = 0; i < count; i++)
        {
            GameObject go = SpawnAIAgent();
            if (go != null) result.Add(go);
        }
        return result;
    }
    public IEnumerator LoadMapRoutine(int mapIndex)
    { // Added by Brandon
        MapLoading = true;
        if (currentMap != null)
        {
            Scene loaded = SceneManager.GetSceneByName(currentMap.SceneName);
            if (loaded.isLoaded)
            {
                AsyncOperation unload = SceneManager.UnloadSceneAsync(loaded);
                while (unload != null && !unload.isDone) yield return null;
            }
        }

        currentMap = maps[Mathf.Clamp(mapIndex, 0, maps.Length - 1)];
        AsyncOperation load = SceneManager.LoadSceneAsync(currentMap.SceneName, LoadSceneMode.Additive);
        while (!load.isDone) yield return null;
        yield return new WaitForFixedUpdate();   // map objects (RoundManager, coins, powerups) have run Awake
        MapLoading = false;
    }

    public void UnloadCurrentMap()
    {
        if (currentMap != null && SceneManager.GetSceneByName(currentMap.SceneName).isLoaded) // Added by Brandon
            SceneManager.UnloadSceneAsync(currentMap.SceneName); // Added by Brandon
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
        foreach (CellState state in _cellStates)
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

    public void OnCellJoin(int id)
    {
        print(id + " joined");
        _cellStates.Add(new CellState(id));
        liveCellCount++;
        livePlayerCounts.Add(1);
    }

    public void OnCellLeave(int id)
    {
        foreach (CellState state in _cellStates)
        {
            if (state.id == id)
            {
                _cellStates.Remove(state);
                livePlayerCounts.Remove(id);
            }
        }
    }

    public void UpdateCellSkin(int id, int skin)
    {
        if (!HasCellStateWithID(id)) return;
        var s = GetCellStateByID(id);
        s.skin = skin;
        SetCellStateByID(id, s);
    }

    public void CellGainPowerup(int id, PowerupSO p)
    {
        for (int i = 0; i < _cellStates.Count; i++)
        {
            if (_cellStates[i].id == id)
            {
                CellState s = _cellStates[i];
                int r = s.AddPowerup(p);
                _cellStates[i] = s;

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
        if (HasCellStateWithID(id))
        {
            var s = GetCellStateByID(id);
            s.numberOfWins++;
            SetCellStateByID(id, s);
        }
    }

    #region CellState Helpers
    public bool HasCellStateWithID(int id)
    {
        for (int i = 0; i < _cellStates.Count; i++)
        {
            if (_cellStates[i].id == id)
            {
                return true;
            }
        }
        return false;
    }

    public CellState GetCellStateByID(int id)
    {
        for (int i = 0; i < _cellStates.Count; i++)
        {
            if (_cellStates[i].id == id)
            {
                return _cellStates[i];
            }
        }
        return new CellState(-1);
    }

    public void SetCellStateByID(int id, CellState s)
    {
        if (!HasCellStateWithID(id)) return;
        for (int i = 0; i < _cellStates.Count; i++)
        {
            if (_cellStates[i].id == id)
            {
                _cellStates[i] = s;
            }
        }
    }
    #endregion
}

public static class GameConfig
{
    public static int MaxPowerups = 3;
    public static int WinsToVictory = 8;
}

public struct CellState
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

    public CellState(int _id, int _numberOfWins, int _skin)
    {
        id = _id;
        numberOfWins = _numberOfWins;
        skin = _skin;
        _powerups = new List<PowerupSO>();
    }

    public CellState(int _id)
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