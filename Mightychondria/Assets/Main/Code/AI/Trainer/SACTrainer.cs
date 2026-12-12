using UnityEngine;
using AI.Calculation;
using System.Collections.Generic;
using Unity.Collections;
using AI.Observation;
using AI.Saving;
using System;

namespace AI.Controller
{
    // One shared SAC learner for every agent in the scene (replaces the per-agent SAC component)
    // Each frame: N observations -> round check -> N samples into one buffer -> N inference passes -> one slice of the minibatch backward pass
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
        [SerializeField] private float targetEntropy = -3f;
        [SerializeField] private float minAlpha = 0.02f; 
        [SerializeField] private bool learnAlpha = true;
        [SerializeField] private float targetUpdateRate = 0.005f; // Exponential moving average coefficient for the target Q functions

        // Minibatch splitting
        [Tooltip("Frames a single minibatch is spread across. 1 = whole minibatch and update in one frame, K = ceil(batchSize / K) samples per frame and the update on frame K + 1.")]
        [SerializeField, Min(1)] private int framesPerUpdate = 1;
        private List<Sample> miniBatch;
        private int batchCursor = 0;
        private bool updatePending = false;
        private float logAlphaGradAccum = 0;
        private bool diagnoseNow = false;
        private int updateCount = 0;

        // Replay buffer
        private ReplayBuffer buffer;
        private ReplayBuffer subBuffer;
        private int[] shuffleIndices = new int[0];
        private int[] shuffleSubIndices = new int[0];
        [SerializeField] private int bufferFillLevel = 100;
        [SerializeField, Range(0f, 1f)] private float subBufferProportion = 0.15f; // Proportion of each minibatch taken from the sub buffer
        [SerializeField] private bool loadReplayBuffer = true;
        [SerializeField] private bool saveReplayBuffer = true;
        [SerializeField] private string replayDirectory = "Assets/Main/Replay Buffers";
        [SerializeField] private string replayLoadVersion = ""; 
        [SerializeField] private int checkpointEveryNUpdates = 0; // 0 means only save on exit
        [SerializeField] private bool saveMetrics = true;
        [SerializeField] private bool continueMetrics = false; 
        [SerializeField] private string metricsDirectory = "Assets/Main/Metrics";
        private const int actionSize = 3; // dir1, dir2, button

        // Agents and rounds
        [SerializeField] private RewardWeights rewardWeights = new();
        [SerializeField] private MapCurriculum curriculum;
        private List<SACAgent> agents = new();
        private List<SACAgent> stepAgents = new();

        public RewardWeights Rewards => rewardWeights;
        public MetricsLog Metrics => metricsLog;
        public float RewardScale => rewardScale;
        public int BufferCount => buffer != null ? buffer.Count() : 0;
        public int UpdateCount => updateCount;

        // Awake instead of Start so the models exist before any agent registers
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;

            GetParameters();
            logAlpha = Mathf.Log(Mathf.Max(alpha, 1e-6f));
            metricsLog.metrics.Clear();

            if (curriculum == null) curriculum = FindFirstObjectByType<MapCurriculum>();
            if (curriculum == null) UnityEngine.Debug.LogError("[ERROR] No MapCurriculum found, rounds will never start.");

            policy = new SubModel(modelSpec, "actor");
            if (debug) UnityEngine.Debug.Log($"Initializing policy: \nLayer Types: {string.Join(", ", policy.layerTypes)}, \n Nodes: {string.Join(", ", policy.layerSizes)}, \n Weights: {string.Join(", ", policy.weightSizes)}");
            try {
                policy.Load($"{weightsDirectory}/{policy.name}_{policy.version}.json");
                policy.LoadWeights($"{weightsDirectory}/{policy.name}_{policy.version}_weights.json");
            }
            catch (System.Exception) { Initialization.HeInitialization(ref policy); loaded = false; UnityEngine.Debug.Log("Initialized policy"); }
            // RecordLayerActivity(ref policy, "policy", "SAC", metricsLog);


            joystickHead = new SubModel(modelSpec, "joystick head");
            if (debug) UnityEngine.Debug.Log($"Initializing joystick head: \nLayer Types: {string.Join(", ", joystickHead.layerTypes)}, \n Nodes: {string.Join(", ", joystickHead.layerSizes)}, \n Weights: {string.Join(", ", joystickHead.weightSizes)}");
            try {
                joystickHead.Load($"{weightsDirectory}/{joystickHead.name}_{joystickHead.version}.json");
                joystickHead.LoadWeights($"{weightsDirectory}/{joystickHead.name}_{joystickHead.version}_weights.json");
            }
            catch (System.Exception) { Initialization.HeInitialization(ref joystickHead); loaded = false; UnityEngine.Debug.Log("Initialized joystickHead"); }
            // RecordLayerActivity(ref joystickHead, "joystick head", "SAC", metricsLog);


            buttonHead = new SubModel(modelSpec, "button head");
            if (debug) UnityEngine.Debug.Log($"Initializing button head: \nLayer Types: {string.Join(", ", buttonHead.layerTypes)}, \n Nodes: {string.Join(", ", buttonHead.layerSizes)}, \n Weights: {string.Join(", ", buttonHead.weightSizes)}");
            try {
                buttonHead.Load($"{weightsDirectory}/{buttonHead.name}_{buttonHead.version}.json");
                buttonHead.LoadWeights($"{weightsDirectory}/{buttonHead.name}_{buttonHead.version}_weights.json");
            }
            catch (System.Exception) { Initialization.HeInitialization(ref buttonHead); loaded = false; UnityEngine.Debug.Log("Initialized buttonHead"); }
            // RecordLayerActivity(ref buttonHead, "button head", "SAC", metricsLog);


            QFunction1 = new SubModel(modelSpec, "critic1");
            if (debug) UnityEngine.Debug.Log($"Initializing Q Function 1: \nLayer Types: {string.Join(", ", QFunction1.layerTypes)}, \n Nodes: {string.Join(", ", QFunction1.layerSizes)}, \n Weights: {string.Join(", ", QFunction1.weightSizes)}");
            try {
                QFunction1.Load($"{weightsDirectory}/{QFunction1.name}_{QFunction1.version}.json");
                QFunction1.LoadWeights($"{weightsDirectory}/{QFunction1.name}_{QFunction1.version}_weights.json");
            }
            catch (System.Exception) { Initialization.HeInitialization(ref QFunction1); loaded = false; UnityEngine.Debug.Log("Initialized QFunction1"); }
            // RecordLayerActivity(ref QFunction1, "Q function 1", "SAC", metricsLog);


            QFunction2 = new SubModel(modelSpec, "critic2");
            if (debug) UnityEngine.Debug.Log($"Initializing Q Function 2: \nLayer Types: {string.Join(", ", QFunction2.layerTypes)}, \n Nodes: {string.Join(", ", QFunction2.layerSizes)}, \n Weights: {string.Join(", ", QFunction2.weightSizes)}");
            try {
                QFunction2.Load($"{weightsDirectory}/{QFunction2.name}_{QFunction2.version}.json");
                QFunction2.LoadWeights($"{weightsDirectory}/{QFunction2.name}_{QFunction2.version}_weights.json");
            }
            catch (System.Exception) { Initialization.HeInitialization(ref QFunction2); loaded = false; UnityEngine.Debug.Log("Initialized QFunction2"); }
            // RecordLayerActivity(ref QFunction2, "Q function 2", "SAC", metricsLog);


            QTarget1 = new SubModel(modelSpec, "critic1");
            if (debug) UnityEngine.Debug.Log($"Initializing target Q Function 1: \nLayer Types: {string.Join(", ", QTarget1.layerTypes)}, \n Nodes: {string.Join(", ", QTarget1.layerSizes)}, \n Weights: {string.Join(", ", QTarget1.weightSizes)}");
            try {
                QTarget1.Load($"{weightsDirectory}/target_{QTarget1.name}_{QTarget1.version}.json");
                QTarget1.LoadWeights($"{weightsDirectory}/target_{QTarget1.name}_{QTarget1.version}_weights.json");
            }
            catch (System.Exception) { Initialization.HeInitialization(ref QTarget1); loaded = false; UnityEngine.Debug.Log("Initialized QTarget1"); }
            // RecordLayerActivity(ref QTarget1, "target Q function 1", "SAC", metricsLog);


            QTarget2 = new SubModel(modelSpec, "critic2");
            if (debug) UnityEngine.Debug.Log($"Initializing target Q Function 2: \nLayer Types: {string.Join(", ", QTarget2.layerTypes)}, \n Nodes: {string.Join(", ", QTarget2.layerSizes)}, \n Weights: {string.Join(", ", QTarget2.weightSizes)}");
            try {
                QTarget2.Load($"{weightsDirectory}/target_{QTarget2.name}_{QTarget2.version}.json");
                QTarget2.LoadWeights($"{weightsDirectory}/target_{QTarget2.name}_{QTarget2.version}_weights.json");
            }
            catch (System.Exception) { Initialization.HeInitialization(ref QTarget2); loaded = false; UnityEngine.Debug.Log("Initialized QTarget2"); }
            // RecordLayerActivity(ref QTarget2, "target Q function 2", "SAC", metricsLog);


            // Only copy into the targets when starting fresh, loaded targets are kept
            if (!loaded)
            {
                Initialization.CopyWeightsAndBiases(ref QTarget1, ref QFunction1);
                Initialization.CopyWeightsAndBiases(ref QTarget2, ref QFunction2);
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
            }

            // Initialize Buffer
            buffer = new ReplayBuffer(replayBufferSize);
            subBuffer = new ReplayBuffer(replayBufferSize);
            if (loadReplayBuffer) LoadBuffers();
            if (continueMetrics) LoadMetrics(string.IsNullOrEmpty(replayLoadVersion) ? loadedVersion : replayLoadVersion);

            modelsReady = true;
        }

        // Update is called once per frame
        void Update()
        {
            if (!modelsReady || shutDown) return;

            if (curriculum != null && curriculum.RoundActive) StepAgents();
            if (training) TrainStep();
        }

        public void Register(SACAgent agent)
        {
            if (agents.Contains(agent)) return;
            agents.Add(agent);
            agent.BeginEpisode(curriculum != null ? curriculum.Active : null);
        }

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

            // Check for end of round
            HashSet<int> aliveCells = new();
            int aliveUnassigned = 0;
            foreach (SACAgent agent in stepAgents)
            {
                if (agent.IsDead) continue;
                if (agent.CellId >= 0) aliveCells.Add(agent.CellId); else aliveUnassigned++;
            }
            RoundEndReason reason = curriculum.Evaluate(aliveCells.Count + aliveUnassigned);
            bool lastStandingNow = curriculum.JustReachedLastStanding;

            // Save to buffer
            foreach (SACAgent agent in stepAgents) agent.Commit(reason, lastStandingNow);

            if (reason != RoundEndReason.None)
            {
                curriculum.EndRound(reason);
                return;
            }

            // Run Inference (N forward passes of the same model)
            foreach (SACAgent agent in stepAgents) if (!agent.Finished) agent.Act();

            curriculum.Tick();
        }

        public float[] SampleAction(List<float> obs)
        {
            // Run Inference
            policy.ForwardPass(obs, debug, metricsLog);
            List<float> policyOutput = MSC.NativeArrayToList(policy.Output());
            joystickHead.ForwardPass(policyOutput, debug, metricsLog);
            buttonHead.ForwardPass(policyOutput, debug, metricsLog);
            float[] modelOutput = MSC.CombineLists(joystickHead.Output(), buttonHead.Output()).ToArray();

            // Sample action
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

        public void ReportEpisode(float totalReward, int episodeLength, int coins, int kills, bool died, RoundEndReason reason)
        {
            metricsLog.Add("length", episodeLength, "[SAC] Episode Lengths");
            metricsLog.Add("total reward", totalReward, "[SAC] Episode Metrics");
            metricsLog.Add("coins", coins, "[SAC] Episode Outcomes");
            metricsLog.Add("kills", kills, "[SAC] Episode Outcomes");
            metricsLog.Add("died", died ? 1f : 0f, "[SAC] Episode Outcomes");
            metricsLog.Add("won", (!died && reason == RoundEndReason.Complete) ? 1f : 0f, "[SAC] Episode Outcomes");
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
                miniBatch = GetMiniBatch(subBuffer, subBufferProportion);
                if (miniBatch.Count == 0) {miniBatch = null; return;}

                batchCursor = 0;
                logAlphaGradAccum = 0;
                diagnoseNow = diagnosisMode && updatesPerDiagnosis > 0 && updateCount % updatesPerDiagnosis == 0;

                Initialization.ZeroOutWeightAndBiasGrads(ref policy);
                Initialization.ZeroOutWeightAndBiasGrads(ref joystickHead);
                Initialization.ZeroOutWeightAndBiasGrads(ref buttonHead);
                Initialization.ZeroOutWeightAndBiasGrads(ref QFunction1);
                Initialization.ZeroOutWeightAndBiasGrads(ref QFunction2);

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
            // Train Q Functions

            // Sample new action from policy at next state
            policy.ForwardPass(sample.translatedState_t_plus_1, debug, metricsLog);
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
            var criticInput = MSC.CombineLists(sample.translatedState_t_plus_1, new List<float> { dir1, dir2, hardPress });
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
            if (diagnoseNow && diagnosisMode) { metricsLog.Add("[SAC] Target Value", value); }

            Check("jacobian1", Jacobian_dir1); Check("jacobian2", Jacobian_dir2);
            Check("logpi dir1", logpi_dir1); Check("logpi dir2", logpi_dir2); Check("logpi button", logpi_buttonPress);
            Check("logpi", logpi);
            Check("sigmoid", p);
            Check("value", value);

            // Train real Q functions

            // Sample new value prediction
            criticInput = MSC.CombineLists(sample.translatedState_t, sample.action_t);
            QFunction1.ForwardPass(criticInput, debug, metricsLog);
            QFunction2.ForwardPass(criticInput, debug, metricsLog);

            // Update based on estimated value
            float Q1LossGrad = QFunction1.optimizerArgs.lambda * (QFunction1.Output()[0] - value);
            float Q2LossGrad = QFunction2.optimizerArgs.lambda * (QFunction2.Output()[0] - value);

            Check("Q1LossGrad", Q1LossGrad); Check("Q2LossGrad", Q2LossGrad);

            QFunction1.BackPass(null, Q1LossGrad, numBatches, debug, metricsLog);
            if (diagnoseNow && diagnosisMode) { metricsLog.Add("[SAC] Q Function 1 Loss Gradient", Q1LossGrad); }

            QFunction2.BackPass(null, Q2LossGrad, numBatches, debug, metricsLog);
            if (diagnoseNow && diagnosisMode) { metricsLog.Add("[SAC] Q Function 2 Loss Gradient", Q2LossGrad); }


            // Train actor

            // Sample new action from policy at this state
            policy.ForwardPass(sample.translatedState_t, debug, metricsLog);
            policyOutput = MSC.NativeArrayToList(policy.Output());
            joystickHead.ForwardPass(policyOutput, debug, metricsLog);
            buttonHead.ForwardPass(policyOutput, debug, metricsLog);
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

            logAlphaGradAccum += (logpi + targetEntropy);

            // Get the smaller Q prediction
            criticInput = MSC.CombineLists(sample.translatedState_t, new List<float> { dir1, dir2, hardPress });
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
        }

        private void ApplyUpdate()
        {
            int numBatches = miniBatch != null ? miniBatch.Count : 1;

            // Learn alpha
            if (learnAlpha) logAlpha += alphaLR * (logAlphaGradAccum / numBatches);
            logAlpha = Mathf.Max(logAlpha, Mathf.Log(minAlpha));
            alpha = Mathf.Exp(logAlpha);
            metricsLog.Add("alpha", alpha);
            metricsLog.Add("log alpha", logAlpha);
            metricsLog.Add("policy entropy", -(logAlphaGradAccum / numBatches - targetEntropy));

            QFunction1.UpdatePass(debug, metricsLog);
            if (diagnoseNow && diagnosisMode && !basicTracking)
            {
                RecordLayerActivity(ref QFunction1, "Q function 1", "SAC", metricsLog);
                RecordLayerGradActivity(ref QFunction1, "Q function 1 Grad", "SAC", metricsLog);
            }

            QFunction2.UpdatePass(debug, metricsLog);
            if (diagnoseNow && diagnosisMode && !basicTracking)
            {
                RecordLayerActivity(ref QFunction2, "Q function 2", "SAC", metricsLog);
                RecordLayerGradActivity(ref QFunction2, "Q function 2 Grad", "SAC", metricsLog);
            }

            policy.UpdatePass(debug, metricsLog);
            if (diagnoseNow && diagnosisMode && !basicTracking)
            {
                RecordLayerActivity(ref policy, "policy", "SAC", metricsLog);
                RecordLayerGradActivity(ref policy, "policy Grad", "SAC", metricsLog);
            }

            joystickHead.UpdatePass(debug, metricsLog);
            if (diagnoseNow && diagnosisMode && !basicTracking)
            {
                RecordLayerActivity(ref joystickHead, "joystick head", "SAC", metricsLog);
                RecordLayerGradActivity(ref joystickHead, "joystick head Grad", "SAC", metricsLog);
            }

            buttonHead.UpdatePass(debug, metricsLog);
            if (diagnoseNow && diagnosisMode && !basicTracking)
            {
                RecordLayerActivity(ref buttonHead, "button head", "SAC", metricsLog);
                RecordLayerGradActivity(ref buttonHead, "button head Grad", "SAC", metricsLog);
            }

            Initialization.ExponentialMovingAverage(ref QTarget1, ref QFunction1, targetUpdateRate);
            if (diagnoseNow && diagnosisMode && !basicTracking) { RecordLayerActivity(ref QTarget1, "target Q function 1", "SAC", metricsLog); }

            Initialization.ExponentialMovingAverage(ref QTarget2, ref QFunction2, targetUpdateRate);
            if (diagnoseNow && diagnosisMode && !basicTracking) { RecordLayerActivity(ref QTarget2, "target Q function 2", "SAC", metricsLog); }

            // Cleanup for next minibatch
            miniBatch = null;
            updatePending = false;
            updateCount++;

            if (checkpointEveryNUpdates > 0 && updateCount % checkpointEveryNUpdates == 0) Save();
        }

        public List<Sample> GetMiniBatch(ReplayBuffer subBuffer = null, float p = 0f)
        {
            // Sample replay buffer uniformally without replacement
            int count = buffer.Count();
            int size = Mathf.Min(batchSize, count);
            int fraction = 0;
            int subCount = 0;
            if (subBuffer != null && p != 0) {subCount = subBuffer.Count(); fraction = Math.Min((int)Math.Round(size * p), subCount); size -= fraction; }
            List<Sample> batch = new List<Sample>();
            if (size == 0 && fraction == 0) return batch;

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
            int obsSize = policy.layerSizes[0];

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

        public void Save()
        {
            if (!modelsReady) return;
            AI.Saving.Directory.CreateDirectoryIfNotExists(weightsDirectory);

            policy.Save($"{weightsDirectory}/{policy.name}_{policy.version}.json");
            policy.SaveWeights($"{weightsDirectory}/{policy.name}_{policy.version}_weights.json");
            joystickHead.Save($"{weightsDirectory}/{joystickHead.name}_{joystickHead.version}.json");
            joystickHead.SaveWeights($"{weightsDirectory}/{joystickHead.name}_{joystickHead.version}_weights.json");
            buttonHead.Save($"{weightsDirectory}/{buttonHead.name}_{buttonHead.version}.json");
            buttonHead.SaveWeights($"{weightsDirectory}/{buttonHead.name}_{buttonHead.version}_weights.json");
            QFunction1.Save($"{weightsDirectory}/{QFunction1.name}_{QFunction1.version}.json");
            QFunction1.SaveWeights($"{weightsDirectory}/{QFunction1.name}_{QFunction1.version}_weights.json");
            QFunction2.Save($"{weightsDirectory}/{QFunction2.name}_{QFunction2.version}.json");
            QFunction2.SaveWeights($"{weightsDirectory}/{QFunction2.name}_{QFunction2.version}_weights.json");
            QTarget1.Save($"{weightsDirectory}/target_{QTarget1.name}_{QTarget1.version}.json");
            QTarget1.SaveWeights($"{weightsDirectory}/target_{QTarget1.name}_{QTarget1.version}_weights.json");
            QTarget2.Save($"{weightsDirectory}/target_{QTarget2.name}_{QTarget2.version}.json");
            QTarget2.SaveWeights($"{weightsDirectory}/target_{QTarget2.name}_{QTarget2.version}_weights.json");

            if (saveMetrics) SaveMetrics();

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
            shutDown = true;
            if (training) Save();
            policy.Dispose();
            joystickHead.Dispose();
            buttonHead.Dispose();
            QFunction1.Dispose();
            QFunction2.Dispose();
            QTarget1.Dispose();
            QTarget2.Dispose();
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
                metricsLog.Add($"prop dead", prop_dead[i], $"[{algorithm}] {name} Activations (layer {i})");
            }
            (means, mins, maxs, stds, prop_dead) = Diagnostics.GetLayerStdMeanMinMax(ref model.layerTypes, ref preActivations, ref model.layerSizes, ref model.layerStartIndices);
            for (int i = 0; i < stds.Count; i++)
            {
                metricsLog.Add($"mean", means[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
                metricsLog.Add($"min", mins[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
                metricsLog.Add($"max", maxs[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
                metricsLog.Add($"std", stds[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
                metricsLog.Add($"prop dead", prop_dead[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
            }
            (means, mins, maxs, stds, prop_dead) = Diagnostics.GetLayerStdMeanMinMax(ref model.layerTypes, ref biases, ref model.layerSizes, ref model.layerStartIndices);
            for (int i = 0; i < stds.Count; i++)
            {
                metricsLog.Add($"mean", means[i], $"[{algorithm}] {name} Biases (layer {i})");
                metricsLog.Add($"min", mins[i], $"[{algorithm}] {name} Biases (layer {i})");
                metricsLog.Add($"max", maxs[i], $"[{algorithm}] {name} Biases (layer {i})");
                metricsLog.Add($"std", stds[i], $"[{algorithm}] {name} Biases (layer {i})");
                metricsLog.Add($"prop dead", prop_dead[i], $"[{algorithm}] {name} Biases (layer {i})");
            }
            (means, mins, maxs, stds, prop_dead) = Diagnostics.GetLayerStdMeanMinMax(ref model.layerTypes, ref weights, ref model.weightSizes, ref model.weightStartIndices);
            for (int i = 0; i < stds.Count; i++)
            {
                metricsLog.Add($"mean", means[i], $"[{algorithm}] {name} Weights (layer {i})");
                metricsLog.Add($"min", mins[i], $"[{algorithm}] {name} Weights (layer {i})");
                metricsLog.Add($"max", maxs[i], $"[{algorithm}] {name} Weights (layer {i})");
                metricsLog.Add($"std", stds[i], $"[{algorithm}] {name} Weights (layer {i})");
                metricsLog.Add($"prop dead", prop_dead[i], $"[{algorithm}] {name} Weights (layer {i})");
            }
        }

        static void Check(string tag, float x) { if (!float.IsFinite(x)) { UnityEngine.Debug.LogError($"NaN/Inf at {tag}"); UnityEngine.Debug.Break(); } }
    }
}
