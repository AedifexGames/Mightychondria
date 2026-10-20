using UnityEngine;
using AI.Calculation;
using System.Collections.Generic;
using Unity.Collections;
using AI.Observation;
using AI.Saving;

namespace AI.Controller
{
    public class DDPG : MonoBehaviour
    {
        [SerializeField] private bool debug = false;
        // Inference rate
        [SerializeField] private int framesPerInference = 10;
        private int frameCounter = 0;
        [SerializeField] private bool diagnosisMode = true;
        private int diagnosisCounter = 0;
        [SerializeField] private int inferencePerDiagnosis = 50;
        [SerializeField] private MetricsLog metricsLog;

        // Model specification, initialization, and training parameters
        [SerializeField] private ModelSpecAsset modelSpec;
        private SubModel targetPolicy;
        private SubModel policy;
        private SubModel targetQFunction;
        private SubModel QFunction;
        private int epochs = 20000;
        [SerializeField] private float rewardScale;

        private float tau = 0.1f; // Exponential moving average coefficient
        private float alpha = 0.2f; // Entropy coefficient
        private float gamma = 0.99f; // Discount factor for future rewards
        private float mu = 0.15f; // Exploration threshold
        private float sigma = 0.2f; // Exploration standard deviation
        private float epsilon = 0.001f; // Exploration decay rate
        private int replayBufferSize = 1000; // Size of the replay buffer
        private int batchSize = 64; // Size of the mini-batch for gradient updates
        private bool training = true;
        private int numSteps = 1;
        private int stepCount = 0;

        // Replay buffer, input handling, and state translation
        private ReplayBuffer buffer;
        private List<Sample> miniBatch;
        [SerializeField] private int bufferFillLevel = 100;
        [SerializeField] private MonoBehaviour inputProvider;
        private IControllerInputReceiver inputReceiver => inputProvider as IControllerInputReceiver;
        private ControllerInput lastControllerInput;
        private float[] modelOutput;
        [SerializeField] private int rayCastRadius;
        [SerializeField] private int rayCastCount;
        private List<float> translatedState;
        private StateParameters stateParameters;
        private RewardBuffer rewardBuffer;
        private LevelResetter levelResetter;
        private CollectableManager collectableManager;
        private DeathManager deathManager;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            // TODO: He initialization 
            GetParameters();

            targetPolicy = new SubModel(modelSpec, "actor");
            if (debug) UnityEngine.Debug.Log($"Initializing target policy: \nLayer Types: {string.Join(", ", targetPolicy.layerTypes)}, \n Nodes: {string.Join(", ", targetPolicy.layerSizes)}, \n Weights: {string.Join(", ", targetPolicy.weightSizes)}");
            Initialization.HeInitialization(ref targetPolicy);

            policy = new SubModel(modelSpec, "actor");
            if (debug) UnityEngine.Debug.Log($"Initializing policy: \nLayer Types: {string.Join(", ", policy.layerTypes)}, \n Nodes: {string.Join(", ", policy.layerSizes)}, \n Weights: {string.Join(", ", policy.weightSizes)}");
            Initialization.HeInitialization(ref policy);

            targetQFunction = new SubModel(modelSpec, "critic");
            if (debug) UnityEngine.Debug.Log($"Initializing target Q Function: \nLayer Types: {string.Join(", ", targetQFunction.layerTypes)}, \n Nodes: {string.Join(", ", targetQFunction.layerSizes)}, \n Weights: {string.Join(", ", targetQFunction.weightSizes)}");
            Initialization.HeInitialization(ref targetQFunction);

            QFunction = new SubModel(modelSpec, "critic");
            if (debug) UnityEngine.Debug.Log($"Initializing Q Function: \nLayer Types: {string.Join(", ", QFunction.layerTypes)}, \n Nodes: {string.Join(", ", QFunction.layerSizes)}, \n Weights: {string.Join(", ", QFunction.weightSizes)}");
            Initialization.HeInitialization(ref QFunction);

            // Get important components
            levelResetter = transform.parent.GetComponent<LevelResetter>();
            collectableManager = GetComponent<CollectableManager>();
            deathManager = GetComponent<DeathManager>();

            // Get initial state
            stateParameters = new StateParameters
            {
                player = GetComponent<Rigidbody>(),
                radius = rayCastRadius,
                edgeCount = rayCastCount,
                levelResetter = levelResetter,
                collectableManager = collectableManager,
                deathManager = deathManager,
            };

            // Initialize Buffer
            buffer = new ReplayBuffer(replayBufferSize);
            rewardBuffer = ObservationManager.GetRewardBuffer(stateParameters);

            State currentState = ObservationManager.GetState(stateParameters);
            if (debug) UnityEngine.Debug.Log($"Initial state: Exo observations: {currentState.exoObservations.nearestEntities.Count} x 3, \n Endo observations: {(currentState.endoObservation.velocity != null)} true implies 3, \nEnv observations: {currentState.environmentObservations.localEdges.Count}");
            translatedState = ObservationManager.TranslateState(currentState);

            // Empty controller input
            lastControllerInput = new ControllerInput() {movement = Vector2.zero, buttonA = false};

            metricsLog.metrics.Clear();
        }

        // Update is called once per frame
        void Update()
        {
            if (debug) UnityEngine.Debug.Log($"[INFO] [C] frame counter = {frameCounter}");
            if (frameCounter % framesPerInference != 0 && buffer.Count() >= bufferFillLevel) {frameCounter++; return;} else {frameCounter = 0;}
            if (diagnosisCounter % inferencePerDiagnosis != 0) {diagnosisCounter++;} else {diagnosisCounter = 0;}
            if (debug) UnityEngine.Debug.Log($"Buffer fill level: {buffer.Count()}");
            if (stepCount < numSteps)
            {
                // Run Inference
                policy.ForwardPass(translatedState);
                modelOutput = policy.Output().ToArray();
                // if (buffer.Count() < bufferFillLevel) 
                // {
                for (int i = 0; i < modelOutput.Length; i++)
                {
                    if (diagnosisCounter == 0 && diagnosisMode) {metricsLog.Add("Mean Noise Injection", mu);}
                    float noise = MSC.RandomGaussian(mu, sigma);
                    modelOutput[i] += noise;
                }
                // } 
                mu *= 1 - epsilon;

                // Connect to Input Provider
                // ? Do I need to use ref here?
                ControllerInput input = Mediator.GetControllerInput(modelOutput, policy.name);
                Vector3 line = input.movement;
                UnityEngine.Debug.DrawRay(transform.position, transform.position + line, Color.green, 0f);
                ControllerDelta delta = Mediator.GetInputDelta(ref lastControllerInput, ref input);
                // if (debug) UnityEngine.Debug.Log($"Controller input: {input}, Controller delta: {delta}");
                // if (debug) UnityEngine.Debug.Log($"Input provider: {inputProvider}");
                // if (debug) UnityEngine.Debug.Log($"Input receiver: {inputReceiver}");
                inputReceiver.InputControls(ref input, ref delta);

                lastControllerInput = input;

                // Get next state
                if (debug) UnityEngine.Debug.Log($"[INFO] [C] Getting state");
                State nextState = ObservationManager.GetState(stateParameters);
                if (debug) UnityEngine.Debug.Log($"[INFO] translating state");
                List<float> nextTranslatedState = ObservationManager.TranslateState(nextState);

                // Save to Buffer
                if (debug) UnityEngine.Debug.Log($"[INFO] [C] frame counter = {frameCounter} Calc reward");
                (float reward, RewardBuffer newRewardBuffer, bool deathFlag) = ObservationManager.CalculateReward(rewardBuffer, stateParameters);
                rewardBuffer = newRewardBuffer;
                if (debug) UnityEngine.Debug.Log($"[INFO] [C] Make and save sample");
                Sample sample = new Sample
                {
                    translatedState_t = translatedState,
                    action_t = modelOutput,
                    reward = reward * rewardScale,
                    translatedState_t_plus_1 = nextTranslatedState,
                    done = ObservationManager.IsDone(deathFlag, stateParameters)
                };
                buffer.Add(sample);

                // Check for done sample
                if (sample.done && diagnosisMode)
                {
                    if (debug) UnityEngine.Debug.Log($"[INFO] Done sample detected.");
                    List<Sample> episode = buffer.GetEpisode();
                    int episodeLength = Diagnostics.GetEpisodeLength(ref episode);
                    (float totalReward, float avgReward) = Diagnostics.GetEpisodicReward(ref episode);
                    float rewardVariance = Diagnostics.GetRewardVariance(ref episode, avgReward);
                    float rewardProportion = Diagnostics.GetRewardProportion(ref episode);

                    metricsLog.Add("length", episodeLength, "[DDPG] Episode Lengths");
                    metricsLog.Add("total reward", totalReward, "[DDPG] Episode Metrics");
                    metricsLog.Add("reward average", avgReward, "[DDPG] Episode Metrics");
                    metricsLog.Add("reward variance", rewardVariance, "[DDPG] Episode Metrics");
                    metricsLog.Add("reward proportion", rewardProportion, "[DDPG] Episode Metrics");
                }

                // Cleanup for next iteration
                translatedState = nextTranslatedState;
                if (debug) UnityEngine.Debug.Log($"[INFO] [C] iterate");
                stepCount++;
            } 
            else {
                stepCount = 0; // Reset step count if the limit is reached

                if (debug) UnityEngine.Debug.Log($"[INFO] [C] Start training? if training: {training} and buffer full: {bufferFillLevel}");
                if (training && buffer.Count() >= bufferFillLevel)
                {
                    if (debug) UnityEngine.Debug.Log($"[INFO] [C] For each step");
                    for (int i = 0; i < numSteps; i++) // ?
                    {
                        if (debug) UnityEngine.Debug.Log("[INFO] [C] Getting minibatch");
                        miniBatch = GetMiniBatch();
                        int numBatches = Mathf.Min(miniBatch.Count, batchSize);

                        if (diagnosisCounter == 0)
                        {
                            if (debug) UnityEngine.Debug.Log("[INFO] [C] Getting reward diagnostics");
                            float avgReward = Diagnostics.GetAvgReward(ref miniBatch);
                            float rewardVariance = Diagnostics.GetRewardVariance(ref miniBatch, avgReward);
                            float rewardProportion = Diagnostics.GetRewardProportion(ref miniBatch);

                            metricsLog.Add("average", avgReward, "[DDPG] Minibatch Reward");
                            metricsLog.Add("variance", rewardVariance, "[DDPG] Minibatch Reward");
                            metricsLog.Add("proportion", rewardProportion, "[DDPG] Minibatch Reward");
                        }

                        float criticLoss = 0;
                        float criticLossGrad = 0;
                        if (debug) UnityEngine.Debug.Log("[INFO] [C] Zeroing out weights");
                        Initialization.ZeroOutWeightAndBiasGrads(ref QFunction);
                        foreach (Sample sample in miniBatch)
                        {
                            if (debug) UnityEngine.Debug.Log("[INFO] [C] Critic processing sample for training");
                            targetPolicy.ForwardPass(sample.translatedState_t_plus_1);
                            List<float> QFunctionInput = MSC.CombineLists(sample.translatedState_t_plus_1, targetPolicy.Output());
                            if (debug) UnityEngine.Debug.Log($"[INFO] Forward pass of target Q-function with state {string.Join(", ", sample.translatedState_t_plus_1)} and action {string.Join(", ", targetPolicy.Output())} \nGiven {string.Join(", ", QFunctionInput)}");
                            targetQFunction.ForwardPass(QFunctionInput);
                            float target = sample.reward + (sample.done ? 0f : gamma * targetQFunction.Output()[0]);
                            if (debug)  UnityEngine.Debug.Log($"[INFO] Target Q value: {target} for sample with reward {sample.reward} and done {sample.done}");
                            QFunction.ForwardPass(MSC.CombineLists(sample.translatedState_t, sample.action_t));
                            float estimate = QFunction.Output()[0];
                            criticLoss += Mathf.Pow(target - estimate, 2);
                            criticLossGrad = AI.Calculation.Gradient.CalcMSEGrad(estimate, target);
                            if (debug) UnityEngine.Debug.Log("[INFO] [C] backpass on sample");
                            QFunction.BackPass(null, criticLossGrad, numBatches);
                            if (debug) UnityEngine.Debug.Log($"[INFO] Q Function backpass on gradients {string.Join(", ", criticLossGrad)}");
                        }
                        if (diagnosisCounter == 0) { metricsLog.Add("[DDPG] Critic Loss (minibatch avg)", criticLoss); }

                        if (debug) UnityEngine.Debug.Log("[INFO] [C] Performing update");
                        QFunction.UpdatePass();
                        if (diagnosisCounter == 0) 
                        {
                            RecordLayerActivity(ref QFunction, "Q function", "DDPG", metricsLog);
                            RecordLayerGradActivity(ref QFunction, "Q function Grad", "DDPG", metricsLog);
                        }

                        float actorLoss = 0f;
                        List<float> actorLossGrads = new();
                        for (int j = 0; j < policy.layerSizes[policy.layerSizes.Count - 1]; j++) {actorLossGrads.Add(0f);}
                        if (debug) UnityEngine.Debug.Log("[INFO] [C] Zeroing out weights");
                        Initialization.ZeroOutWeightAndBiasGrads(ref policy);
                        foreach (Sample sample in miniBatch)
                        {
                            if (debug) UnityEngine.Debug.Log("[INFO] [C] Critic processing sample for training");

                            policy.ForwardPass(sample.translatedState_t);
                            QFunction.ForwardPass(MSC.CombineLists(sample.translatedState_t, policy.Output()));
                            QFunction.NarrowBackPass(null, 1f);
                            if (debug) UnityEngine.Debug.Log($"[INFO] [A] Forward pass of Q function with state {string.Join(", ", sample.translatedState_t)} and action {string.Join(", ", policy.Output())} \nGiven {string.Join(", ", MSC.CombineLists(sample.translatedState_t, policy.Output()))}");
                            List<float> inputGrads = QFunction.GetInputGrads();
                            if (debug) UnityEngine.Debug.Log($"[INFO] [A] Back pass of Q function with {QFunction.Output()[0]} gives gradients {string.Join(", ", inputGrads)}");
                            List<float> actionGrads = new List<float>(); for (int j = 0; j < sample.action_t.Length; j++) {actionGrads.Add(inputGrads[inputGrads.Count - sample.action_t.Length + j]);}
                            actorLoss += QFunction.Output()[0] / numBatches;
                            for (int j = 0; j < actionGrads.Count; j++) {actorLossGrads[j] += actionGrads[j] / -numBatches;}
                            policy.BackPass(null, actionGrads);
                            if (debug) UnityEngine.Debug.Log($"[INFO] [A] Policy backpass on gradients {string.Join(", ", actorLossGrads)}");
                        }
                        if (diagnosisCounter == 0) 
                        { 
                            float actorLossMin = float.PositiveInfinity;
                            float actorLossMax = float.NegativeInfinity;
                            float actorLossMean = 0f;
                            for (int j = 0; j < actorLossGrads.Count; j++) 
                            {
                                if (actorLossGrads[j] < actorLossMin) actorLossMin = actorLossGrads[j];
                                if (actorLossGrads[j] > actorLossMax) actorLossMax = actorLossGrads[j];
                                actorLossMean += actorLossGrads[j] / actorLossGrads.Count;
                            }
                            metricsLog.Add("[DDPG] Actor Loss (minibatch avg Q estimate)", actorLoss);     
                            metricsLog.Add("min", actorLossMin, "[DDPG] Actor Loss Grads (minibatch avg)"); 
                            metricsLog.Add("max", actorLossMax, "[DDPG] Actor Loss Grads (minibatch avg)"); 
                            metricsLog.Add("mean", actorLossMean, "[DDPG] Actor Loss Grads (minibatch avg)"); 
                        }

                        policy.UpdatePass();
                        if (diagnosisCounter == 0) 
                        {
                            RecordLayerActivity(ref policy, "policy", "DDPG", metricsLog);
                            RecordLayerGradActivity(ref policy, "policy Grad", "DDPG", metricsLog);
                        }

                        Initialization.ExponentialMovingAverage(ref targetQFunction, ref QFunction, tau);
                        if (diagnosisCounter == 0) 
                        {
                            RecordLayerActivity(ref targetQFunction, "target Q function", "DDPG", metricsLog);
                        }

                        Initialization.ExponentialMovingAverage(ref targetPolicy, ref policy, tau);
                        if (diagnosisCounter == 0) 
                        {
                            RecordLayerActivity(ref targetPolicy, "target policy", "DDPG", metricsLog);
                        }
                    }
                }
            }
        }

        public List<Sample> GetMiniBatch()
        {
            // Sample replay buffer uniformally without replacement
            List<Sample> batch = new List<Sample>();
            List<int> usedIndices = new List<int>();
            while (batch.Count < batchSize)
            {
                int index;
                do
                {
                    index = UnityEngine.Random.Range(0, buffer.Count());
                } while (usedIndices.Contains(index));
                usedIndices.Add(index);
                batch.Add(buffer.GetSample(index));
            }
            usedIndices.Clear();
            return batch;
        }

        public void GetParameters()
        {
            // TODO: Make more flexible
            sigma = modelSpec.HyperParameters[0].optimizerArgs.sigma;
            // delta = modelSpec.HyperParameters[0].optimizerArgs.delta;
            alpha = modelSpec.HyperParameters[0].optimizerArgs.alpha;
            gamma = modelSpec.HyperParameters[0].optimizerArgs.gamma;
            tau = modelSpec.HyperParameters[0].optimizerArgs.tau;
            epsilon = modelSpec.HyperParameters[0].optimizerArgs.epsilon;
            // beta = modelSpec.HyperParameters[0].optimizerArgs.beta;
            // lambda = modelSpec.HyperParameters[0].optimizerArgs.lambda;
            mu = modelSpec.HyperParameters[0].optimizerArgs.mu;
            replayBufferSize = modelSpec.HyperParameters[0].ReplayBufferSize;
            batchSize = modelSpec.HyperParameters[0].BatchSize;
            numSteps = modelSpec.HyperParameters[0].NumStepsPerIteration;
            epochs = modelSpec.HyperParameters[0].Epochs;
        }

        public static void RecordLayerActivity (ref SubModel model, string name, string algorithm, MetricsLog metricsLog)
        {
            MeanMinMaxStd(ref model, (model.activations, model.preActivations, model.biases, model.weights), name, algorithm, metricsLog);
        }

        public static void RecordLayerGradActivity (ref SubModel model, string name, string algorithm, MetricsLog metricsLog)
        {
            MeanMinMaxStd(ref model, (model.activationGrads, model.preActivationGrads, model.biasGrads, model.weightGrads), name, algorithm, metricsLog);
        }

        public static void MeanMinMaxStd (ref SubModel model, (NativeArray<float> activations, NativeArray<float> preActivations, NativeArray<float> biases, NativeArray<float> weights) values, string name, string algorithm, MetricsLog metricsLog)
        {
            List<float> stds, means, mins, maxs;
            (means, mins, maxs, stds) = Diagnostics.GetLayerStdMeanMinMax(ref model.layerTypes, ref values.activations, ref model.layerSizes, ref model.layerStartIndices);
            for (int i = 0; i < stds.Count; i++)
            {
                metricsLog.Add($"mean", means[i], $"[{algorithm}] {name} Activations (layer {i})");
                metricsLog.Add($"min", mins[i], $"[{algorithm}] {name} Activations (layer {i})");
                metricsLog.Add($"max", maxs[i], $"[{algorithm}] {name} Activations (layer {i})");
                metricsLog.Add($"std", stds[i], $"[{algorithm}] {name} Activations (layer {i})");
            }
            (means, mins, maxs, stds) = Diagnostics.GetLayerStdMeanMinMax(ref model.layerTypes, ref values.preActivations, ref model.layerSizes, ref model.layerStartIndices);
            for (int i = 0; i < stds.Count; i++)
            {
                metricsLog.Add($"mean", means[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
                metricsLog.Add($"min", mins[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
                metricsLog.Add($"max", maxs[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
                metricsLog.Add($"std", stds[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
            }
            (means, mins, maxs, stds) = Diagnostics.GetLayerStdMeanMinMax(ref model.layerTypes, ref values.biases, ref model.layerSizes, ref model.layerStartIndices);
            for (int i = 0; i < stds.Count; i++)
            {
                metricsLog.Add($"mean", means[i], $"[{algorithm}] {name} Biases (layer {i})");
                metricsLog.Add($"min", mins[i], $"[{algorithm}] {name} Biases (layer {i})");
                metricsLog.Add($"max", maxs[i], $"[{algorithm}] {name} Biases (layer {i})");
                metricsLog.Add($"std", stds[i], $"[{algorithm}] {name} Biases (layer {i})");
            }
            (means, mins, maxs, stds) = Diagnostics.GetLayerStdMeanMinMax(ref model.layerTypes, ref values.weights, ref model.weightSizes, ref model.weightStartIndices);
            for (int i = 0; i < stds.Count; i++)
            {
                metricsLog.Add($"mean", means[i], $"[{algorithm}] {name} Weights (layer {i})");
                metricsLog.Add($"min", mins[i], $"[{algorithm}] {name} Weights (layer {i})");
                metricsLog.Add($"max", maxs[i], $"[{algorithm}] {name} Weights (layer {i})");
                metricsLog.Add($"std", stds[i], $"[{algorithm}] {name} Weights (layer {i})");
            }
        }
    }
}