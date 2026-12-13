using UnityEngine;
using System.Collections.Generic;
using AI.Observation;
using AI.Saving;

namespace AI.Controller
{
    // Per-character half of the shared SAC learner, goes on the clonePlayer prefab
    // Holds no model, SACTrainer calls Observe -> Commit -> Act on every agent once per frame
    [RequireComponent(typeof(Rigidbody))]
    public class SACAgent : MonoBehaviour
    {
        [SerializeField] private bool debug = false;

        // Input handling and state translation
        [SerializeField] private MonoBehaviour inputProvider;
        [SerializeField] private string inputProviderName = "AI Input Provider";
        private IControllerInputReceiver inputReceiver => inputProvider as IControllerInputReceiver;
        private ControllerInput lastControllerInput;
        private bool missingReceiverLogged = false;
        private bool sizeMismatchLogged = false;
        [SerializeField] private int stage = 2; // Used when no curriculum stage is active
        [SerializeField] private float defaultShapingScale = 2f;
        [SerializeField] private float defaultExplorationBeta = 0f;
        [SerializeField] private float explorationCellSize = 1f;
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

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            trainer = SACTrainer.Instance;
            if (trainer == null) { UnityEngine.Debug.LogError($"[ERROR] {name} has no SACTrainer in the scene."); enabled = false; return; }

            // Get important components
            collectableManager = GetComponent<CollectableManager>();
            deathManager = GetComponent<DeathManager>();
            if (collectableManager == null || deathManager == null) { UnityEngine.Debug.LogError($"[ERROR] {name} needs a CollectableManager and a DeathManager for rewards."); enabled = false; return; }
            FindInputProvider();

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
                            // UnityEngine.Debug.Log($"[INFO] {name} input provider set to {component.GetType().Name} on {current.name}");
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

        public void SetInputProvider(MonoBehaviour provider)
        {
            inputProvider = provider;
        }

        public void OnDestroy()
        {
            if (trainer != null) trainer.Unregister(this);
        }

        public void BeginEpisode(MapCurriculum.StageSettings settings)
        {
            stageSettings = settings;
            if (exploration != null) exploration.Reset();
            hasPending = false;
            stepReady = false;
            Finished = false;
            elapsedSteps = 0;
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
                for (int k = 5; k <= 8 && k < obs.Count; k++) obs[k] = 0;
                // The collected coin can still show this frame, blank the high-coin features
                int coinEnd = ObservationLayout.CoinStart + ObservationLayout.CoinFeatures;
                for (int k = ObservationLayout.CoinStart; k < coinEnd && k < obs.Count; k++) obs[k] = 0;
            }
            episodeKills += kills;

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
                trainer.ReportEpisode(episodeReward, elapsedSteps, episodeCoins, episodeKills, true, reason);
                BeginEpisode(stageSettings);
            }
        }

        // One inference pass of the shared policy
        public void Act()
        {
            if (Finished) return;

            // Run Inference
            float[] action = trainer.SampleAction(obs);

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

        private void Finish(RoundEndReason reason)
        {
            Finished = true;
            trainer.ReportEpisode(episodeReward, elapsedSteps, episodeCoins, episodeKills, IsDead, reason);

            // Release the controls so survivors stand still while the next map loads
            ControllerInput input = new ControllerInput() {movement = Vector2.zero, buttonA = false};
            ControllerDelta delta = Mediator.GetInputDelta(ref lastControllerInput, ref input);
            if (inputReceiver != null) inputReceiver.InputControls(ref input, ref delta);
            lastControllerInput = input;
        }
    }
}
