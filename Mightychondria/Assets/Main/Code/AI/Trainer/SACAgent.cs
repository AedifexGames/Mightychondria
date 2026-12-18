using UnityEngine;
using System.Collections.Generic;
using AI.Observation;
using AI.Observation.Entity_Tracking;
using AI.Saving;

namespace AI.Controller
{
    // Per-character half of the shared SAC learner, goes on the clonePlayer prefab
    // Holds no model, SACTrainer calls Observe -> Commit -> Act on every agent once per frame
    // Ray radius / count come from SACTrainer so every agent's observation matches the shared networks
    [RequireComponent(typeof(Rigidbody))]
    public class SACAgent : MonoBehaviour, IControllerInputReceiver
    {
        [SerializeField] private bool debug = false;
        [Tooltip("On for a human player's character in the real game: it records what the player does as training data and never moves the character itself. " +
            "Its input arrives through InputControls (add this component as a receiver of the player's input provider) or RecordHumanInput.")]
        [SerializeField] private bool humanControlled = false;
        private ControllerInput humanInput;

        // Input handling and state translation
        [SerializeField] private MonoBehaviour inputProvider;
        [SerializeField] private string inputProviderName = "AI Input Provider";
        private IControllerInputReceiver inputReceiver => inputProvider as IControllerInputReceiver;
        private ControllerInput lastControllerInput;
        private bool missingReceiverLogged = false;
        private bool providerSetInCode = false; // SetInputProvider was called, so Start doesn't search for one
        private bool sizeMismatchLogged = false;
        [SerializeField] private int stage = 2; // Used when no curriculum stage is active
        [SerializeField] private float defaultShapingScale = 2f;
        [SerializeField] private float defaultExplorationBeta = 0f;
        [SerializeField] private float explorationCellSize = 1f;

        // Forced jumps while huddling next to an enemy with nothing happening. Stored as the action taken, so learning stays correct
        [Header("Huddle jumps")]
        [Tooltip("Chance per step of a forced jump while huddling, in training. 0 = off.")]
        [SerializeField, Range(0f, 0.2f)] private float huddleJumpChance = 0.03f;
        [Tooltip("Same, in the real game (SACTrainer's Gameplay Mode). Keep it low and don't change it after shipping; 0 = off.")]
        [SerializeField, Range(0f, 0.2f)] private float huddleJumpChanceInGame = 0.01f;
        [Tooltip("An enemy closer than this counts as huddling.")]
        [SerializeField] private float huddleDistance = 2f;
        [Tooltip("Steps without a coin, kill, or powerup before forced jumps can happen.")]
        [SerializeField] private int huddleQuietSteps = 100;
        private int stepsSinceEvent = 0;

        // Real game only: a scripted layer on top of the model's output, for habits that training didn't fix
        // The adjusted action is what gets stored, so in-game learning learns from what the CPU really did
        [Header("Gameplay assist (real game only)")]
        [SerializeField] private bool gameplayAssist = true;
        [Tooltip("The model's direction is kept, but the stick is pushed to at least this far. Fixes timid, tiny movements. 0 = off.")]
        [SerializeField, Range(0f, 1f)] private float minStick = 0.6f;
        [Tooltip("Below this speed (units per second) the CPU counts as idle.")]
        [SerializeField] private float idleSpeed = 0.5f;
        [Tooltip("Idle steps before the assist steers toward the nearest enemy (or coin when there is none).")]
        [SerializeField] private int idleStepsBeforeAssist = 45;
        [Tooltip("How much of the stick the assist takes over while it steers: 0 = none, 1 = all.")]
        [SerializeField, Range(0f, 1f)] private float assistBlend = 0.7f;
        [Tooltip("Chance per step of a jump while steering and an enemy is within Assist Jump Range.")]
        [SerializeField, Range(0f, 0.3f)] private float assistJumpChance = 0.05f;
        [SerializeField] private float assistJumpRange = 2.5f;
        private int idleSteps = 0;

        // Forced jumps hold the button for the whole charge, then release; a one-step tap would only dash
        [Header("Charged jump")]
        [Tooltip("How long the jump button has to be held for a jump (not a dash). Set it a little above the game's charge time.")]
        [SerializeField, Min(0f)] private float jumpChargeSeconds = 0.5f;
        private float chargeLeft = 0f;
        private bool releaseNext = false;
        private Vector3 lastPosition;
        private bool hasLastPosition = false;
        private StateParameters stateParameters;
        private RewardBuffer rewardBuffer;
        private ExplorationBonus exploration;
        private float explorationBeta;
        private MapCurriculum.StageSettings stageSettings;
        private SACTrainer trainer;
        private CollectableManager collectableManager;
        private DeathManager deathManager;

        // Pending state action pair, waiting on its reward and next state
        private bool hasPending = false;
        private List<float> pendingState;
        private float[] pendingAction;

        // Filled by Observe, used by Commit and Act
        private List<float> obs;
        private bool stepReady = false;
        private float stepReward;
        private bool stepDied;
        private bool stepToSubBuffer;

        // Episode tracking
        private int elapsedSteps = 0;
        private int episodeCoins = 0;
        private int episodeKills = 0;
        private float episodeReward = 0;

        public bool Finished { get; private set; }
        public bool IsDead => deathManager != null && deathManager.IsDead;
        public int CellId => deathManager != null ? deathManager.cellId : -1;
        public int EpisodeCoins => episodeCoins;
        public bool IsHuman => humanControlled;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            trainer = SACTrainer.Instance;
            if (trainer == null) { UnityEngine.Debug.LogError($"[ERROR] {name} has no SACTrainer in the scene."); enabled = false; return; }

            // Get important components
            collectableManager = GetComponent<CollectableManager>();
            deathManager = GetComponent<DeathManager>();
            if (collectableManager == null || deathManager == null) { UnityEngine.Debug.LogError($"[ERROR] {name} needs a CollectableManager and a DeathManager for rewards."); enabled = false; return; }
            if (!humanControlled) FindInputProvider();

            // Get initial state parameters
            stateParameters = new StateParameters
            {
                player = GetComponent<Rigidbody>(),
                radius = trainer.RayCastRadius,
                edgeCount = trainer.RayCastCount,
                levelResetter = null, // Rounds are reset by reloading the map
                collectableManager = collectableManager,
                deathManager = deathManager,
                envLayerMask = LayerMask.GetMask("Ground", "Hazard"),
                stage = this.stage,
                shapingScale = defaultShapingScale
            };

            exploration = new ExplorationBonus(explorationCellSize);
            explorationBeta = defaultExplorationBeta;

            // Empty controller input
            lastControllerInput = new ControllerInput() {movement = Vector2.zero, buttonA = false};

            trainer.Register(this); // Calls BeginEpisode
        }

        // Walks up from this character's parent to the AI Input Provider object and takes its input receiver
        private void FindInputProvider()
        {
            if (providerSetInCode && inputProvider != null) return;
            bool presetIsCorrect = inputProvider != null && (string.IsNullOrEmpty(inputProviderName) || inputProvider.name.StartsWith(inputProviderName));
            if (presetIsCorrect) return;
            inputProvider = null;

            Transform current = transform.parent; // Skip this object, its own receivers (e.g. Core) aren't the provider
            while (current != null)
            {
                bool nameMatches = string.IsNullOrEmpty(inputProviderName) || current.name.StartsWith(inputProviderName);
                if (nameMatches)
                {
                    foreach (MonoBehaviour component in current.GetComponents<MonoBehaviour>())
                    {
                        if (component is IControllerInputReceiver)
                        {
                            inputProvider = component;
                            return;
                        }
                    }
                    if (!missingReceiverLogged)
                    {
                        UnityEngine.Debug.LogError($"[ERROR] Found {current.name} but none of its components implement IControllerInputReceiver.");
                        LogInputProviderSearch();
                        missingReceiverLogged = true;
                    }
                    return;
                }
                current = current.parent;
            }
        }

        // Prints every object above this character and what its components implement
        private void LogInputProviderSearch()
        {
            string report = $"[INFO] Input provider search from {name}:";
            Transform current = transform;
            while (current != null)
            {
                report += $"\n  {current.name}";
                foreach (MonoBehaviour component in current.GetComponents<MonoBehaviour>())
                {
                    if (component == null) { report += "\n    [Missing Script]"; continue; }
                    string interfaces = string.Join(", ", System.Array.ConvertAll(component.GetType().GetInterfaces(), i => i.FullName));
                    report += $"\n    {component.GetType().FullName} ({(component is IControllerInputReceiver ? "IS receiver" : "not receiver")}) implements: {interfaces}";
                }
                current = current.parent;
            }
            UnityEngine.Debug.Log(report);
        }

        // For code that spawns characters itself (e.g. RoundManager): call right after Instantiate, before Start runs
        public void SetInputProvider(MonoBehaviour provider)
        {
            inputProvider = provider;
            providerSetInCode = provider != null;
        }

        public void SetHumanControlled(bool human)
        {
            humanControlled = human;
        }

        public void OnDestroy()
        {
            if (trainer == null) return;
            // In the real game a round ends by unloading the map, so survivors are destroyed mid-episode: report what they did
            if (!Finished && elapsedSteps > 0 && trainer.Ready) trainer.ReportEpisode(episodeReward, elapsedSteps, episodeCoins, episodeKills, IsDead, RoundEndReason.StepCap, humanControlled);
            trainer.Unregister(this);
        }

        // A human player's input, as their input provider sends it to the character
        public void InputControls(ref ControllerInput input, ref ControllerDelta delta)
        {
            if (humanControlled) humanInput = input;
        }

        public void RecordHumanInput(ControllerInput input)
        {
            humanInput = input;
        }

        // The player's stick and jump in the agent's action format. The stick is kept inside (-1, 1) because the policy's
        // actions come out of a tanh, which never reaches +-1 exactly
        private float[] HumanAction()
        {
            const float limit = 0.999f;
            return new float[]
            {
                Mathf.Clamp(humanInput.movement.x, -limit, limit),
                Mathf.Clamp(humanInput.movement.y, -limit, limit),
                humanInput.buttonA ? 1f : 0f
            };
        }

        public void BeginEpisode(MapCurriculum.StageSettings settings)
        {
            stageSettings = settings;
            if (exploration != null) exploration.Reset();
            hasPending = false;
            stepReady = false;
            Finished = false;
            elapsedSteps = 0;
            stepsSinceEvent = 0;
            idleSteps = 0;
            hasLastPosition = false;
            chargeLeft = 0f;
            releaseNext = false;
            episodeCoins = 0;
            episodeKills = 0;
            episodeReward = 0;

            if (settings == null) return;
            stateParameters.stage = settings.rayStage;
            stateParameters.shapingScale = settings.shapingScale;
            explorationBeta = settings.explorationBeta;
        }

        // Observe the next state and score the previous action, nothing is saved yet
        public void Observe()
        {
            stepReady = false;
            if (Finished) return;
            elapsedSteps++;

            // Observe current state
            State currentState = ObservationManager.GetState(stateParameters);
            obs = ObservationManager.TranslateState(currentState);
            if (!sizeMismatchLogged && obs.Count != trainer.Layout.RawSize)
            {
                UnityEngine.Debug.LogError($"[ERROR] {name} observation has {obs.Count} values, SACTrainer's layout expects {trainer.Layout.RawSize} ({trainer.Layout}).");
                sizeMismatchLogged = true;
            }

            if (!hasPending)
            {
                float ground = ObservationManager.GetGroundHeight(stateParameters);
                stateParameters.baseElevation = float.IsNaN(ground) ? transform.position.y : ground;
                rewardBuffer = ObservationManager.GetRewardBuffer(stateParameters, elapsedSteps);
                if (float.IsNaN(rewardBuffer.elevation)) rewardBuffer.elevation = stateParameters.baseElevation;
                return;
            }

            // Score previous state
            (float reward, RewardBuffer newRewardBuffer, bool died, bool coinCollected, int kills, bool powerupCollected, int splits) = ObservationManager.CalculateReward(rewardBuffer, stateParameters, trainer.Rewards, elapsedSteps);
            rewardBuffer = newRewardBuffer;
            // Sparse event series, one point per event, readable however long the run gets
            if (coinCollected) trainer.Metrics.Add("coin", reward, "[SAC] Reward Events");
            if (powerupCollected) trainer.Metrics.Add("powerup", reward, "[SAC] Reward Events");
            if (kills > 0) trainer.Metrics.Add("kill", reward, "[SAC] Reward Events");
            if (splits > 0) trainer.Metrics.Add("split", reward, "[SAC] Reward Events");
            if (died) trainer.Metrics.Add("death", reward, "[SAC] Reward Events");
            trainer.Metrics.Add("Environment Reward", reward);

            float bonus = IsDead ? 0f : exploration.Visit(transform.position, explorationBeta);
            trainer.Metrics.Add("Exploration Bonus", bonus);

            if (coinCollected) // TODO: Make more dynamic/fix in general
            {
                episodeCoins++;
                // The collected coin can still show this frame, blank the high-coin features
                int coinEnd = ObservationLayout.CoinStart + ObservationLayout.CoinFeatures;
                for (int k = ObservationLayout.CoinStart; k < coinEnd && k < obs.Count; k++) obs[k] = 0;
            }
            episodeKills += kills;

            stepsSinceEvent = (coinCollected || powerupCollected || kills > 0) ? 0 : stepsSinceEvent + 1;
            stepReward = reward + bonus;
            stepDied = died || IsDead;
            stepToSubBuffer = coinCollected || powerupCollected || kills > 0 || splits > 0 || stepDied;
            stepReady = true;
        }

        // Save the sample now that the round outcome is known
        public void Commit(RoundEndReason reason, bool lastStandingNow)
        {
            if (Finished) return;

            if (stepReady)
            {
                float reward = stepReward;
                if (!stepDied && lastStandingNow) reward += trainer.Rewards.lastStanding;
                if (!stepDied && reason == RoundEndReason.Complete) reward += trainer.Rewards.completion;

                bool done = stepDied || reason == RoundEndReason.Complete || reason == RoundEndReason.NoSurvivors;

                Sample sample = new()
                {
                    translatedState_t = pendingState,
                    action_t = pendingAction,
                    reward = reward * trainer.RewardScale,
                    translatedState_t_plus_1 = obs,
                    done = done
                };
                trainer.AddSample(sample, stepToSubBuffer || done || lastStandingNow);
                episodeReward += reward;

                if (debug && done) UnityEngine.Debug.Log($"[INFO] {name} done sample: reward {reward}, died {stepDied}, reason {reason}");
            }

            if (IsDead || reason != RoundEndReason.None)
            {
                Finish(reason);
            }
            else if (stepReady && stepDied)
            {
                // Respawn mode (DeathManager.eliminateOnDeath off), close the episode and keep playing
                trainer.ReportEpisode(episodeReward, elapsedSteps, episodeCoins, episodeKills, true, reason, humanControlled);
                BeginEpisode(stageSettings);
            }
        }

        // One inference pass of the shared policy
        public void Act()
        {
            if (Finished) return;

            // A human plays this character: record what they did, don't touch the controls
            if (humanControlled)
            {
                pendingState = obs;
                pendingAction = HumanAction();
                hasPending = true;
                return;
            }

            // Run Inference
            float[] action = trainer.SampleAction(obs);

            // Huddling next to an enemy with nothing happening: sometimes force a jump. It's stored below as the action taken
            float huddleChance = trainer.GameplayMode ? huddleJumpChanceInGame : huddleJumpChance;
            if (huddleChance > 0f && stepsSinceEvent >= huddleQuietSteps && UnityEngine.Random.value < huddleChance)
            {
                float enemy = ExoInterface.GetRawDistanceToClosestEnemy(stateParameters.player);
                if (enemy > 0f && enemy < huddleDistance) StartChargedJump();
            }

            if (gameplayAssist && trainer.GameplayMode) ApplyGameplayAssist(action);
            ApplyChargedJump(action);

            // Connect to Input Provider
            ControllerInput input = Mediator.GetControllerInputVerbose(action[0], action[1], action[2] > 0.5f);
            ControllerDelta delta = Mediator.GetInputDelta(ref lastControllerInput, ref input);
            if (inputReceiver == null) FindInputProvider();
            if (inputReceiver == null)
            {
                if (!missingReceiverLogged)
                {
                    UnityEngine.Debug.LogError($"[ERROR] {name} has no IControllerInputReceiver on itself or any parent.");
                    LogInputProviderSearch();
                }
                missingReceiverLogged = true;
            }
            else inputReceiver.InputControls(ref input, ref delta);
            lastControllerInput = input;

            UnityEngine.Vector3 line = new UnityEngine.Vector3(input.movement.x, 0f, input.movement.y);
            UnityEngine.Debug.DrawLine(transform.position, transform.position + line, Color.green, 0f);

            // Remember state
            pendingState = obs;
            pendingAction = action;
            hasPending = true;
        }

        // 1. Keep the model's direction but move with intent (no creeping)
        // 2. Idle for a while (standing still, or sitting in a corner): steer toward the nearest enemy, or the nearest coin
        //    when no enemy is alive, and sometimes jump once close to an enemy
        private void ApplyGameplayAssist(float[] action)
        {
            Vector2 stick = new Vector2(action[0], action[1]);
            float magnitude = stick.magnitude;
            if (minStick > 0f && magnitude > 0.05f && magnitude < minStick) stick = stick / magnitude * minStick;

            Vector3 position = transform.position;
            float speed = 0f;
            if (hasLastPosition && Time.deltaTime > 0f)
            {
                Vector3 moved = position - lastPosition;
                moved.y = 0f;
                speed = moved.magnitude / Time.deltaTime;
            }
            lastPosition = position;
            hasLastPosition = true;
            idleSteps = speed < idleSpeed ? idleSteps + 1 : 0;

            if (idleSteps >= idleStepsBeforeAssist && TryGetAssistTarget(position, out Vector3 target, out bool targetIsEnemy))
            {
                Vector3 toTarget = target - position;
                Vector2 direction = new Vector2(toTarget.x, toTarget.z);
                float distance = direction.magnitude;
                if (distance > 0.01f)
                {
                    stick = Vector2.Lerp(stick, direction / distance, assistBlend);
                    if (stick.sqrMagnitude > 0.0001f && stick.magnitude < minStick) stick = stick.normalized * minStick;
                }
                if (targetIsEnemy && distance < assistJumpRange && UnityEngine.Random.value < assistJumpChance) StartChargedJump();
            }

            const float limit = 0.999f; // Same range as the policy's tanh output
            action[0] = Mathf.Clamp(stick.x, -limit, limit);
            action[1] = Mathf.Clamp(stick.y, -limit, limit);
        }

        private void StartChargedJump()
        {
            if (chargeLeft > 0f || releaseNext) return; // One jump at a time
            chargeLeft = jumpChargeSeconds;
        }

        // While a forced jump charges, the button stays down (and the assist keeps steering at the target); then one released step
        // The action stored for learning is this held or released button, i.e. what the character really did
        private void ApplyChargedJump(float[] action)
        {
            if (chargeLeft > 0f)
            {
                action[2] = 1f;
                chargeLeft -= Mathf.Max(Time.deltaTime, 1e-4f);
                if (chargeLeft <= 0f) releaseNext = true;
            }
            else if (releaseNext)
            {
                action[2] = 0f;
                releaseNext = false;
            }
        }

        // Nearest live enemy (another team or unassigned), else the nearest coin still in play
        private bool TryGetAssistTarget(Vector3 from, out Vector3 target, out bool isEnemy)
        {
            target = from;
            isEnemy = false;
            int ownTeam = CellId;
            Rigidbody ownBody = stateParameters.player;
            float best = float.MaxValue;
            foreach (BigCharacter character in BigCharacter.Instance)
            {
                if (character == null || !character.IsAlive || character.Body == ownBody || character.gameObject == gameObject) continue;
                int team = character.Death != null ? character.Death.cellId : -1;
                if (ownTeam >= 0 && team == ownTeam) continue; // Teammate or own split clone
                float d = (character.transform.position - from).sqrMagnitude;
                if (d < best) { best = d; target = character.transform.position; isEnemy = true; }
            }
            if (isEnemy) return true;

            foreach (BigCoin coin in BigCoin.Instance)
            {
                if (coin == null || !coin.gameObject.activeInHierarchy) continue;
                float d = (coin.transform.position - from).sqrMagnitude;
                if (d < best) { best = d; target = coin.transform.position; }
            }
            return best < float.MaxValue;
        }

        private void Finish(RoundEndReason reason)
        {
            Finished = true;
            trainer.ReportEpisode(episodeReward, elapsedSteps, episodeCoins, episodeKills, IsDead, reason, humanControlled);
            if (humanControlled) return; // Never touch a player's controls

            // Release the controls so survivors stand still while the next map loads
            ControllerInput input = new ControllerInput() {movement = Vector2.zero, buttonA = false};
            ControllerDelta delta = Mediator.GetInputDelta(ref lastControllerInput, ref input);
            if (inputReceiver != null) inputReceiver.InputControls(ref input, ref delta);
            lastControllerInput = input;
        }
    }
}