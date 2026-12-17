using UnityEngine;
using AI.Calculation;
using System.Collections.Generic;
using Unity.Collections;
using AI.Observation;
using AI.Saving;
using System;
using System.IO;

namespace AI.Controller
{
    // One shared SAC learner for every agent in the scene (replaces the per-agent SAC component)
    // Each frame: N observations -> round check -> N samples into one buffer -> N inference passes -> one slice of the minibatch backward pass
    //
    // Model input = [base observation][emb(own powerups)][emb(teammate powerups)][emb(opponent powerups)]
    // The three embeddings come from one shared "powerup head" (multi-hot -> 2-3 values). The head is trained by the critics'
    // TD loss (like a shared encoder in SAC-AE / DrQ) and, optionally, by the actor loss. Its EMA copy feeds the target critics.
    [DefaultExecutionOrder(-50)]
    public class SACTrainer : MonoBehaviour
    {
        public static SACTrainer Instance { get; private set; }

        [SerializeField] private bool debug = false;
        [SerializeField] private bool diagnosisMode = true;
        [SerializeField] private bool basicTracking = true;
        [SerializeField] private int updatesPerDiagnosis = 50;
        [SerializeField] private MetricsLog metricsLog;

        // Model specification, initialization, and training parameters
        [SerializeField] private ModelSpecAsset modelSpec;
        [SerializeField] private string weightsDirectory = "Assets/Main/Model Weights";
        private SubModel policy;
        private SubModel joystickHead;
        private SubModel buttonHead;
        private SubModel QFunction1;
        private SubModel QFunction2;
        private SubModel QTarget1;
        private SubModel QTarget2;
        private SubModel powerupHead;
        private SubModel powerupTarget;
        private bool loaded = true;
        private bool modelsReady = false;
        private bool shutDown = false;
        private string loadedVersion;
        [SerializeField] private float rewardScale = 1f;

        private float tau = 0.5f; // Soft bernoulli temperature
        private float alpha = 0.2f; // Entropy coefficient
        private float gamma = 0.95f; // Discount factor for future rewards
        private int replayBufferSize = 1000; // Size of the replay buffer
        private int batchSize = 64; // Size of the mini-batch for gradient updates
        [SerializeField] private bool training = true;
        private float logAlpha = 0;
        [SerializeField] private float alphaLR = 0.001f;
        [Tooltip("Used whenever the current curriculum stage doesn't override it.")]
        [SerializeField] private float targetEntropy = -3f;
        [Tooltip("Updates over which the target entropy moves to a new stage's value. 0 = switch at once.")]
        [SerializeField, Min(0)] private int targetEntropyRampUpdates = 2000;
        [SerializeField] private float minAlpha = 0.02f;
        [SerializeField] private bool learnAlpha = true;
        [SerializeField] private float targetUpdateRate = 0.005f; // Exponential moving average coefficient for the target Q functions

        // Guards against critic divergence (Q values running away from what the rewards allow)
        [Header("Stability guards")]
        [Tooltip("Largest alpha can grow. Without a cap, alpha keeps climbing once the policy saturates and can't regain entropy.")]
        [SerializeField] private float maxAlpha = 1f;
        [Tooltip("Huber-style clip on the critic's TD error per sample (|Q - target|). 0 = off.")]
        [SerializeField] private float tdErrorClip = 10f;
        [Tooltip("Bootstrapped targets are clamped to +/- this. Should sit above any value the rewards can produce (about max |reward| / (1 - gamma)). 0 = off.")]
        [SerializeField] private float maxAbsValue = 500f;
        private int tdClipped, valueClipped, guardSamples;
        private bool divergenceWarned = false;

        // Observation (shared by every agent, the networks' input sizes are derived from it)
        [Header("Observation")]
        [SerializeField] private int rayCastRadius = 10;
        [SerializeField] private int rayCastCount = 8;
        [Tooltip("Length of each powerup multi-hot vector. The last slot catches powerups that don't fit.")]
        [SerializeField, Min(1)] private int powerupSlots = 8;
        [Tooltip("Powerup names in slot order (matched case-insensitively against the pickup object's name). Others get the next free slot.")]
        [SerializeField] private List<string> knownPowerups = new();
        [Tooltip("Also train the powerup head through the actor loss. Off = only the critics train it and the actor reads it as a fixed input.")]
        [SerializeField] private bool actorTrainsPowerupHead = false;
        private const string powerupHeadName = "powerup head";
        private bool usePowerupHead = false;
        private ObservationLayout layout;
        private bool recordActivity = false;
        private bool Recording => trackPlasticity || continual.continualBackprop;

        // Minibatch splitting
        [Tooltip("Frames a single minibatch is spread across. 1 = whole minibatch and update in one frame, K = ceil(batchSize / K) samples per frame and the update on frame K + 1.")]
        [SerializeField, Min(1)] private int framesPerUpdate = 1;
        private List<Sample> miniBatch;
        private int batchCursor = 0;
        private bool updatePending = false;
        private float logAlphaGradAccum = 0;
        private bool diagnoseNow = false;
        private int updateCount = 0;
        private float currentTargetEntropy;
        private float entropyRampFrom, entropyRampTo;
        private int entropyRampProgress;
        private bool targetEntropyInitialized = false;

        // Replay buffer
        private ReplayBuffer buffer;
        private ReplayBuffer subBuffer;
        private int[] shuffleIndices = new int[0];
        private int[] shuffleSubIndices = new int[0];
        private readonly HashSet<int> drawnIndices = new();
        [SerializeField] private int bufferFillLevel = 100;
        [SerializeField, Range(0f, 1f)] private float subBufferProportion = 0.15f; // Proportion of each minibatch taken from the sub buffer
        [Header("Recency bias")]
        [Tooltip("Share of main-buffer draws taken by age instead of uniformly. 0 = uniform sampling.")]
        [SerializeField, Range(0f, 1f)] private float recencyMix = 0.5f;
        [Tooltip("Age, in samples, at which a recency draw is half as likely as the newest sample (exponential in age).")]
        [SerializeField, Min(1f)] private float recencyHalfLife = 10000f;
        [SerializeField] private bool loadReplayBuffer = true;
        [SerializeField] private bool saveReplayBuffer = true;
        [SerializeField] private string replayDirectory = "Assets/Main/Replay Buffers";
        [SerializeField] private string replayLoadVersion = "";
        [SerializeField] private int checkpointEveryNUpdates = 0; // 0 means only save on exit
        [SerializeField] private bool saveMetrics = true;
        [SerializeField] private bool continueMetrics = false;
        [SerializeField] private string metricsDirectory = "Assets/Main/Metrics";
        [Tooltip("Save alpha, the update count, the target entropy ramp, the curriculum's progress, and the continual learning state with each checkpoint.")]
        [SerializeField] private bool saveTrainerState = true;
        [Tooltip("Restore that state when the weights load. Off = alpha from SAC.asset, update count 0, empty SI importance.")]
        [SerializeField] private bool loadTrainerState = true;
        private const int trainerStateMagic = 0x53524E54;
        private const int trainerStateFormat = 1;
        private const int actionSize = 3; // dir1, dir2, button

        // Continual learning
        [Header("Continual learning")]
        [SerializeField] private ContinualLearningSettings continual = new();
        [Tooltip("Log dead / dormant units, ranks, and weight magnitude every diagnosis (cheap, independent of basicTracking).")]
        [SerializeField] private bool trackPlasticity = true;
        private ContinualLearner clPolicy, clJoystick, clButton, clQ1, clQ2, clPowerup;

        // Agents and rounds
        [SerializeField] private RewardWeights rewardWeights = new();
        [SerializeField] private MapCurriculum curriculum;
        private IRoundDriver rounds; // The curriculum in training, GameplayRounds in the real game
        private List<SACAgent> agents = new();
        private List<SACAgent> stepAgents = new();

        // Real game: shipped weights are read from StreamingAssets, nothing is written back there, and the CPUs act
        // with a separate "live" copy of the actor while OnlineLearning trains and checks the main one
        [Header("Real game")]
        [Tooltip("On in the game scene. Weights load from StreamingAssets/<Weights Directory's last folder>, and replay buffers, metrics, " +
            "trainer state, and weights are never saved there. OnlineLearning keeps what is learned in the player's save folder.")]
        [SerializeField] private bool gameplayMode = false;
        private bool useLiveModels = false;
        private bool actDeterministic = false;
        private SubModel livePolicy, liveJoystick, liveButton, livePowerup;
        private readonly Dictionary<string, float> baseLearningRates = new();
        private float baseAlphaLR;

        // OnlineLearning hooks
        public Func<bool> UpdateGate;          // Asked before each new minibatch; false = wait
        public event Action UpdateApplied;     // After each gradient update
        public event Action<EpisodeReport> EpisodeReported;
        public event Action ShuttingDown;      // Before the networks are freed
        private int healthSamples, healthTDClipped, healthValueClipped, healthUpdates;
        private double healthValueSum, healthEntropySum;

        public RewardWeights Rewards => rewardWeights;
        public MetricsLog Metrics => metricsLog;
        public float RewardScale => rewardScale;
        public int BufferCount => buffer != null ? buffer.Count() : 0;
        public int UpdateCount => updateCount;
        public int RayCastRadius => rayCastRadius;
        public int RayCastCount => rayCastCount;
        public ObservationLayout Layout => layout;
        public float CurrentTargetEntropy => currentTargetEntropy;
        public bool Ready => modelsReady && !shutDown;
        public bool GameplayMode => gameplayMode;
        public bool Training { get => training; set => training = value; }
        public float Alpha => alpha;
        public float MaxAlpha => maxAlpha;
        public string Version => policy.version;
        public string LoadedVersion => loadedVersion;

        // Awake instead of Start so the models exist before any agent registers
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;

            GetParameters();
            logAlpha = Mathf.Log(Mathf.Max(alpha, 1e-6f));
            if (metricsLog == null) metricsLog = ScriptableObject.CreateInstance<MetricsLog>(); // Never null, the agents log into it
            metricsLog.metrics.Clear();

            if (gameplayMode)
            {
                // The shipped files are read-only: no buffers, metrics, checkpoints, or weights get written back
                string folder = System.IO.Path.GetFileName(weightsDirectory.TrimEnd('/', '\\'));
                weightsDirectory = $"{Application.streamingAssetsPath}/{folder}";
                loadReplayBuffer = saveReplayBuffer = false;
                saveMetrics = continueMetrics = false;
                saveTrainerState = false;
                checkpointEveryNUpdates = 0;
                UnityEngine.Debug.Log($"[INFO] Gameplay mode: loading the shipped model from {weightsDirectory}");
            }

            if (curriculum == null && !gameplayMode) curriculum = FindFirstObjectByType<MapCurriculum>();
            if (curriculum != null)
            {
                rounds = curriculum;
                curriculum.MapChanged += OnMapChanged;
                curriculum.StageChanged += OnStageChanged;
            }
            else
            {
                foreach (MonoBehaviour behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    if (behaviour is IRoundDriver driver) { rounds = driver; break; }
            }
            if (rounds == null) UnityEngine.Debug.LogError("[ERROR] No MapCurriculum (training) or GameplayRounds (real game) found, agents will never act.");

            // Observation layout decides every input size
            string specVersion = modelSpec.Versioning.Value;
            PowerupVocabulary.Configure(powerupSlots, knownPowerups);
            PowerupVocabulary.Load($"{weightsDirectory}/powerup_vocab_{specVersion}.json");
            usePowerupHead = SubModel.SpecHas(modelSpec, powerupHeadName);
            int embeddingSize = powerupSlots; // Without a head the multi-hot vectors go straight in
            if (usePowerupHead)
            {
                powerupHead = CreateModel(powerupHeadName, powerupSlots, "");
                powerupTarget = CreateModel(powerupHeadName, powerupSlots, "target_");
                embeddingSize = powerupHead.layerSizes[^1];
            }
            else UnityEngine.Debug.LogWarning($"[WARNING] {modelSpec.name} has no '{powerupHeadName}' architecture, raw powerup vectors are fed to the networks.");
            layout = ObservationLayout.FromRays(rayCastCount, powerupSlots, embeddingSize);
            UnityEngine.Debug.Log($"[INFO] Observation layout: {layout}");

            policy = CreateModel("actor", layout.ModelInputSize, "", scaleOutputLayer: false); // Trunk output is a representation, not an output
            joystickHead = CreateModel("joystick head", -1, "");
            buttonHead = CreateModel("button head", -1, "");
            QFunction1 = CreateModel("critic1", layout.ModelInputSize + actionSize, "");
            QFunction2 = CreateModel("critic2", layout.ModelInputSize + actionSize, "");
            QTarget1 = CreateModel("critic1", layout.ModelInputSize + actionSize, "target_");
            QTarget2 = CreateModel("critic2", layout.ModelInputSize + actionSize, "target_");

            if (joystickHead.layerSizes[0] != policy.layerSizes[^1] || buttonHead.layerSizes[0] != policy.layerSizes[^1])
                UnityEngine.Debug.LogError($"[ERROR] Head inputs ({joystickHead.layerSizes[0]}, {buttonHead.layerSizes[0]}) must match the actor output ({policy.layerSizes[^1]}).");
            if (joystickHead.layerSizes[^1] != 4 || buttonHead.layerSizes[^1] != 1)
                UnityEngine.Debug.LogError("[ERROR] The joystick head needs 4 outputs (mu1, rho1, mu2, rho2) and the button head 1.");

            // Only copy into the targets when starting fresh, loaded targets are kept
            if (!loaded)
            {
                Initialization.CopyWeightsAndBiases(ref QTarget1, ref QFunction1);
                Initialization.CopyWeightsAndBiases(ref QTarget2, ref QFunction2);
                if (usePowerupHead) Initialization.CopyWeightsAndBiases(ref powerupTarget, ref powerupHead);
            }

            string incrementString(string value)
            {
                string[] parts = value.Split('-');
                if (parts.Length < 2 || !int.TryParse(parts[^2], out int secondNumber)) return value;
                secondNumber++;
                parts[^2] = secondNumber.ToString();
                return string.Join('-', parts);
            }
            UnityEngine.Debug.Log($"Loaded = {loaded}");
            loadedVersion = policy.version; // Replay buffer is loaded from the version the weights came from
            if (loaded && training)
            {
                policy.version = incrementString(policy.version);
                buttonHead.version = incrementString(buttonHead.version);
                joystickHead.version = incrementString(joystickHead.version);
                QFunction1.version = incrementString(QFunction1.version);
                QFunction2.version = incrementString(QFunction2.version);
                QTarget1.version = incrementString(QTarget1.version);
                QTarget2.version = incrementString(QTarget2.version);
                if (usePowerupHead)
                {
                    powerupHead.version = incrementString(powerupHead.version);
                    powerupTarget.version = incrementString(powerupTarget.version);
                }
            }

            // Continual learning state, one per trained network (targets follow by EMA)
            clPolicy = new ContinualLearner(policy, continual, "policy", isCritic: false, outputIsHidden: true, scaleOutputLayer: false);
            clJoystick = new ContinualLearner(joystickHead, continual, "joystick head", isCritic: false);
            clButton = new ContinualLearner(buttonHead, continual, "button head", isCritic: false);
            clQ1 = new ContinualLearner(QFunction1, continual, "Q function 1", isCritic: true);
            clQ2 = new ContinualLearner(QFunction2, continual, "Q function 2", isCritic: true);
            if (usePowerupHead) clPowerup = new ContinualLearner(powerupHead, continual, "powerup head", isCritic: true);

            // Initialize Buffer
            buffer = new ReplayBuffer(replayBufferSize);
            subBuffer = new ReplayBuffer(replayBufferSize);
            if (loadReplayBuffer) LoadBuffers();
            if (continueMetrics) LoadMetrics(string.IsNullOrEmpty(replayLoadVersion) ? loadedVersion : replayLoadVersion);
            if (loadTrainerState && loaded) LoadTrainerState(loadedVersion); // The state belongs to the weights it was saved with

            baseLearningRates["policy"] = policy.learningRate;
            baseLearningRates["joystick"] = joystickHead.learningRate;
            baseLearningRates["button"] = buttonHead.learningRate;
            baseLearningRates["q1"] = QFunction1.learningRate;
            baseLearningRates["q2"] = QFunction2.learningRate;
            if (usePowerupHead) baseLearningRates["powerup"] = powerupHead.learningRate;
            baseAlphaLR = alphaLR;
            if (gameplayMode && !loaded) UnityEngine.Debug.LogError($"[ERROR] Gameplay mode, but the shipped model wasn't found in {weightsDirectory}: the CPUs are untrained.");

            modelsReady = true;
        }

        // Builds a model with its input size from the observation layout, loads saved weights when the architecture matches
        private SubModel CreateModel(string specName, int inputSize, string filePrefix, bool scaleOutputLayer = true)
        {
            SubModel model = new SubModel(modelSpec, specName, Allocator.Persistent, inputSize);
            if (debug) UnityEngine.Debug.Log($"Initializing {filePrefix}{specName}: \nLayer Types: {string.Join(", ", model.layerTypes)}, \n Nodes: {string.Join(", ", model.layerSizes)}, \n Weights: {string.Join(", ", model.weightSizes)}");
            string basePath = $"{weightsDirectory}/{filePrefix}{model.name}_{model.version}";
            if (!model.TryLoad($"{basePath}.json", $"{basePath}_weights.json", out string reason))
            {
                Initialization.HeInitialization(ref model, Initialization.BiasConstant, scaleOutputLayer);
                loaded = false;
                UnityEngine.Debug.Log($"[INFO] Initialized {filePrefix}{specName} ({reason})");
            }
            return model;
        }

        // Update is called once per frame
        void Update()
        {
            if (!modelsReady || shutDown) return;

            if (rounds != null && rounds.RoundActive) StepAgents();
            if (training) TrainStep();
        }

        public void Register(SACAgent agent)
        {
            if (agents.Contains(agent)) return;
            agents.Add(agent);
            agent.BeginEpisode(rounds != null ? rounds.Active : null);
        }

        public IReadOnlyList<SACAgent> Agents => agents;

        public void Unregister(SACAgent agent)
        {
            agents.Remove(agent);
        }

        private void StepAgents()
        {
            stepAgents.Clear();
            stepAgents.AddRange(agents);
            if (stepAgents.Count == 0) return;

            // Observe and score the previous action (N observations)
            foreach (SACAgent agent in stepAgents) agent.Observe();

            // Check for end of round (MapCurriculum counts teams itself, this count is its fallback)
            HashSet<int> aliveCells = new();
            int aliveUnassigned = 0;
            foreach (SACAgent agent in stepAgents)
            {
                if (agent.IsDead) continue;
                if (agent.CellId >= 0) aliveCells.Add(agent.CellId); else aliveUnassigned++;
            }
            RoundEndReason reason = rounds.Evaluate(aliveCells.Count + aliveUnassigned);
            bool lastStandingNow = rounds.JustReachedLastStanding;

            // Save to buffer
            foreach (SACAgent agent in stepAgents) agent.Commit(reason, lastStandingNow);

            if (reason != RoundEndReason.None)
            {
                rounds.EndRound(reason);
                return;
            }

            // Run Inference (N forward passes of the same model)
            foreach (SACAgent agent in stepAgents) if (!agent.Finished) agent.Act();

            rounds.Tick();
        }

        #region Model input

        // [base][emb(own)][emb(teammate)][emb(opponent)] from a translated state (raw observation)
        private List<float> ModelInput(List<float> raw, bool useTarget, int extraCapacity = 0)
        {
            List<float> input = new(layout.ModelInputSize + extraCapacity);
            if (raw == null || raw.Count != layout.RawSize)
            {
                UnityEngine.Debug.LogError($"[ERROR] Observation has {raw?.Count} values, the layout expects {layout.RawSize}. Check rayCastCount and powerupSlots.");
                for (int i = 0; i < layout.ModelInputSize; i++) input.Add(0f);
                return input;
            }
            for (int i = 0; i < layout.BaseSize; i++) input.Add(raw[i]);
            for (int group = 0; group < ObservationLayout.PowerupGroups; group++) AppendEmbedding(raw, group, useTarget, input);
            return input;
        }

        // Same input, built with the live copy of the powerup head (what the CPUs act with in the real game)
        private List<float> LiveModelInput(List<float> raw)
        {
            if (!usePowerupHead || raw == null || raw.Count != layout.RawSize) return ModelInput(raw, false);
            List<float> input = new(layout.ModelInputSize);
            for (int i = 0; i < layout.BaseSize; i++) input.Add(raw[i]);
            for (int group = 0; group < ObservationLayout.PowerupGroups; group++)
            {
                livePowerup.ForwardPass(raw.GetRange(layout.PowerupStart(group), layout.PowerupSlots), debug, metricsLog);
                NativeSlice<float> embedding = livePowerup.Output();
                for (int i = 0; i < embedding.Length; i++) input.Add(embedding[i]);
            }
            return input;
        }

        private void AppendEmbedding(List<float> raw, int group, bool useTarget, List<float> destination)
        {
            int start = layout.PowerupStart(group);
            if (!usePowerupHead)
            {
                for (int i = 0; i < layout.PowerupSlots; i++) destination.Add(raw[start + i]);
                return;
            }
            List<float> multiHot = raw.GetRange(start, layout.PowerupSlots);
            if (useTarget)
            {
                powerupTarget.ForwardPass(multiHot, debug, metricsLog);
                NativeSlice<float> embedding = powerupTarget.Output();
                for (int i = 0; i < embedding.Length; i++) destination.Add(embedding[i]);
            }
            else
            {
                powerupHead.ForwardPass(multiHot, debug, metricsLog);
                if (recordActivity) clPowerup.Record(ref powerupHead);
                NativeSlice<float> embedding = powerupHead.Output();
                for (int i = 0; i < embedding.Length; i++) destination.Add(embedding[i]);
            }
        }

        // Pushes d(loss)/d(embedding) from a network's input gradients back through the powerup head, once per group
        // The head is re-run on each group's multi-hot first because a SubModel only keeps its last forward pass
        private void BackpropPowerupHead(List<float> raw, List<float> inputGrads, int numBatches)
        {
            if (!usePowerupHead || inputGrads == null) return;
            int size = layout.EmbeddingSize;
            for (int group = 0; group < ObservationLayout.PowerupGroups; group++)
            {
                int gradStart = layout.EmbeddingStart(group);
                List<float> grads = inputGrads.GetRange(gradStart, size);
                bool any = false;
                foreach (float g in grads) if (g != 0f) { any = true; break; }
                if (!any) continue;

                powerupHead.ForwardPass(raw.GetRange(layout.PowerupStart(group), layout.PowerupSlots), debug, metricsLog);
                powerupHead.BackPass(null, grads, numBatches, debug, metricsLog);
            }
        }

        #endregion

        public float[] SampleAction(List<float> obs)
        {
            // Run Inference, with the live copy when OnlineLearning is checking the trained one before it plays
            float[] modelOutput;
            if (useLiveModels)
            {
                livePolicy.ForwardPass(LiveModelInput(obs), debug, metricsLog);
                List<float> liveOutput = MSC.NativeArrayToList(livePolicy.Output());
                liveJoystick.ForwardPass(liveOutput, debug, metricsLog);
                liveButton.ForwardPass(liveOutput, debug, metricsLog);
                modelOutput = MSC.CombineLists(liveJoystick.Output(), liveButton.Output()).ToArray();
            }
            else
            {
                policy.ForwardPass(ModelInput(obs, false), debug, metricsLog);
                List<float> policyOutput = MSC.NativeArrayToList(policy.Output());
                joystickHead.ForwardPass(policyOutput, debug, metricsLog);
                buttonHead.ForwardPass(policyOutput, debug, metricsLog);
                modelOutput = MSC.CombineLists(joystickHead.Output(), buttonHead.Output()).ToArray();
            }

            // Mean action for play (no jitter), a random draw for training
            if (actDeterministic)
                return new float[] { MathF.Tanh(modelOutput[0]), MathF.Tanh(modelOutput[2]), modelOutput[4] > 0f ? 1f : 0f };

            float dir1 = MathF.Tanh(MSC.RandomGaussian(modelOutput[0], Mathf.Exp(Mathf.Clamp(modelOutput[1], -20, 2))));
            float dir2 = MathF.Tanh(MSC.RandomGaussian(modelOutput[2], Mathf.Exp(Mathf.Clamp(modelOutput[3], -20, 2))));
            bool buttonPress = MSC.RandomBernoulli(1f / (1f + Mathf.Exp(-modelOutput[4])));

            return new float[] { dir1, dir2, buttonPress ? 1f : 0f };
        }

        public void AddSample(Sample sample, bool addToSubBuffer)
        {
            buffer.Add(sample);
            if (addToSubBuffer) subBuffer.Add(sample);
        }

        public void ReportEpisode(float totalReward, int episodeLength, int coins, int kills, bool died, RoundEndReason reason, bool human = false)
        {
            string who = human ? " (players)" : "";
            metricsLog.Add("length", episodeLength, "[SAC] Episode Lengths" + who);
            metricsLog.Add("total reward", totalReward, "[SAC] Episode Metrics" + who);
            metricsLog.Add("coins", coins, "[SAC] Episode Outcomes" + who);
            metricsLog.Add("kills", kills, "[SAC] Episode Outcomes" + who);
            metricsLog.Add("died", died ? 1f : 0f, "[SAC] Episode Outcomes" + who);
            metricsLog.Add("won", (!died && reason == RoundEndReason.Complete) ? 1f : 0f, "[SAC] Episode Outcomes" + who);
            EpisodeReported?.Invoke(new EpisodeReport(totalReward, episodeLength, coins, kills, died, human));
        }

        private void TrainStep()
        {
            // Frame framesPerUpdate + 1, apply the accumulated gradients
            if (updatePending)
            {
                ApplyUpdate();
                return;
            }

            if (miniBatch == null)
            {
                if (buffer.Count() < Mathf.Max(bufferFillLevel, 1)) return;
                if (UpdateGate != null && !UpdateGate()) return;
                miniBatch = GetMiniBatch(subBuffer, subBufferProportion);
                if (miniBatch.Count == 0) {miniBatch = null; return;}

                batchCursor = 0;
                logAlphaGradAccum = 0;
                diagnoseNow = diagnosisMode && updatesPerDiagnosis > 0 && updateCount % updatesPerDiagnosis == 0;
                UpdateTargetEntropy();

                Initialization.ZeroOutWeightAndBiasGrads(ref policy);
                Initialization.ZeroOutWeightAndBiasGrads(ref joystickHead);
                Initialization.ZeroOutWeightAndBiasGrads(ref buttonHead);
                Initialization.ZeroOutWeightAndBiasGrads(ref QFunction1);
                Initialization.ZeroOutWeightAndBiasGrads(ref QFunction2);
                if (usePowerupHead) Initialization.ZeroOutWeightAndBiasGrads(ref powerupHead);

                if (diagnoseNow)
                {
                    float avgReward = Diagnostics.GetAvgReward(ref miniBatch);
                    float rewardVariance = Diagnostics.GetRewardVariance(ref miniBatch, avgReward);
                    float rewardProportion = Diagnostics.GetRewardProportion(ref miniBatch);

                    metricsLog.Add("average", avgReward, "[SAC] Minibatch Reward");
                    metricsLog.Add("variance", rewardVariance, "[SAC] Minibatch Reward");
                    metricsLog.Add("proportion", rewardProportion, "[SAC] Minibatch Reward");
                }
            }

            // Compute this frame's slice of the minibatch
            int numBatches = miniBatch.Count;
            int samplesPerFrame = Mathf.CeilToInt(numBatches / (float)framesPerUpdate);
            int end = Mathf.Min(batchCursor + samplesPerFrame, numBatches);
            for (int i = batchCursor; i < end; i++) {TrainOnSample(miniBatch[i], numBatches);}
            batchCursor = end;

            if (batchCursor >= numBatches)
            {
                if (framesPerUpdate == 1) ApplyUpdate(); // Everything in the same frame
                else updatePending = true; // Update on the next frame
            }
        }

        private void TrainOnSample(Sample sample, int numBatches)
        {
            recordActivity = Recording;

            // Inputs for this sample: current powerup head for the online networks, its EMA copy for the target critics
            List<float> stateInput = ModelInput(sample.translatedState_t, false, actionSize);
            List<float> nextInput = ModelInput(sample.translatedState_t_plus_1, false, actionSize);
            List<float> nextTargetInput = usePowerupHead ? ModelInput(sample.translatedState_t_plus_1, true, actionSize) : nextInput;
            recordActivity = false;

            // Train Q Functions

            // Sample new action from policy at next state
            policy.ForwardPass(nextInput, debug, metricsLog);
            List<float> policyOutput = MSC.NativeArrayToList(policy.Output());
            joystickHead.ForwardPass(policyOutput, debug, metricsLog);
            buttonHead.ForwardPass(policyOutput, debug, metricsLog);
            float[] modelOutput = MSC.CombineLists(joystickHead.Output(), buttonHead.Output()).ToArray();

            float rho_dir1 = modelOutput[1];
            float rho_dir2 = modelOutput[3];
            bool rho_dir1_clamped = rho_dir1 < -20 || rho_dir1 > 2;
            bool rho_dir2_clamped = rho_dir2 < -20 || rho_dir2 > 2;
            float sigma_dir1 = Mathf.Exp(Mathf.Clamp(rho_dir1, -20, 2));
            float sigma_dir2 = Mathf.Exp(Mathf.Clamp(rho_dir2, -20, 2));
            (float u1, float epsilon1) = MSC.ReparameterizedGaussian(modelOutput[0], sigma_dir1);
            float dir1 = MathF.Tanh(u1);
            (float u2, float epsilon2) = MSC.ReparameterizedGaussian(modelOutput[2], sigma_dir2);
            float dir2 = MathF.Tanh(u2);
            float lambda_btn = Mathf.Clamp(modelOutput[4], -20, 20);
            float buttonPress = MSC.SoftBernoulli(lambda_btn, tau);
            float hardPress = buttonPress > 0.5f ? 1f : 0f;

            Check("rho1", rho_dir1); Check("rho2", rho_dir2);
            Check("sigma1", sigma_dir1); Check("sigma2", sigma_dir2);
            Check("u1", u1); Check("u2", u2);
            Check("epsilon1", epsilon1); Check("epsilon2", epsilon2);
            Check("dir1", dir1); Check("dir2", dir2);
            Check("lambda", lambda_btn); Check("button", buttonPress); Check("hard button", hardPress);

            // Evaluate action taken
            var criticInput = MSC.CombineLists(nextTargetInput, new List<float> { dir1, dir2, hardPress });
            QTarget1.ForwardPass(criticInput, debug, metricsLog);
            if (diagnoseNow && diagnosisMode) { metricsLog.Add("[SAC] Target Q Function 1 Output", QTarget1.Output()[0]); }
            QTarget2.ForwardPass(criticInput, debug, metricsLog);
            if (diagnoseNow && diagnosisMode) { metricsLog.Add("[SAC] Target Q Function 2 Output", QTarget2.Output()[0]); }

            int doneMask = sample.done ? 0 : 1;
            float Jacobian_dir1 = 2f * (Mathf.Log(2f) - u1 - MSC.Softplus(-2f * u1));
            float Jacobian_dir2 = 2f * (Mathf.Log(2f) - u2 - MSC.Softplus(-2f * u2));
            float logpi_dir1 = -0.5f * epsilon1 * epsilon1 - rho_dir1 - 0.5f * Mathf.Log(2f * Mathf.PI) - Jacobian_dir1;
            float logpi_dir2 = -0.5f * epsilon2 * epsilon2 - rho_dir2 - 0.5f * Mathf.Log(2f * Mathf.PI) - Jacobian_dir2;
            float p = 1f / (1f + Mathf.Exp(-lambda_btn));
            float logpi_buttonPress = p * Mathf.Log(p + 1e-6f) + (1f - p) * Mathf.Log(1f - p + 1e-6f);
            float logpi = logpi_dir1 + logpi_dir2 + logpi_buttonPress;
            float value = sample.reward + gamma * doneMask * (Mathf.Min(QTarget1.Output()[0], QTarget2.Output()[0]) - alpha * logpi);
            guardSamples++;
            healthSamples++;
            if (maxAbsValue > 0f && Mathf.Abs(value) > maxAbsValue) { value = Mathf.Clamp(value, -maxAbsValue, maxAbsValue); valueClipped++; healthValueClipped++; }
            healthValueSum += value;
            if (diagnoseNow && diagnosisMode) { metricsLog.Add("[SAC] Target Value", value); }

            Check("jacobian1", Jacobian_dir1); Check("jacobian2", Jacobian_dir2);
            Check("logpi dir1", logpi_dir1); Check("logpi dir2", logpi_dir2); Check("logpi button", logpi_buttonPress);
            Check("logpi", logpi);
            Check("sigmoid", p);
            Check("value", value);

            // Train real Q functions

            // Sample new value prediction
            criticInput = MSC.CombineLists(stateInput, sample.action_t);
            QFunction1.ForwardPass(criticInput, debug, metricsLog);
            if (Recording) clQ1.Record(ref QFunction1);
            QFunction2.ForwardPass(criticInput, debug, metricsLog);
            if (Recording) clQ2.Record(ref QFunction2);

            // Update based on estimated value
            float Q1LossGrad = QFunction1.optimizerArgs.lambda * ClipTD(QFunction1.Output()[0] - value);
            float Q2LossGrad = QFunction2.optimizerArgs.lambda * ClipTD(QFunction2.Output()[0] - value);

            Check("Q1LossGrad", Q1LossGrad); Check("Q2LossGrad", Q2LossGrad);

            QFunction1.BackPass(null, Q1LossGrad, numBatches, debug, metricsLog);
            List<float> criticInputGrads = usePowerupHead ? QFunction1.GetInputGrads() : null;
            if (diagnoseNow && diagnosisMode) { metricsLog.Add("[SAC] Q Function 1 Loss Gradient", Q1LossGrad); }

            QFunction2.BackPass(null, Q2LossGrad, numBatches, debug, metricsLog);
            if (usePowerupHead)
            {
                List<float> q2Grads = QFunction2.GetInputGrads();
                for (int j = 0; j < criticInputGrads.Count; j++) criticInputGrads[j] += q2Grads[j];
            }
            if (diagnoseNow && diagnosisMode) { metricsLog.Add("[SAC] Q Function 2 Loss Gradient", Q2LossGrad); }

            // The TD loss trains the powerup head through both critics
            BackpropPowerupHead(sample.translatedState_t, criticInputGrads, numBatches);


            // Train actor

            // Sample new action from policy at this state
            policy.ForwardPass(stateInput, debug, metricsLog);
            if (Recording) clPolicy.Record(ref policy);
            policyOutput = MSC.NativeArrayToList(policy.Output());
            joystickHead.ForwardPass(policyOutput, debug, metricsLog);
            if (Recording) clJoystick.Record(ref joystickHead);
            buttonHead.ForwardPass(policyOutput, debug, metricsLog);
            if (Recording) clButton.Record(ref buttonHead);
            modelOutput = MSC.CombineLists(joystickHead.Output(), buttonHead.Output()).ToArray();

            rho_dir1 = modelOutput[1];
            rho_dir2 = modelOutput[3];
            rho_dir1_clamped = rho_dir1 < -20 || rho_dir1 > 2;
            rho_dir2_clamped = rho_dir2 < -20 || rho_dir2 > 2;
            sigma_dir1 = Mathf.Exp(Mathf.Clamp(rho_dir1, -20, 2));
            sigma_dir2 = Mathf.Exp(Mathf.Clamp(rho_dir2, -20, 2));
            (u1, epsilon1) = MSC.ReparameterizedGaussian(modelOutput[0], sigma_dir1);
            dir1 = MathF.Tanh(u1);
            (u2, epsilon2) = MSC.ReparameterizedGaussian(modelOutput[2], sigma_dir2);
            dir2 = MathF.Tanh(u2);
            lambda_btn = Mathf.Clamp(modelOutput[4], -20, 20);
            p = 1f / (1f + Mathf.Exp(-lambda_btn));
            buttonPress = MSC.SoftBernoulli(lambda_btn, tau);
            hardPress = buttonPress > 0.5f ? 1f : 0f;

            Check("rho1", rho_dir1); Check("rho2", rho_dir2);
            Check("sigma1", sigma_dir1); Check("sigma2", sigma_dir2);
            Check("u1", u1); Check("u2", u2);
            Check("epsilon1", epsilon1); Check("epsilon2", epsilon2);
            Check("dir1", dir1); Check("dir2", dir2);
            Check("lambda", lambda_btn); Check("soft button", buttonPress); Check("hard button", hardPress);

            // Learn alpha
            Jacobian_dir1 = 2f * (Mathf.Log(2f) - u1 - MSC.Softplus(-2f * u1));
            Jacobian_dir2 = 2f * (Mathf.Log(2f) - u2 - MSC.Softplus(-2f * u2));
            logpi_dir1 = -0.5f * epsilon1 * epsilon1 - rho_dir1 - 0.5f * Mathf.Log(2f * Mathf.PI) - Jacobian_dir1;
            logpi_dir2 = -0.5f * epsilon2 * epsilon2 - rho_dir2 - 0.5f * Mathf.Log(2f * Mathf.PI) - Jacobian_dir2;
            p = 1f / (1f + Mathf.Exp(-lambda_btn));
            logpi_buttonPress = p * Mathf.Log(p + 1e-6f) + (1f - p) * Mathf.Log(1f - p + 1e-6f);
            logpi = logpi_dir1 + logpi_dir2 + logpi_buttonPress;

            logAlphaGradAccum += (logpi + currentTargetEntropy);

            // Get the smaller Q prediction
            criticInput = MSC.CombineLists(stateInput, new List<float> { dir1, dir2, hardPress });
            QFunction1.ForwardPass(criticInput, debug, metricsLog);
            QFunction2.ForwardPass(criticInput, debug, metricsLog);
            var chosen = (QFunction1.Output()[0] < QFunction2.Output()[0]) ? QFunction1 : QFunction2;

            chosen.NarrowBackPass(null, 1f, debug, metricsLog);
            List<float> dQda = chosen.GetInputGrads();

            float dmu_dir1 = 2*alpha*dir1 - (dQda[^3] * (1 - dir1*dir1));
            float dmu_dir2 = 2*alpha*dir2 - (dQda[^2] * (1 - dir2*dir2));
            float dlambda_buttonPress = alpha * lambda_btn * p * (1f - p) - dQda[^1] * buttonPress * (1f - buttonPress) / tau;

            float drho_dir1 = rho_dir1_clamped
                ? 0f
                : alpha * (-1 + 2*dir1*sigma_dir1*epsilon1) - (dQda[^3] * (1 - dir1*dir1) * sigma_dir1 * epsilon1);
            float drho_dir2 = rho_dir2_clamped
                ? 0f
                : alpha * (-1 + 2*dir2*sigma_dir2*epsilon2) - (dQda[^2] * (1 - dir2*dir2) * sigma_dir2 * epsilon2);

            // Checks
            Check("dmu1", dmu_dir1); Check("dmu2", dmu_dir2);
            Check("dlambda", dlambda_buttonPress);
            Check("drho1", drho_dir1);
            Check("drho2", drho_dir2);

            // Propagate head gradients
            var joystickGrads = new List<float> { dmu_dir1, drho_dir1, dmu_dir2, drho_dir2 };
            var buttonGrads = new List<float> { dlambda_buttonPress };

            joystickHead.BackPass(null, joystickGrads, numBatches, debug, metricsLog);
            buttonHead.BackPass(null, buttonGrads, numBatches, debug, metricsLog);

            // Connect head gradients to trunk
            List<float> dJoystickdTrunk = joystickHead.GetInputGrads();
            List<float> dButtondTrunk = buttonHead.GetInputGrads();
            var trunkGrads = new List<float>(dJoystickdTrunk.Count);
            for (int j = 0; j < dJoystickdTrunk.Count; j++) trunkGrads.Add(dJoystickdTrunk[j] + dButtondTrunk[j]);

            // Accumulate weight/bias gradients in trunk
            policy.BackPass(null, trunkGrads, numBatches, debug, metricsLog);

            // Optionally let the actor loss shape the powerup embedding too
            if (actorTrainsPowerupHead && usePowerupHead) BackpropPowerupHead(sample.translatedState_t, policy.GetInputGrads(), numBatches);
        }

        private void ApplyUpdate()
        {
            int numBatches = miniBatch != null ? miniBatch.Count : 1;

            // Learn alpha
            if (learnAlpha) logAlpha += alphaLR * (logAlphaGradAccum / numBatches);
            logAlpha = Mathf.Clamp(logAlpha, Mathf.Log(minAlpha), Mathf.Log(Mathf.Max(maxAlpha, minAlpha)));
            alpha = Mathf.Exp(logAlpha);
            metricsLog.Add("alpha", alpha);
            metricsLog.Add("log alpha", logAlpha);
            float entropy = -(logAlphaGradAccum / numBatches - currentTargetEntropy);
            metricsLog.Add("policy entropy", entropy);
            healthEntropySum += entropy;
            healthUpdates++;
            metricsLog.Add("target entropy", currentTargetEntropy);
            if (diagnoseNow && guardSamples > 0) LogGuards();

            UpdateModel(ref QFunction1, clQ1, "Q function 1");
            UpdateModel(ref QFunction2, clQ2, "Q function 2");
            UpdateModel(ref policy, clPolicy, "policy");
            UpdateModel(ref joystickHead, clJoystick, "joystick head");
            UpdateModel(ref buttonHead, clButton, "button head");
            if (usePowerupHead) UpdateModel(ref powerupHead, clPowerup, "powerup head");

            // Continual backprop: generate-and-test after the gradient step. The trunk's output units feed both heads,
            // so their utility uses the heads' input weights and replacing one zeroes those weights
            int replaced = 0;
            replaced += clQ1.StepContinualBackprop(ref QFunction1);
            replaced += clQ2.StepContinualBackprop(ref QFunction2);
            replaced += clJoystick.StepContinualBackprop(ref joystickHead);
            replaced += clButton.StepContinualBackprop(ref buttonHead);
            replaced += clPolicy.StepContinualBackprop(ref policy, new[] { new Consumer(joystickHead, clJoystick), new Consumer(buttonHead, clButton) });
            if (usePowerupHead) replaced += clPowerup.StepContinualBackprop(ref powerupHead);
            if (replaced > 0 && debug) UnityEngine.Debug.Log($"[INFO] Continual backprop replaced {replaced} units at update {updateCount}");

            Initialization.ExponentialMovingAverage(ref QTarget1, ref QFunction1, targetUpdateRate);
            if (diagnoseNow && diagnosisMode && !basicTracking) { RecordLayerActivity(ref QTarget1, "target Q function 1", "SAC", metricsLog); }

            Initialization.ExponentialMovingAverage(ref QTarget2, ref QFunction2, targetUpdateRate);
            if (diagnoseNow && diagnosisMode && !basicTracking) { RecordLayerActivity(ref QTarget2, "target Q function 2", "SAC", metricsLog); }

            if (usePowerupHead) Initialization.ExponentialMovingAverage(ref powerupTarget, ref powerupHead, targetUpdateRate);

            // Primacy bias: soft (shrink & perturb) and hard (last layer) resets, the replay buffer is kept
            int nextUpdate = updateCount + 1;
            bool pastWarmup = nextUpdate >= continual.resetWarmup;
            if (pastWarmup && continual.shrinkPerturbEvery > 0 && nextUpdate % continual.shrinkPerturbEvery == 0) ShrinkAndPerturbAll();
            if (pastWarmup && continual.resetLastLayersEvery > 0 && nextUpdate % continual.resetLastLayersEvery == 0) ResetLastLayers();

            // Forgetting: fixed-interval consolidation (map and stage changes arrive as events)
            if (continual.consolidateOn == ConsolidationTrigger.EveryNUpdates && continual.consolidateEveryNUpdates > 0 && nextUpdate % continual.consolidateEveryNUpdates == 0)
                ConsolidateAll("interval");

            if (diagnoseNow && diagnosisMode && trackPlasticity) LogPlasticity();

            // Cleanup for next minibatch
            miniBatch = null;
            updatePending = false;
            updateCount++;

            if (checkpointEveryNUpdates > 0 && updateCount % checkpointEveryNUpdates == 0) Save();
            UpdateApplied?.Invoke();
        }

        // Target entropy for the current stage (or the inspector value), moved there linearly over targetEntropyRampUpdates
        // The first value is taken as is; later changes, from a promotion or an inspector edit, are ramped
        private float StageTargetEntropy()
        {
            MapCurriculum.StageSettings stage = rounds != null ? rounds.Active : null;
            return (stage != null && stage.overrideTargetEntropy) ? stage.targetEntropy : targetEntropy;
        }

        private void UpdateTargetEntropy()
        {
            float desired = StageTargetEntropy();
            if (!targetEntropyInitialized)
            {
                currentTargetEntropy = entropyRampFrom = entropyRampTo = desired;
                entropyRampProgress = targetEntropyRampUpdates;
                targetEntropyInitialized = true;
                return;
            }
            if (!Mathf.Approximately(desired, entropyRampTo))
            {
                entropyRampFrom = currentTargetEntropy;
                entropyRampTo = desired;
                entropyRampProgress = 0;
                UnityEngine.Debug.Log($"[INFO] Target entropy {entropyRampFrom:F2} -> {desired:F2} over {targetEntropyRampUpdates} updates");
            }
            if (targetEntropyRampUpdates <= 0) { currentTargetEntropy = entropyRampTo; return; }
            entropyRampProgress = Mathf.Min(entropyRampProgress + 1, targetEntropyRampUpdates);
            currentTargetEntropy = Mathf.Lerp(entropyRampFrom, entropyRampTo, entropyRampProgress / (float)targetEntropyRampUpdates);
        }

        // Gradient of the Huber loss: linear past tdErrorClip, so one wild target can't drag the critic
        private float ClipTD(float error)
        {
            if (tdErrorClip <= 0f || Mathf.Abs(error) <= tdErrorClip) return error;
            tdClipped++;
            healthTDClipped++;
            return Mathf.Sign(error) * tdErrorClip;
        }

        // Share of samples clipped since the last diagnosis; a warning once the targets hit the value ceiling
        private void LogGuards()
        {
            float tdShare = tdClipped / (2f * guardSamples); // Two critics per sample
            float valueShare = valueClipped / (float)guardSamples;
            metricsLog.Add("TD error clipped", tdShare, "[SAC] Stability Guards");
            metricsLog.Add("target value clamped", valueShare, "[SAC] Stability Guards");
            if (!divergenceWarned && valueShare > 0.1f)
            {
                UnityEngine.Debug.LogWarning($"[WARNING] {valueShare:P0} of critic targets hit +/-{maxAbsValue} at update {updateCount}: the critic is diverging. Lower the learning rate or roll back.");
                divergenceWarned = true;
            }
            tdClipped = valueClipped = guardSamples = 0;
        }

        private void UpdateModel(ref SubModel model, ContinualLearner learner, string label)
        {
            learner?.BeforeUpdate(ref model);
            model.UpdatePass(debug, metricsLog);
            learner?.AfterUpdate(ref model);
            if (diagnoseNow && diagnosisMode && !basicTracking)
            {
                RecordLayerActivity(ref model, label, "SAC", metricsLog);
                RecordLayerGradActivity(ref model, $"{label} Grad", "SAC", metricsLog);
            }
        }

        #region Online learning support (used by OnlineLearning in the real game)

        // Every network with its weights, targets included. SubModel copies share the NativeArrays, so writes reach the real ones
        private List<(string name, SubModel model, bool trained)> Networks()
        {
            var list = new List<(string, SubModel, bool)>
            {
                ("policy", policy, true), ("joystick", joystickHead, true), ("button", buttonHead, true),
                ("q1", QFunction1, true), ("q2", QFunction2, true), ("q1 target", QTarget1, false), ("q2 target", QTarget2, false)
            };
            if (usePowerupHead) { list.Add(("powerup", powerupHead, true)); list.Add(("powerup target", powerupTarget, false)); }
            return list;
        }

        // The CPUs act with a separate copy of the actor (and powerup head) from here on; PublishToLive refreshes it
        public void EnableLiveModels(bool deterministic)
        {
            actDeterministic = deterministic;
            if (useLiveModels) { PublishToLive(); return; }
            livePolicy = new SubModel(modelSpec, "actor", Allocator.Persistent, layout.ModelInputSize);
            liveJoystick = new SubModel(modelSpec, "joystick head", Allocator.Persistent, -1);
            liveButton = new SubModel(modelSpec, "button head", Allocator.Persistent, -1);
            if (usePowerupHead) livePowerup = new SubModel(modelSpec, powerupHeadName, Allocator.Persistent, powerupSlots);
            useLiveModels = true;
            PublishToLive();
        }

        // Copies the trained actor into the one the CPUs play with
        public void PublishToLive()
        {
            if (!useLiveModels) return;
            Initialization.CopyWeightsAndBiases(ref livePolicy, ref policy);
            Initialization.CopyWeightsAndBiases(ref liveJoystick, ref joystickHead);
            Initialization.CopyWeightsAndBiases(ref liveButton, ref buttonHead);
            if (usePowerupHead) Initialization.CopyWeightsAndBiases(ref livePowerup, ref powerupHead);
        }

        public TrainerSnapshot CaptureSnapshot()
        {
            TrainerSnapshot snapshot = new() { logAlpha = logAlpha };
            foreach (var (name, model, _) in Networks())
            {
                snapshot.weights[name] = model.weights.ToArray();
                snapshot.biases[name] = model.biases.ToArray();
            }
            return snapshot;
        }

        // Puts every network (targets too) and alpha back, clears Adam's moments and any half-built minibatch
        public bool RestoreSnapshot(TrainerSnapshot snapshot)
        {
            if (snapshot == null || !snapshot.Fits(this)) return false;
            foreach (var (name, model, trained) in Networks())
            {
                SubModel m = model;
                snapshot.weights[name].CopyTo(m.weights);
                snapshot.biases[name].CopyTo(m.biases);
                if (trained) Initialization.ResetOptimizerState(ref m);
            }
            // adamStep is a plain struct field, so setting it on the copies above doesn't reach the real models
            policy.adamStep = joystickHead.adamStep = buttonHead.adamStep = QFunction1.adamStep = QFunction2.adamStep = 0;
            if (usePowerupHead) powerupHead.adamStep = 0;
            logAlpha = Mathf.Clamp(snapshot.logAlpha, Mathf.Log(minAlpha), Mathf.Log(Mathf.Max(maxAlpha, minAlpha)));
            alpha = Mathf.Exp(logAlpha);
            miniBatch = null;
            updatePending = false;
            batchCursor = 0;
            TakeHealth(); // Discard stats that belong to the weights just replaced
            return true;
        }

        // Network sizes, so a saved snapshot can be checked against this model before it is used
        public int ParameterCount(string network, bool weights)
        {
            foreach (var (name, model, _) in Networks()) if (name == network) return weights ? model.weights.Length : model.biases.Length;
            return -1;
        }

        public IEnumerable<string> NetworkNames()
        {
            foreach (var (name, _, _) in Networks()) yield return name;
        }

        // Decoupled pull toward an anchor (the shipped weights): w += strength * (anchor - w), trained networks only
        public void PullToward(TrainerSnapshot anchor, float strength)
        {
            if (anchor == null || strength <= 0f) return;
            foreach (var (name, model, trained) in Networks())
            {
                if (!trained) continue;
                NativeArray<float> w = model.weights, b = model.biases;
                float[] aw = anchor.weights[name], ab = anchor.biases[name];
                for (int i = 0; i < w.Length; i++) w[i] += strength * (aw[i] - w[i]);
                for (int i = 0; i < b.Length; i++) b[i] += strength * (ab[i] - b[i]);
            }
        }

        // Learning rates (and alpha's) as a fraction of the SAC.asset values
        public void SetLearningRateScale(float scale)
        {
            policy.learningRate = baseLearningRates["policy"] * scale;
            joystickHead.learningRate = baseLearningRates["joystick"] * scale;
            buttonHead.learningRate = baseLearningRates["button"] * scale;
            QFunction1.learningRate = baseLearningRates["q1"] * scale;
            QFunction2.learningRate = baseLearningRates["q2"] * scale;
            if (usePowerupHead) powerupHead.learningRate = baseLearningRates["powerup"] * scale;
            alphaLR = baseAlphaLR * scale;
        }

        // Turns off everything that deliberately changes weights in big steps: unit replacement, resets, new consolidations
        // SI stays on, still anchored to the importance and weights it was shipped with
        public void UseSafeContinualSettings()
        {
            continual.continualBackprop = false;
            continual.shrinkPerturbEvery = 0;
            continual.resetLastLayersEvery = 0;
            continual.weightDecay = 0f; // OnlineLearning pulls toward the shipped weights instead of toward zero
            continual.consolidateOn = ConsolidationTrigger.Manual;
        }

        // Stats since the last call: guards, mean target value, mean entropy, alpha
        public TrainerHealth TakeHealth()
        {
            TrainerHealth health = new()
            {
                updates = healthUpdates,
                samples = healthSamples,
                tdClipShare = healthSamples > 0 ? healthTDClipped / (2f * healthSamples) : 0f,
                valueClampShare = healthSamples > 0 ? healthValueClipped / (float)healthSamples : 0f,
                meanTargetValue = healthSamples > 0 ? (float)(healthValueSum / healthSamples) : 0f,
                meanEntropy = healthUpdates > 0 ? (float)(healthEntropySum / healthUpdates) : 0f,
                alpha = alpha,
                alphaAtCap = logAlpha >= Mathf.Log(Mathf.Max(maxAlpha, minAlpha)) - 1e-3f,
                criticMeanAbsWeight = MeanAbs(QFunction1.weights) * 0.5f + MeanAbs(QFunction2.weights) * 0.5f,
                nonFinite = !IsFinite(policy.weights) || !IsFinite(QFunction1.weights) || !IsFinite(QFunction2.weights)
            };
            healthSamples = healthTDClipped = healthValueClipped = healthUpdates = 0;
            healthValueSum = healthEntropySum = 0;
            return health;
        }

        // ||w - anchor|| / ||anchor|| over the actor's networks: how far the policy has moved from the shipped one
        public float RelativeDrift(TrainerSnapshot anchor, bool actorOnly = true)
        {
            if (anchor == null) return 0f;
            double diff = 0, norm = 0;
            foreach (var (name, model, trained) in Networks())
            {
                if (!trained || (actorOnly && (name == "q1" || name == "q2"))) continue;
                float[] aw = anchor.weights[name];
                for (int i = 0; i < aw.Length; i++) { double d = model.weights[i] - aw[i]; diff += d * d; norm += (double)aw[i] * aw[i]; }
            }
            return norm > 0 ? (float)Math.Sqrt(diff / norm) : 0f;
        }

        private static float MeanAbs(NativeArray<float> values)
        {
            if (!values.IsCreated || values.Length == 0) return 0f;
            double sum = 0;
            for (int i = 0; i < values.Length; i++) sum += Math.Abs(values[i]);
            return (float)(sum / values.Length);
        }

        private static bool IsFinite(NativeArray<float> values)
        {
            if (!values.IsCreated) return true;
            for (int i = 0; i < values.Length; i++) if (float.IsNaN(values[i]) || float.IsInfinity(values[i])) return false;
            return true;
        }

        #endregion

        #region Continual learning

        private void LogPlasticity()
        {
            clPolicy.LogDiagnostics(ref policy, metricsLog);
            clJoystick.LogDiagnostics(ref joystickHead, metricsLog);
            clButton.LogDiagnostics(ref buttonHead, metricsLog);
            clQ1.LogDiagnostics(ref QFunction1, metricsLog);
            clQ2.LogDiagnostics(ref QFunction2, metricsLog);
            if (usePowerupHead) clPowerup.LogDiagnostics(ref powerupHead, metricsLog);
        }

        private void ShrinkAndPerturbAll()
        {
            clPolicy.ShrinkAndPerturb(ref policy);
            clJoystick.ShrinkAndPerturb(ref joystickHead);
            clButton.ShrinkAndPerturb(ref buttonHead);
            clQ1.ShrinkAndPerturb(ref QFunction1);
            clQ2.ShrinkAndPerturb(ref QFunction2);
            if (usePowerupHead) clPowerup.ShrinkAndPerturb(ref powerupHead);
            metricsLog.Add("shrink & perturb", updateCount, "[SAC] Resets");
            UnityEngine.Debug.Log($"[INFO] Shrink & perturb at update {updateCount}");
        }

        private void ResetLastLayers()
        {
            clJoystick.ResetLastLayer(ref joystickHead);
            clButton.ResetLastLayer(ref buttonHead);
            clQ1.ResetLastLayer(ref QFunction1);
            clQ2.ResetLastLayer(ref QFunction2);
            Initialization.CopyLastLayer(ref QTarget1, ref QFunction1);
            Initialization.CopyLastLayer(ref QTarget2, ref QFunction2);
            metricsLog.Add("last layer reset", updateCount, "[SAC] Resets");
            UnityEngine.Debug.Log($"[INFO] Reset the last layers of the heads and critics at update {updateCount}");
        }

        public void ConsolidateAll(string trigger)
        {
            if (!modelsReady || !continual.synapticIntelligence) return;
            bool any = false;
            any |= clPolicy.Consolidate(ref policy);
            any |= clJoystick.Consolidate(ref joystickHead);
            any |= clButton.Consolidate(ref buttonHead);
            any |= clQ1.Consolidate(ref QFunction1);
            any |= clQ2.Consolidate(ref QFunction2);
            if (usePowerupHead) any |= clPowerup.Consolidate(ref powerupHead);
            if (!any) return;
            metricsLog.Add(trigger, updateCount, "[SAC] SI Consolidations");
            if (debug) UnityEngine.Debug.Log($"[INFO] SI consolidation ({trigger}) at update {updateCount}");
        }

        private void OnMapChanged(int previousMap, int newMap)
        {
            if (continual.consolidateOn == ConsolidationTrigger.MapChange) ConsolidateAll($"map {previousMap} -> {newMap}");
        }

        private void OnStageChanged(int previousStage, int newStage)
        {
            if (continual.consolidateOn == ConsolidationTrigger.StageChange || continual.consolidateOn == ConsolidationTrigger.MapChange)
                ConsolidateAll($"stage {previousStage} -> {newStage}");
        }

        #endregion

        #region Replay sampling

        public List<Sample> GetMiniBatch(ReplayBuffer subBuffer = null, float p = 0f)
        {
            int count = buffer.Count();
            int size = Mathf.Min(batchSize, count);
            int fraction = 0;
            int subCount = 0;
            if (subBuffer != null && p != 0) {subCount = subBuffer.Count(); fraction = Math.Min((int)Math.Round(size * p), subCount); size -= fraction; }
            List<Sample> batch = new List<Sample>();
            if (size == 0 && fraction == 0) return batch;

            // Main buffer: a recencyMix share of draws by age (exponential, newest most likely), the rest uniform, no repeats
            // Uniform replay favors old data generated by long-gone policies; leaning toward recent samples counters the
            // primacy bias, while the uniform share and the event sub buffer keep old situations in rehearsal
            if (recencyMix > 0f && count > 2 * size)
            {
                drawnIndices.Clear();
                float ageSum = 0f;
                int attempts = 0;
                while (drawnIndices.Count < size && attempts < size * 20)
                {
                    attempts++;
                    int index = UnityEngine.Random.value < recencyMix ? count - 1 - RecentAge(count) : UnityEngine.Random.Range(0, count);
                    if (!drawnIndices.Add(index)) continue;
                    batch.Add(buffer.GetSample(index));
                    ageSum += count - 1 - index;
                }
                if (DiagnoseNext()) metricsLog.Add("mean age / buffer size", batch.Count > 0 ? ageSum / batch.Count / count : 0f, "[SAC] Replay Recency");
            }
            else
            {
                // Sample replay buffer uniformally without replacement
                if (shuffleIndices.Length != count)
                {
                    shuffleIndices = new int[count];
                    for (int i = 0; i < count; i++) {shuffleIndices[i] = i;}
                }

                for (int i = 0; i < size; i++)
                {
                    int j = UnityEngine.Random.Range(i, count);
                    (shuffleIndices[i], shuffleIndices[j]) = (shuffleIndices[j], shuffleIndices[i]); // swap places
                    batch.Add(buffer.GetSample(shuffleIndices[i])); // add random sample to minibatch
                }
            }

            // Event sub buffer stays uniform: rare outcomes (coins, kills, deaths) are rehearsed regardless of age
            if (subBuffer != null && fraction != 0)
            {
                if (shuffleSubIndices.Length != subCount)
                {
                    shuffleSubIndices = new int[subCount];
                    for (int i = 0; i < subCount; i++) {shuffleSubIndices[i] = i;}
                }

                for (int i = 0; i < fraction; i++)
                {
                    int j = UnityEngine.Random.Range(i, subCount);
                    (shuffleSubIndices[i], shuffleSubIndices[j]) = (shuffleSubIndices[j], shuffleSubIndices[i]); // swap places
                    batch.Add(subBuffer.GetSample(shuffleSubIndices[i])); // add random sample to minibatch
                }
            }

            return batch;
        }

        // Age from a truncated exponential with the given half-life: P(age) ~ 2^(-age / halfLife), 0 <= age < count
        private int RecentAge(int count)
        {
            float scale = recencyHalfLife / Mathf.Log(2f);
            float maxCdf = 1f - Mathf.Exp(-count / scale);
            float u = Mathf.Clamp(UnityEngine.Random.value, 0f, 0.999999f) * maxCdf;
            float age = -scale * Mathf.Log(1f - u);
            if (float.IsNaN(age) || float.IsInfinity(age)) return count - 1;
            return Mathf.Clamp((int)age, 0, count - 1);
        }

        // GetMiniBatch runs before diagnoseNow is set for the batch it builds
        private bool DiagnoseNext() => diagnosisMode && updatesPerDiagnosis > 0 && updateCount % updatesPerDiagnosis == 0;

        #endregion

        public void GetParameters()
        {
            // TODO: Make more flexible
            alpha = modelSpec.HyperParameters[0].optimizerArgs.alpha;
            gamma = modelSpec.HyperParameters[0].optimizerArgs.gamma;
            tau = modelSpec.HyperParameters[0].optimizerArgs.tau;
            replayBufferSize = modelSpec.HyperParameters[0].ReplayBufferSize;
            batchSize = modelSpec.HyperParameters[0].BatchSize;
        }

        private string BufferPath(string version, string bufferName)
        {
            return $"{replayDirectory}/replay_{bufferName}_{version}.rpb";
        }

        private void LoadBuffers()
        {
            string version = string.IsNullOrEmpty(replayLoadVersion) ? loadedVersion : replayLoadVersion;
            int obsSize = layout.RawSize; // Samples store the raw observation, powerups as multi-hot vectors

            try {
                int n = buffer.Load(BufferPath(version, "main"), obsSize, actionSize);
                UnityEngine.Debug.Log($"[INFO] Loaded {n} samples into the replay buffer from version {version}");
            }
            catch (System.Exception e) { buffer.Clear(); UnityEngine.Debug.LogWarning($"[WARNING] Replay buffer not loaded: {e.Message}"); }

            try {
                int n = subBuffer.Load(BufferPath(version, "sub"), obsSize, actionSize);
                UnityEngine.Debug.Log($"[INFO] Loaded {n} samples into the sub buffer from version {version}");
            }
            catch (System.Exception e) { subBuffer.Clear(); UnityEngine.Debug.LogWarning($"[WARNING] Sub buffer not loaded: {e.Message}"); }
        }

        #region Trainer state

        private string TrainerStatePath(string version) => $"{weightsDirectory}/trainer_state_{version}.bin";

        private ContinualLearner[] Learners() => usePowerupHead
            ? new[] { clPolicy, clJoystick, clButton, clQ1, clQ2, clPowerup }
            : new[] { clPolicy, clJoystick, clButton, clQ1, clQ2 };

        // Everything a resumed run needs beyond weights, optimizer state, and replay buffers
        private void SaveTrainerState()
        {
            try
            {
                string path = TrainerStatePath(policy.version);
                string tempPath = path + ".tmp";
                using (BinaryWriter writer = new BinaryWriter(File.Open(tempPath, FileMode.Create)))
                {
                    writer.Write(trainerStateMagic);
                    writer.Write(trainerStateFormat);

                    writer.Write(logAlpha);
                    writer.Write(updateCount);
                    writer.Write(targetEntropyInitialized);
                    writer.Write(currentTargetEntropy);
                    writer.Write(entropyRampFrom);
                    writer.Write(entropyRampTo);
                    writer.Write(entropyRampProgress);

                    writer.Write(curriculum != null);
                    if (curriculum != null) WriteBlock(writer, curriculum.WriteState);

                    ContinualLearner[] learners = Learners();
                    writer.Write(learners.Length);
                    foreach (ContinualLearner learner in learners)
                    {
                        writer.Write(learner.label);
                        WriteBlock(writer, learner.WriteState);
                    }
                }
                if (File.Exists(path)) File.Delete(path);
                File.Move(tempPath, path);
            }
            catch (System.Exception e) { UnityEngine.Debug.LogError($"[ERROR] Trainer state save failed: {e.Message}"); }
        }

        private void LoadTrainerState(string version)
        {
            string path = TrainerStatePath(version);
            if (!File.Exists(path)) { UnityEngine.Debug.LogWarning($"[WARNING] No trainer state at {path}, alpha, update count, curriculum progress, and SI importance start fresh."); return; }
            try
            {
                using BinaryReader reader = new BinaryReader(File.OpenRead(path));
                if (reader.ReadInt32() != trainerStateMagic) throw new InvalidDataException("not a trainer state file");
                int format = reader.ReadInt32();
                if (format != trainerStateFormat) throw new InvalidDataException($"unknown format {format}");

                logAlpha = Mathf.Max(reader.ReadSingle(), Mathf.Log(minAlpha));
                alpha = Mathf.Exp(logAlpha);
                updateCount = reader.ReadInt32();
                targetEntropyInitialized = reader.ReadBoolean();
                currentTargetEntropy = reader.ReadSingle();
                entropyRampFrom = reader.ReadSingle();
                entropyRampTo = reader.ReadSingle();
                entropyRampProgress = reader.ReadInt32();

                bool curriculumRestored = false;
                if (reader.ReadBoolean())
                {
                    byte[] block = ReadBlock(reader);
                    if (curriculum != null) using (BinaryReader blockReader = new BinaryReader(new MemoryStream(block))) curriculumRestored = curriculum.ReadState(blockReader);
                }

                int learnerCount = reader.ReadInt32();
                Dictionary<string, ContinualLearner> byLabel = new();
                foreach (ContinualLearner learner in Learners()) byLabel[learner.label] = learner;
                List<string> restoredLearners = new();
                for (int i = 0; i < learnerCount; i++)
                {
                    string label = reader.ReadString();
                    byte[] block = ReadBlock(reader);
                    if (!byLabel.TryGetValue(label, out ContinualLearner learner)) continue;
                    using BinaryReader blockReader = new BinaryReader(new MemoryStream(block));
                    if (learner.ReadState(blockReader)) restoredLearners.Add(label);
                    else UnityEngine.Debug.LogWarning($"[WARNING] Continual learning state for {label} doesn't match the network, starting it fresh.");
                }

                UnityEngine.Debug.Log($"[INFO] Trainer state restored from {path}: alpha {alpha:F3}, update {updateCount}, " +
                    $"curriculum {(curriculumRestored ? "resumed" : "not resumed")}, continual learning state for {restoredLearners.Count} networks.");
            }
            catch (System.Exception e) { UnityEngine.Debug.LogWarning($"[WARNING] Trainer state not loaded: {e.Message}"); }
        }

        // Length-prefixed sections, so a section that no longer fits can be skipped without breaking the rest of the file
        private static void WriteBlock(BinaryWriter writer, Action<BinaryWriter> write)
        {
            using MemoryStream stream = new MemoryStream();
            using (BinaryWriter blockWriter = new BinaryWriter(stream, System.Text.Encoding.UTF8, true)) write(blockWriter);
            writer.Write((int)stream.Length);
            writer.Write(stream.ToArray());
        }

        private static byte[] ReadBlock(BinaryReader reader)
        {
            int length = reader.ReadInt32();
            return reader.ReadBytes(length);
        }

        #endregion

        private void SaveMetrics()
        {
            try
            {
                AI.Saving.Directory.CreateDirectoryIfNotExists(metricsDirectory);
                string path = $"{metricsDirectory}/metrics_{policy.version}.json";
                metricsLog.Save(path);
                #if UNITY_EDITOR
                // Write the MetricsLog asset to disk too, play mode changes otherwise stay in memory
                UnityEditor.EditorUtility.SetDirty(metricsLog);
                UnityEditor.AssetDatabase.SaveAssetIfDirty(metricsLog);
                #endif
                UnityEngine.Debug.Log($"[INFO] Saved metrics ({metricsLog.metrics.Count} series) to {path}");
            }
            catch (System.Exception e) { UnityEngine.Debug.LogError($"[ERROR] Metrics save failed: {e.Message}"); }
        }

        private void LoadMetrics(string version)
        {
            string path = $"{metricsDirectory}/metrics_{version}.json";
            try
            {
                metricsLog.Load(path);
                UnityEngine.Debug.Log($"[INFO] Continuing metrics from {path} ({metricsLog.metrics.Count} series)");
            }
            catch (System.Exception e) { UnityEngine.Debug.LogWarning($"[WARNING] Metrics not loaded: {e.Message}"); }
        }

        private void SaveModel(ref SubModel model, string prefix = "")
        {
            model.Save($"{weightsDirectory}/{prefix}{model.name}_{model.version}.json");
            model.SaveWeights($"{weightsDirectory}/{prefix}{model.name}_{model.version}_weights.json");
        }

        public void Save()
        {
            if (!modelsReady) return;
            AI.Saving.Directory.CreateDirectoryIfNotExists(weightsDirectory);

            SaveModel(ref policy);
            SaveModel(ref joystickHead);
            SaveModel(ref buttonHead);
            SaveModel(ref QFunction1);
            SaveModel(ref QFunction2);
            SaveModel(ref QTarget1, "target_");
            SaveModel(ref QTarget2, "target_");
            if (usePowerupHead)
            {
                SaveModel(ref powerupHead);
                SaveModel(ref powerupTarget, "target_");
            }
            try { PowerupVocabulary.Save($"{weightsDirectory}/powerup_vocab_{policy.version}.json"); }
            catch (System.Exception e) { UnityEngine.Debug.LogError($"[ERROR] Powerup vocabulary save failed: {e.Message}"); }

            if (saveMetrics) SaveMetrics();
            if (saveTrainerState) SaveTrainerState();

            if (!saveReplayBuffer) return;
            try
            {
                buffer.Save(BufferPath(policy.version, "main"));
                subBuffer.Save(BufferPath(policy.version, "sub"));
                UnityEngine.Debug.Log($"[INFO] Saved replay buffers ({buffer.Count()} + {subBuffer.Count()} samples) as version {policy.version}");
            }
            catch (System.Exception e) { UnityEngine.Debug.LogError($"[ERROR] Replay buffer save failed: {e.Message}"); }
        }

        public void Dispose()
        {
            if (shutDown || !modelsReady) return;
            try { ShuttingDown?.Invoke(); } // Last chance to read the weights (OnlineLearning saves here)
            catch (System.Exception e) { UnityEngine.Debug.LogError($"[ERROR] Shutdown handler failed: {e.Message}"); }
            shutDown = true;
            if (curriculum != null)
            {
                curriculum.MapChanged -= OnMapChanged;
                curriculum.StageChanged -= OnStageChanged;
            }
            if (training && !gameplayMode) Save(); // The shipped files are never written over
            if (useLiveModels)
            {
                livePolicy.Dispose();
                liveJoystick.Dispose();
                liveButton.Dispose();
                if (usePowerupHead) livePowerup.Dispose();
            }
            policy.Dispose();
            joystickHead.Dispose();
            buttonHead.Dispose();
            QFunction1.Dispose();
            QFunction2.Dispose();
            QTarget1.Dispose();
            QTarget2.Dispose();
            if (usePowerupHead)
            {
                powerupHead.Dispose();
                powerupTarget.Dispose();
            }
        }

        public void OnApplicationQuit()
        {
            Dispose();
        }

        public void OnDestroy()
        {
            Dispose();
            if (Instance == this) Instance = null;
        }

        public static void RecordLayerActivity (ref SubModel model, string name, string algorithm, MetricsLog metricsLog)
        {
            MeanMinMaxStd(ref model, model.activations, model.preActivations, model.biases, model.weights, name, algorithm, metricsLog);
        }

        public static void RecordLayerGradActivity (ref SubModel model, string name, string algorithm, MetricsLog metricsLog)
        {
            MeanMinMaxStd(ref model, model.activationGrads, model.preActivationGrads, model.biasGrads, model.weightGrads, name, algorithm, metricsLog);
        }

        // Single-forward-pass statistics. "prop dead" here is only |x| <= 1e-7 on the last pass; the whole-window
        // dead / dormant measurements are under "[SAC] Dead Units" and "[SAC] Plasticity ..."
        public static void MeanMinMaxStd (ref SubModel model, NativeArray<float> activations, NativeArray<float> preActivations, NativeArray<float> biases, NativeArray<float> weights, string name, string algorithm, MetricsLog metricsLog)
        {
            List<float> stds, means, mins, maxs, prop_dead;
            (means, mins, maxs, stds, prop_dead) = Diagnostics.GetLayerStdMeanMinMax(ref model.layerTypes, ref activations, ref model.layerSizes, ref model.layerStartIndices);
            for (int i = 0; i < stds.Count; i++)
            {
                metricsLog.Add($"mean", means[i], $"[{algorithm}] {name} Activations (layer {i})");
                metricsLog.Add($"min", mins[i], $"[{algorithm}] {name} Activations (layer {i})");
                metricsLog.Add($"max", maxs[i], $"[{algorithm}] {name} Activations (layer {i})");
                metricsLog.Add($"std", stds[i], $"[{algorithm}] {name} Activations (layer {i})");
                metricsLog.Add($"prop zero (last pass)", prop_dead[i], $"[{algorithm}] {name} Activations (layer {i})");
            }
            (means, mins, maxs, stds, prop_dead) = Diagnostics.GetLayerStdMeanMinMax(ref model.layerTypes, ref preActivations, ref model.layerSizes, ref model.layerStartIndices);
            for (int i = 0; i < stds.Count; i++)
            {
                metricsLog.Add($"mean", means[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
                metricsLog.Add($"min", mins[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
                metricsLog.Add($"max", maxs[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
                metricsLog.Add($"std", stds[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
                metricsLog.Add($"prop zero (last pass)", prop_dead[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
            }
            (means, mins, maxs, stds, prop_dead) = Diagnostics.GetLayerStdMeanMinMax(ref model.layerTypes, ref biases, ref model.layerSizes, ref model.layerStartIndices);
            for (int i = 0; i < stds.Count; i++)
            {
                metricsLog.Add($"mean", means[i], $"[{algorithm}] {name} Biases (layer {i})");
                metricsLog.Add($"min", mins[i], $"[{algorithm}] {name} Biases (layer {i})");
                metricsLog.Add($"max", maxs[i], $"[{algorithm}] {name} Biases (layer {i})");
                metricsLog.Add($"std", stds[i], $"[{algorithm}] {name} Biases (layer {i})");
                metricsLog.Add($"prop zero (last pass)", prop_dead[i], $"[{algorithm}] {name} Biases (layer {i})");
            }
            (means, mins, maxs, stds, prop_dead) = Diagnostics.GetLayerStdMeanMinMax(ref model.layerTypes, ref weights, ref model.weightSizes, ref model.weightStartIndices);
            for (int i = 0; i < stds.Count; i++)
            {
                metricsLog.Add($"mean", means[i], $"[{algorithm}] {name} Weights (layer {i})");
                metricsLog.Add($"min", mins[i], $"[{algorithm}] {name} Weights (layer {i})");
                metricsLog.Add($"max", maxs[i], $"[{algorithm}] {name} Weights (layer {i})");
                metricsLog.Add($"std", stds[i], $"[{algorithm}] {name} Weights (layer {i})");
                metricsLog.Add($"prop zero (last pass)", prop_dead[i], $"[{algorithm}] {name} Weights (layer {i})");
            }
        }

        static void Check(string tag, float x) { if (!float.IsFinite(x)) { UnityEngine.Debug.LogError($"NaN/Inf at {tag}"); UnityEngine.Debug.Break(); } }
    }
}