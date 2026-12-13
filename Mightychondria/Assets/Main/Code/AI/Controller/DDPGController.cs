// using UnityEngine;
// using AI.Calculation;
// using System.Collections.Generic;
// using Unity.Collections;
// using AI.Observation;
// using AI.Saving;
// using System.Diagnostics;
// using System.Numerics;
// using AI.Observation.Entity_Tracking;

// namespace AI.Controller
// {
//     public class DDPG : MonoBehaviour
//     {
//         [SerializeField] private bool debug = false;
//         // Inference rate
//         [SerializeField] private int framesPerInference = 10;
//         private int frameCounter = 0;
//         [SerializeField] private bool diagnosisMode = true;
//         private int diagnosisCounter = 0;
//         [SerializeField] private int inferencePerDiagnosis = 50;
//         [SerializeField] private MetricsLog metricsLog;

//         // Model specification, initialization, and training parameters
//         [SerializeField] private ModelSpecAsset modelSpec;
//         private SubModel targetPolicy;
//         private SubModel policy;
//         private SubModel targetQFunction;
//         private SubModel QFunction;
//         private int epochs = 20000;
//         [SerializeField] private float rewardScale;

//         private float tau = 0.005f; // Exponential moving average coefficient
//         private float alpha = 0.2f; // Entropy coefficient
//         private float gamma = 0.95f; // Discount factor for future rewards
//         private float mu = 0f; // Exploration threshold
//         private float sigma = 0.15f; // Exploration standard deviation
//         private float epsilon = 0.001f; // Exploration decay rate
//         private int replayBufferSize = 1000; // Size of the replay buffer
//         private int batchSize = 64; // Size of the mini-batch for gradient updates
//         private bool training = true;
//         private int numSteps = 1;
//         private int stepCount = 0;

//         // Replay buffer, input handling, and state translation
//         private ReplayBuffer buffer;
//         private int[] shuffleIndices = new int[0];
//         private bool hasPending = false;
//         private List<float> pendingState;
//         private float[] pendingAction;
//         private List<Sample> miniBatch;
//         [SerializeField] private int bufferFillLevel = 100;
//         [SerializeField] private MonoBehaviour inputProvider;
//         private IControllerInputReceiver inputReceiver => inputProvider as IControllerInputReceiver;
//         private ControllerInput lastControllerInput;
//         private float[] modelOutput;
//         [SerializeField] private int rayCastRadius;
//         [SerializeField] private int rayCastCount;
//         [SerializeField] private int stage;
//         private List<float> translatedState;
//         private StateParameters stateParameters;
//         private RewardBuffer rewardBuffer;
//         private int numStationary = 0;
//         private List<UnityEngine.Vector2> directionBuffer;
//         private LevelResetter levelResetter;
//         private CollectableManager collectableManager;
//         private DeathManager deathManager;

//         // Start is called once before the first execution of Update after the MonoBehaviour is created
//         void Start()
//         {
//             // TODO: He initialization 
//             GetParameters();
//             metricsLog.metrics.Clear();

//             targetPolicy = new SubModel(modelSpec, "actor");
//             if (debug) UnityEngine.Debug.Log($"Initializing target policy: \nLayer Types: {string.Join(", ", targetPolicy.layerTypes)}, \n Nodes: {string.Join(", ", targetPolicy.layerSizes)}, \n Weights: {string.Join(", ", targetPolicy.weightSizes)}");
//             try {
//                 targetPolicy.Load($"Assets/Main/Model Weights/{targetPolicy.name}_{targetPolicy.version}.json");
//                 targetPolicy.LoadWeights($"Assets/Main/Model Weights/{targetPolicy.name}_{targetPolicy.version}_weights.json");
//             }
//             catch (System.Exception e) { Initialization.HeInitialization(ref targetPolicy); }
//             RecordLayerActivity(ref targetPolicy, "target policy", "DDPG", metricsLog);

//             policy = new SubModel(modelSpec, "actor");
//             if (debug) UnityEngine.Debug.Log($"Initializing policy: \nLayer Types: {string.Join(", ", policy.layerTypes)}, \n Nodes: {string.Join(", ", policy.layerSizes)}, \n Weights: {string.Join(", ", policy.weightSizes)}");
//             try {
//                 policy.Load($"Assets/Main/Model Weights/{policy.name}_{policy.version}.json");
//                 policy.LoadWeights($"Assets/Main/Model Weights/{policy.name}_{policy.version}_weights.json");
//             }
//             catch (System.Exception e) { Initialization.HeInitialization(ref policy); }
//             RecordLayerActivity(ref policy, "policy", "DDPG", metricsLog);

//             targetQFunction = new SubModel(modelSpec, "critic");
//             if (debug) UnityEngine.Debug.Log($"Initializing target Q Function: \nLayer Types: {string.Join(", ", targetQFunction.layerTypes)}, \n Nodes: {string.Join(", ", targetQFunction.layerSizes)}, \n Weights: {string.Join(", ", targetQFunction.weightSizes)}");
//             try {
//                 targetQFunction.Load($"Assets/Main/Model Weights/{targetQFunction.name}_{targetQFunction.version}.json");
//                 targetQFunction.LoadWeights($"Assets/Main/Model Weights/{targetQFunction.name}_{targetQFunction.version}_weights.json");
//             }
//             catch (System.Exception e) { Initialization.HeInitialization(ref targetQFunction); }
//             RecordLayerActivity(ref targetQFunction, "target Q function", "DDPG", metricsLog);

//             QFunction = new SubModel(modelSpec, "critic");
//             if (debug) UnityEngine.Debug.Log($"Initializing Q Function: \nLayer Types: {string.Join(", ", QFunction.layerTypes)}, \n Nodes: {string.Join(", ", QFunction.layerSizes)}, \n Weights: {string.Join(", ", QFunction.weightSizes)}");
//             try {
//                 QFunction.Load($"Assets/Main/Model Weights/{QFunction.name}_{QFunction.version}.json");
//                 QFunction.LoadWeights($"Assets/Main/Model Weights/{QFunction.name}_{QFunction.version}_weights.json");
//             }
//             catch (System.Exception e) { Initialization.HeInitialization(ref QFunction); }
//             RecordLayerActivity(ref QFunction, "Q function", "DDPG", metricsLog);

//             UnityEngine.Debug.Log($"[INFO] see learning rate: \npolicy: {policy.learningRate} \ntarget policy: {targetPolicy.learningRate} \nQ function: {QFunction.learningRate} \ntarget Q function: {targetQFunction.learningRate}");

//             // Get important components
//             levelResetter = transform.parent.GetComponent<LevelResetter>();
//             collectableManager = GetComponent<CollectableManager>();
//             deathManager = GetComponent<DeathManager>();

//             // Get initial state
//             stateParameters = new StateParameters
//             {
//                 player = GetComponent<Rigidbody>(),
//                 radius = rayCastRadius,
//                 edgeCount = rayCastCount,
//                 levelResetter = levelResetter,
//                 collectableManager = collectableManager,
//                 deathManager = deathManager,
//                 envLayerMask = LayerMask.GetMask("Ground", "Hazard"),
//                 stage = this.stage
//             };

//             // Initialize Buffer
//             buffer = new ReplayBuffer(replayBufferSize);
//             rewardBuffer = ObservationManager.GetRewardBuffer(stateParameters);

//             State currentState = ObservationManager.GetState(stateParameters);
//             if (debug) UnityEngine.Debug.Log($"Initial state: Exo observations: {currentState.exoObservations.nearestCoin.Count} x 3, \n Endo observations: {(currentState.endoObservation.velocity != null)} true implies 3, \nEnv observations: {currentState.environmentObservations.localEdges.Count}");
//             translatedState = ObservationManager.TranslateState(currentState);

//             // Empty controller input
//             lastControllerInput = new ControllerInput() {movement = UnityEngine.Vector2.zero, buttonA = false};

//             // UnityEngine.Debug.Log($"[INFO] sigma = {sigma}");
//             directionBuffer = new();
//         }

//         // Update is called once per frame
//         void Update()
//         {
//             bool bufferReady = buffer.Count() >= bufferFillLevel;

//             frameCounter++;
//             if (bufferReady && frameCounter % framesPerInference != 0) return;

//             diagnosisCounter++;
//             bool diagnoseNow = diagnosisMode && diagnosisCounter % inferencePerDiagnosis == 0;

//             if (debug) UnityEngine.Debug.Log($"Buffer fill level: {buffer.Count()}");
//             if (stepCount < numSteps)
//             {
//                 // Observe current state
//                 State currentState = ObservationManager.GetState(stateParameters);
//                 List<float> obs = ObservationManager.TranslateState(currentState);

//                 if (!hasPending)
//                 {
//                     rewardBuffer = ObservationManager.GetRewardBuffer(stateParameters);
//                 }
//                 else
//                 {
//                     // Score previous state
//                     (float reward, RewardBuffer newRewardBuffer, bool done) = ObservationManager.CalculateReward(rewardBuffer, stateParameters, gamma, numStationary, directionBuffer);
//                     rewardBuffer = newRewardBuffer;
//                     metricsLog.Add("Environment Reward", reward);

//                     Sample sample = new()
//                     {
//                         translatedState_t = pendingState,
//                         action_t = pendingAction,
//                         reward = reward * rewardScale,
//                         translatedState_t_plus_1 = obs,
//                         done = done
//                     };
//                     buffer.Add(sample);
//                     stepCount++;

//                     if (done)
//                     {
//                         // Check for done sample
//                         if (sample.done && diagnosisMode)
//                         {
//                             if (debug) UnityEngine.Debug.Log($"[INFO] Done sample detected.");
//                             List<Sample> episode = buffer.GetEpisode();
//                             int episodeLength = Diagnostics.GetEpisodeLength(ref episode);
//                             (float totalReward, float avgReward) = Diagnostics.GetEpisodicReward(ref episode);
//                             float rewardVariance = Diagnostics.GetRewardVariance(ref episode, avgReward);
//                             float rewardProportion = Diagnostics.GetRewardProportion(ref episode);

//                             metricsLog.Add("length", episodeLength, "[DDPG] Episode Lengths");
//                             metricsLog.Add("total reward", totalReward, "[DDPG] Episode Metrics");
//                             metricsLog.Add("reward average", avgReward, "[DDPG] Episode Metrics");
//                             metricsLog.Add("reward variance", rewardVariance, "[DDPG] Episode Metrics");
//                             metricsLog.Add("reward proportion", rewardProportion, "[DDPG] Episode Metrics");
//                         }
//                         hasPending = false;
//                         return;
//                     }
//                 }

//                 // Run Inference
//                 policy.ForwardPass(obs, debug, metricsLog);
//                 modelOutput = policy.Output().ToArray();
//                 for (int i = 0; i < modelOutput.Length; i++)
//                 {
//                     if (diagnoseNow && diagnosisMode) {metricsLog.Add("Standard Deviation Noise Injection", sigma);}
//                     modelOutput[i] = Mathf.Clamp(modelOutput[i] + MSC.RandomGaussian(0f, sigma), -1f, 1f);
//                 }
//                 sigma *= 1 - epsilon;

//                 // Connect to Input Provider
//                 ControllerInput input = Mediator.GetControllerInput(modelOutput, policy.name);
//                 if (input.movement.x == 0 && input.movement.y == 0) numStationary++;
//                 else numStationary = 0;
//                 directionBuffer.Add(input.movement.normalized);
//                 if (directionBuffer.Count >= 5) directionBuffer.RemoveAt(0);

//                 ControllerDelta delta = Mediator.GetInputDelta(ref lastControllerInput, ref input);
//                 inputReceiver.InputControls(ref input, ref delta);
//                 lastControllerInput = input;

//                 UnityEngine.Vector3 line = new UnityEngine.Vector3(input.movement.x, 0f, input.movement.y);
//                 UnityEngine.Debug.DrawLine(transform.position, transform.position + line, Color.green, 0f);

//                 if (debug)
//                 {
//                     UnityEngine.Debug.Log($"Controller input: {input}, Controller delta: {delta}");
//                     UnityEngine.Debug.Log($"Input provider: {inputProvider}");
//                     UnityEngine.Debug.Log($"Input receiver: {inputReceiver}");
//                 }

//                 // Remember state
//                 pendingState = obs;
//                 pendingAction = modelOutput;
//                 hasPending = true;
//             } 
//             else {
//                 stepCount = 0; // Reset step count if the limit is reached

//                 if (training && buffer.Count() >= Mathf.Max(bufferFillLevel, 1))
//                 {
//                     for (int i = 0; i < numSteps; i++) // ?
//                     {
//                         miniBatch = GetMiniBatch();
//                         int numBatches = Mathf.Min(miniBatch.Count, batchSize);

//                         if (diagnoseNow && diagnosisMode)
//                         {
//                             float avgReward = Diagnostics.GetAvgReward(ref miniBatch);
//                             float rewardVariance = Diagnostics.GetRewardVariance(ref miniBatch, avgReward);
//                             float rewardProportion = Diagnostics.GetRewardProportion(ref miniBatch);

//                             metricsLog.Add("average", avgReward, "[DDPG] Minibatch Reward");
//                             metricsLog.Add("variance", rewardVariance, "[DDPG] Minibatch Reward");
//                             metricsLog.Add("proportion", rewardProportion, "[DDPG] Minibatch Reward");
//                         }

//                         float criticLoss = 0;
//                         float criticLossGrad = 0;
//                         Initialization.ZeroOutWeightAndBiasGrads(ref QFunction);
//                         foreach (Sample sample in miniBatch)
//                         {
//                             targetPolicy.ForwardPass(sample.translatedState_t_plus_1);
//                             List<float> QFunctionInput = MSC.CombineLists(sample.translatedState_t_plus_1, targetPolicy.Output());
//                             if (debug) UnityEngine.Debug.Log($"[INFO] Forward pass of target Q-function with state {string.Join(", ", sample.translatedState_t_plus_1)} and action {string.Join(", ", targetPolicy.Output())} \nGiven {string.Join(", ", QFunctionInput)}");
//                             targetQFunction.ForwardPass(QFunctionInput);
//                             float target = sample.reward + (sample.done ? 0f : gamma * targetQFunction.Output()[0]);
//                             if (debug)  UnityEngine.Debug.Log($"[INFO] Target Q value: {target} for sample with reward {sample.reward} and done {sample.done}");
//                             QFunction.ForwardPass(MSC.CombineLists(sample.translatedState_t, sample.action_t), debug, metricsLog);
//                             float estimate = QFunction.Output()[0];
//                             criticLoss += Mathf.Pow(target - estimate, 2);
//                             criticLossGrad = AI.Calculation.Gradient.CalcMSEGrad(estimate, target);
//                             QFunction.BackPass(null, criticLossGrad, numBatches, debug, metricsLog);
//                             if (debug) UnityEngine.Debug.Log($"[INFO] Q Function backpass on gradients {string.Join(", ", criticLossGrad)}");
//                         }
//                         if (diagnoseNow && diagnosisMode) { metricsLog.Add("[DDPG] Critic Loss (minibatch avg)", criticLoss); }

//                         QFunction.UpdatePass(debug, metricsLog);
//                         if (diagnoseNow && diagnosisMode) 
//                         {
//                             RecordLayerActivity(ref QFunction, "Q function", "DDPG", metricsLog);
//                             RecordLayerGradActivity(ref QFunction, "Q function Grad", "DDPG", metricsLog);
//                         }

//                         try
//                         {
//                             float actorLoss = 0f;
//                             List<float> actorLossGrads = new();
//                             for (int j = 0; j < policy.layerSizes[policy.layerSizes.Count - 1]; j++) {actorLossGrads.Add(0f);}
//                             Initialization.ZeroOutWeightAndBiasGrads(ref policy);
//                             foreach (Sample sample in miniBatch)
//                             {
//                                 policy.ForwardPass(sample.translatedState_t);
//                                 QFunction.ForwardPass(MSC.CombineLists(sample.translatedState_t, policy.Output()));
//                                 QFunction.NarrowBackPass(null, 1f);
//                                 if (debug) UnityEngine.Debug.Log($"[INFO] [A] Forward pass of Q function with state {string.Join(", ", sample.translatedState_t)} and action {string.Join(", ", policy.Output())} \nGiven {string.Join(", ", MSC.CombineLists(sample.translatedState_t, policy.Output()))}");
//                                 List<float> inputGrads = QFunction.GetInputGrads();
//                                 if (debug) UnityEngine.Debug.Log($"[INFO] [A] Back pass of Q function with {QFunction.Output()[0]} gives gradients {string.Join(", ", inputGrads)}");
//                                 List<float> actionGrads = new List<float>(); for (int j = 0; j < sample.action_t.Length; j++) {actionGrads.Add(-inputGrads[inputGrads.Count - sample.action_t.Length + j]);}
//                                 actorLoss += QFunction.Output()[0] / numBatches;
//                                 for (int j = 0; j < actionGrads.Count; j++) {actorLossGrads[j] += actionGrads[j] / -numBatches;}
//                                 policy.BackPass(null, actionGrads, numBatches);
//                                 if (debug) UnityEngine.Debug.Log($"[INFO] [A] Policy backpass on gradients {string.Join(", ", actorLossGrads)}");
//                             }
//                             if (diagnoseNow && diagnosisMode) 
//                             { 
//                                 float actorLossMin = float.PositiveInfinity;
//                                 float actorLossMax = float.NegativeInfinity;
//                                 float actorLossMean = 0f;
//                                 for (int j = 0; j < actorLossGrads.Count; j++) 
//                                 {
//                                     if (actorLossGrads[j] < actorLossMin) actorLossMin = actorLossGrads[j];
//                                     if (actorLossGrads[j] > actorLossMax) actorLossMax = actorLossGrads[j];
//                                     actorLossMean += actorLossGrads[j] / actorLossGrads.Count;
//                                 }
//                                 metricsLog.Add("[DDPG] Actor Reward (minibatch avg Q estimate)", actorLoss);     
//                                 metricsLog.Add("min", actorLossMin, "[DDPG] Actor Reward Grads (minibatch avg)"); 
//                                 metricsLog.Add("max", actorLossMax, "[DDPG] Actor Reward Grads (minibatch avg)"); 
//                                 metricsLog.Add("mean", actorLossMean, "[DDPG] Actor Reward Grads (minibatch avg)"); 
//                             }

//                             policy.UpdatePass(debug, metricsLog);
//                             if (diagnoseNow && diagnosisMode) 
//                             {
//                                 RecordLayerActivity(ref policy, "policy", "DDPG", metricsLog);
//                                 RecordLayerGradActivity(ref policy, "policy Grad", "DDPG", metricsLog);
//                             }

//                             Initialization.ExponentialMovingAverage(ref targetQFunction, ref QFunction, tau);
//                             if (diagnoseNow && diagnosisMode) 
//                             {
//                                 RecordLayerActivity(ref targetQFunction, "target Q function", "DDPG", metricsLog);
//                             }

//                             Initialization.ExponentialMovingAverage(ref targetPolicy, ref policy, tau);
//                             if (diagnoseNow && diagnosisMode) 
//                             {
//                                 RecordLayerActivity(ref targetPolicy, "target policy", "DDPG", metricsLog);
//                             }
//                         }
//                         catch (System.Exception e)
//                         {
//                             UnityEngine.Debug.LogError($"[ACTOR] {e}");
//                             throw;
//                         }
//                     }
//                 }
//             }
//         }

//         public List<Sample> GetMiniBatch()
//         {
//             // Sample replay buffer uniformally without replacement
//             int count = buffer.Count();
//             int size = Mathf.Min(batchSize, count);
//             List<Sample> batch = new List<Sample>();
//             if (size == 0) return batch;

//             if (shuffleIndices.Length != count)
//             {
//                 shuffleIndices = new int[count];
//                 for (int i = 0; i < count; i++) {shuffleIndices[i] = i;}
//             }

//             for (int i = 0; i < size; i++)
//             {
//                 int j = UnityEngine.Random.Range(i, count);
//                 (shuffleIndices[i], shuffleIndices[j]) = (shuffleIndices[j], shuffleIndices[i]); // swap places
//                 batch.Add(buffer.GetSample(shuffleIndices[i])); // add random sample to minibatch
//             }

//             return batch;
//         }

//         public void GetParameters()
//         {
//             // TODO: Make more flexible
//             sigma = modelSpec.HyperParameters[0].optimizerArgs.sigma;
//             // delta = modelSpec.HyperParameters[0].optimizerArgs.delta;
//             alpha = modelSpec.HyperParameters[0].optimizerArgs.alpha;
//             gamma = modelSpec.HyperParameters[0].optimizerArgs.gamma;
//             tau = modelSpec.HyperParameters[0].optimizerArgs.tau;
//             epsilon = modelSpec.HyperParameters[0].optimizerArgs.epsilon;
//             // beta = modelSpec.HyperParameters[0].optimizerArgs.beta;
//             // lambda = modelSpec.HyperParameters[0].optimizerArgs.lambda;
//             mu = modelSpec.HyperParameters[0].optimizerArgs.mu;
//             replayBufferSize = modelSpec.HyperParameters[0].ReplayBufferSize;
//             batchSize = modelSpec.HyperParameters[0].BatchSize;
//             numSteps = modelSpec.HyperParameters[0].NumStepsPerIteration;
//             epochs = modelSpec.HyperParameters[0].Epochs;
//         }

//         public static void RecordLayerActivity (ref SubModel model, string name, string algorithm, MetricsLog metricsLog)
//         {
//             MeanMinMaxStd(ref model, model.activations, model.preActivations, model.biases, model.weights, name, algorithm, metricsLog);
//         }

//         public static void RecordLayerGradActivity (ref SubModel model, string name, string algorithm, MetricsLog metricsLog)
//         {
//             MeanMinMaxStd(ref model, model.activationGrads, model.preActivationGrads, model.biasGrads, model.weightGrads, name, algorithm, metricsLog);
//         }

//         public static void MeanMinMaxStd (ref SubModel model, NativeArray<float> activations, NativeArray<float> preActivations, NativeArray<float> biases, NativeArray<float> weights, string name, string algorithm, MetricsLog metricsLog)
//         {
//             // List<float> collectedWeights = new();
//             // for (int i = 0; i < weights.Length; i++) {collectedWeights.Add(weights[i]);}
//             // UnityEngine.Debug.Log($"[INFO] Confirm received weights: \nWeights: {string.Join(", ", collectedWeights)}");
//             List<float> stds, means, mins, maxs, prop_dead;
//             (means, mins, maxs, stds, prop_dead) = Diagnostics.GetLayerStdMeanMinMax(ref model.layerTypes, ref activations, ref model.layerSizes, ref model.layerStartIndices);
//             // UnityEngine.Debug.Log($"[INFO] Layer Stats: \nmeans: {string.Join(", ", means)} \nmins: {string.Join(", ", mins)} \nmaxs: {string.Join(", ", maxs)} \nstds: {string.Join(", ", stds)}");
//             for (int i = 0; i < stds.Count; i++)
//             {
//                 metricsLog.Add($"mean", means[i], $"[{algorithm}] {name} Activations (layer {i})");
//                 metricsLog.Add($"min", mins[i], $"[{algorithm}] {name} Activations (layer {i})");
//                 metricsLog.Add($"max", maxs[i], $"[{algorithm}] {name} Activations (layer {i})");
//                 metricsLog.Add($"std", stds[i], $"[{algorithm}] {name} Activations (layer {i})");
//                 metricsLog.Add($"prop dead", prop_dead[i], $"[{algorithm}] {name} Activations (layer {i})");
//             }
//             (means, mins, maxs, stds, prop_dead) = Diagnostics.GetLayerStdMeanMinMax(ref model.layerTypes, ref preActivations, ref model.layerSizes, ref model.layerStartIndices);
//             for (int i = 0; i < stds.Count; i++)
//             {
//                 metricsLog.Add($"mean", means[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
//                 metricsLog.Add($"min", mins[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
//                 metricsLog.Add($"max", maxs[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
//                 metricsLog.Add($"std", stds[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
//                 metricsLog.Add($"prop dead", prop_dead[i], $"[{algorithm}] {name} Pre-Activations (layer {i})");
//             }
//             (means, mins, maxs, stds, prop_dead) = Diagnostics.GetLayerStdMeanMinMax(ref model.layerTypes, ref biases, ref model.layerSizes, ref model.layerStartIndices);
//             for (int i = 0; i < stds.Count; i++)
//             {
//                 metricsLog.Add($"mean", means[i], $"[{algorithm}] {name} Biases (layer {i})");
//                 metricsLog.Add($"min", mins[i], $"[{algorithm}] {name} Biases (layer {i})");
//                 metricsLog.Add($"max", maxs[i], $"[{algorithm}] {name} Biases (layer {i})");
//                 metricsLog.Add($"std", stds[i], $"[{algorithm}] {name} Biases (layer {i})");
//                 metricsLog.Add($"prop dead", prop_dead[i], $"[{algorithm}] {name} Biases (layer {i})");
//             }
//             (means, mins, maxs, stds, prop_dead) = Diagnostics.GetLayerStdMeanMinMax(ref model.layerTypes, ref weights, ref model.weightSizes, ref model.weightStartIndices);
//             for (int i = 0; i < stds.Count; i++)
//             {
//                 metricsLog.Add($"mean", means[i], $"[{algorithm}] {name} Weights (layer {i})");
//                 metricsLog.Add($"min", mins[i], $"[{algorithm}] {name} Weights (layer {i})");
//                 metricsLog.Add($"max", maxs[i], $"[{algorithm}] {name} Weights (layer {i})");
//                 metricsLog.Add($"std", stds[i], $"[{algorithm}] {name} Weights (layer {i})");
//                 metricsLog.Add($"prop dead", prop_dead[i], $"[{algorithm}] {name} Weights (layer {i})");
//             }
//         }

//         public void Dispose()
//         {
//             targetPolicy.Save($"Assets/Main/Model Weights/target_{targetPolicy.name}_{targetPolicy.version}.json");
//             targetPolicy.SaveWeights($"Assets/Main/Model Weights/target_{targetPolicy.name}_{targetPolicy.version}_weights.json");
//             targetPolicy.Dispose();
//             policy.Save($"Assets/Main/Model Weights/{policy.name}_{policy.version}.json");
//             policy.SaveWeights($"Assets/Main/Model Weights/{policy.name}_{policy.version}_weights.json");
//             policy.Dispose();
//             targetQFunction.Save($"Assets/Main/Model Weights/target_{targetQFunction.name}_{targetQFunction.version}.json");
//             targetQFunction.SaveWeights($"Assets/Main/Model Weights/target_{targetQFunction.name}_{targetQFunction.version}_weights.json");
//             targetQFunction.Dispose();
//             QFunction.Save($"Assets/Main/Model Weights/{QFunction.name}_{QFunction.version}.json");
//             QFunction.SaveWeights($"Assets/Main/Model Weights/{QFunction.name}_{QFunction.version}_weights.json");
//             QFunction.Dispose();
//         }

//         public void OnDestroy()
//         {
//             targetPolicy.Save($"Assets/Main/Model Weights/target_{targetPolicy.name}_{targetPolicy.version}.json");
//             targetPolicy.SaveWeights($"Assets/Main/Model Weights/target_{targetPolicy.name}_{targetPolicy.version}_weights.json");
//             targetPolicy.Dispose();
//             policy.Save($"Assets/Main/Model Weights/{policy.name}_{policy.version}.json");
//             policy.SaveWeights($"Assets/Main/Model Weights/{policy.name}_{policy.version}_weights.json");
//             policy.Dispose();
//             targetQFunction.Save($"Assets/Main/Model Weights/target_{targetQFunction.name}_{targetQFunction.version}.json");
//             targetQFunction.SaveWeights($"Assets/Main/Model Weights/target_{targetQFunction.name}_{targetQFunction.version}_weights.json");
//             targetQFunction.Dispose();
//             QFunction.Save($"Assets/Main/Model Weights/{QFunction.name}_{QFunction.version}.json");
//             QFunction.SaveWeights($"Assets/Main/Model Weights/{QFunction.name}_{QFunction.version}_weights.json");
//             QFunction.Dispose();
//         }
//     }
// }