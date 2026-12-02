// using UnityEngine;
// using AI.Calculation;
// using System.Collections.Generic;
// using Unity.Collections;
// using AI.Observation;
// using AI.Saving;
// using System.Diagnostics;
// using System.Numerics;
// using AI.Observation.Entity_Tracking;
// using System;
// using UnityEngine.UI;
// using UnityEditor.Build.Content;

// namespace AI.Controller
// {
//     public class SAC : MonoBehaviour
//     {
//         [SerializeField] private bool debug = false;
//         // Inference rate
//         [SerializeField] private int framesPerInference = 1;
//         private int frameCounter = 0;
//         [SerializeField] private bool diagnosisMode = true;
//         private int diagnosisCounter = 0;
//         [SerializeField] private int inferencePerDiagnosis = 50;
//         [SerializeField] private MetricsLog metricsLog;

//         // Model specification, initialization, and training parameters
//         [SerializeField] private ModelSpecAsset modelSpec;
//         private SubModel policy;
//         private SubModel joystickHead;
//         private SubModel buttonHead;
//         private SubModel QFunction1;
//         private SubModel QFunction2;
//         private SubModel QTarget1;
//         private SubModel QTarget2;
//         private bool loaded = true;
//         private int epochs = 20000;
//         [SerializeField] private float rewardScale;

//         private float tau = 0.5f; // Exponential moving average coefficient
//         private float alpha = 0.2f; // Entropy coefficient
//         private float gamma = 0.95f; // Discount factor for future rewards
//         private float mu = 0f; // Exploration threshold
//         private float sigma = 0.15f; // Exploration standard deviation
//         private float epsilon = 0.001f; // Exploration decay rate
//         private int replayBufferSize = 1000; // Size of the replay buffer
//         private int batchSize = 64; // Size of the mini-batch for gradient updates
//         [SerializeField] private bool training = true;
//         private int numSteps = 1;
//         private int stepCount = 0;
//         private float logAlpha = 0;
//         [SerializeField] private float alphaLR = 0.001f;
//         [SerializeField] private float targetEntropy = -3f;

//         // Replay buffer, input handling, and state translation
//         private ReplayBuffer buffer;
//         private ReplayBuffer subBuffer;
//         private int[] shuffleIndices = new int[0];
//         private int[] shuffleSubIndices = new int[0];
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
//         [SerializeField] private int maxEpochSteps;
//         private List<float> translatedState;
//         private StateParameters stateParameters;
//         private RewardBuffer rewardBuffer;
//         private int numStationary = 0;
//         private int elapsedSteps = 0;
//         private List<UnityEngine.Vector2> directionBuffer;
//         private LevelResetter levelResetter;
//         private CollectableManager collectableManager;
//         private DeathManager deathManager;
//         [SerializeField] private Curriculum curriculum;
//         [SerializeField] private float defaultShapingScale = 2f;
//         [SerializeField] private float defaultExplorationBeta = 0f;
//         [SerializeField] private float explorationCellSize = 1f;
//         private ExplorationBonus exploration;
//         private Curriculum.StageSettings stageSettings;
//         private int episodeCoins = 0;

//         // Start is called once before the first execution of Update after the MonoBehaviour is created
//         void Start()
//         {
//             // TODO: He initialization 
//             GetParameters();
//             metricsLog.metrics.Clear();

//             policy = new SubModel(modelSpec, "actor");
//             if (debug) UnityEngine.Debug.Log($"Initializing policy: \nLayer Types: {string.Join(", ", policy.layerTypes)}, \n Nodes: {string.Join(", ", policy.layerSizes)}, \n Weights: {string.Join(", ", policy.weightSizes)}");
//             try {
//                 policy.Load($"Assets/Main/Model Weights/{policy.name}_{policy.version}.json");
//                 policy.LoadWeights($"Assets/Main/Model Weights/{policy.name}_{policy.version}_weights.json");
//             }
//             catch (System.Exception) { Initialization.HeInitialization(ref policy); loaded = false; UnityEngine.Debug.Log("Initialized policy"); }
//             RecordLayerActivity(ref policy, "policy", "SAC", metricsLog);


//             joystickHead = new SubModel(modelSpec, "joystick head");
//             if (debug) UnityEngine.Debug.Log($"Initializing joystick head: \nLayer Types: {string.Join(", ", joystickHead.layerTypes)}, \n Nodes: {string.Join(", ", joystickHead.layerSizes)}, \n Weights: {string.Join(", ", joystickHead.weightSizes)}");
//             try {
//                 joystickHead.Load($"Assets/Main/Model Weights/{joystickHead.name}_{joystickHead.version}.json");
//                 joystickHead.LoadWeights($"Assets/Main/Model Weights/{joystickHead.name}_{joystickHead.version}_weights.json");
//             }
//             catch (System.Exception) { Initialization.HeInitialization(ref joystickHead); loaded = false; UnityEngine.Debug.Log("Initialized joystickHead"); }
//             RecordLayerActivity(ref joystickHead, "joystick head", "SAC", metricsLog);


//             buttonHead = new SubModel(modelSpec, "button head");
//             if (debug) UnityEngine.Debug.Log($"Initializing button head: \nLayer Types: {string.Join(", ", buttonHead.layerTypes)}, \n Nodes: {string.Join(", ", buttonHead.layerSizes)}, \n Weights: {string.Join(", ", buttonHead.weightSizes)}");
//             try {
//                 buttonHead.Load($"Assets/Main/Model Weights/{buttonHead.name}_{buttonHead.version}.json");
//                 buttonHead.LoadWeights($"Assets/Main/Model Weights/{buttonHead.name}_{buttonHead.version}_weights.json");
//             }
//             catch (System.Exception) { Initialization.HeInitialization(ref buttonHead); loaded = false; UnityEngine.Debug.Log("Initialized buttonHead"); }
//             RecordLayerActivity(ref buttonHead, "button head", "SAC", metricsLog);


//             QFunction1 = new SubModel(modelSpec, "critic1");
//             if (debug) UnityEngine.Debug.Log($"Initializing target Q Function: \nLayer Types: {string.Join(", ", QFunction1.layerTypes)}, \n Nodes: {string.Join(", ", QFunction1.layerSizes)}, \n Weights: {string.Join(", ", QFunction1.weightSizes)}");
//             try {
//                 QFunction1.Load($"Assets/Main/Model Weights/{QFunction1.name}_{QFunction1.version}.json");
//                 QFunction1.LoadWeights($"Assets/Main/Model Weights/{QFunction1.name}_{QFunction1.version}_weights.json");
//             }
//             catch (System.Exception) { Initialization.HeInitialization(ref QFunction1); loaded = false; UnityEngine.Debug.Log("Initialized QFunction1"); }
//             RecordLayerActivity(ref QFunction1, "Q function 1", "SAC", metricsLog);


//             QFunction2 = new SubModel(modelSpec, "critic2");
//             if (debug) UnityEngine.Debug.Log($"Initializing Q Function: \nLayer Types: {string.Join(", ", QFunction2.layerTypes)}, \n Nodes: {string.Join(", ", QFunction2.layerSizes)}, \n Weights: {string.Join(", ", QFunction2.weightSizes)}");
//             try {
//                 QFunction2.Load($"Assets/Main/Model Weights/{QFunction2.name}_{QFunction2.version}.json");
//                 QFunction2.LoadWeights($"Assets/Main/Model Weights/{QFunction2.name}_{QFunction2.version}_weights.json");
//             }
//             catch (System.Exception) { Initialization.HeInitialization(ref QFunction2); loaded = false; UnityEngine.Debug.Log("Initialized QFunction2"); }
//             RecordLayerActivity(ref QFunction2, "Q function 2", "SAC", metricsLog);
            

//             QTarget1 = new SubModel(modelSpec, "critic1");
//             if (debug) UnityEngine.Debug.Log($"Initializing target Q Function: \nLayer Types: {string.Join(", ", QTarget1.layerTypes)}, \n Nodes: {string.Join(", ", QTarget1.layerSizes)}, \n Weights: {string.Join(", ", QTarget1.weightSizes)}");
//             try {
//                 QTarget1.Load($"Assets/Main/Model Weights/target_{QTarget1.name}_{QTarget1.version}.json");
//                 QTarget1.LoadWeights($"Assets/Main/Model Weights/target_{QTarget1.name}_{QTarget1.version}_weights.json");
//             }
//             catch (System.Exception) { Initialization.HeInitialization(ref QTarget1); loaded = false; UnityEngine.Debug.Log("Initialized QTarget1"); }
//             RecordLayerActivity(ref QTarget1, "target Q function 1", "SAC", metricsLog);


//             QTarget2 = new SubModel(modelSpec, "critic2");
//             if (debug) UnityEngine.Debug.Log($"Initializing target Q Function: \nLayer Types: {string.Join(", ", QTarget2.layerTypes)}, \n Nodes: {string.Join(", ", QTarget2.layerSizes)}, \n Weights: {string.Join(", ", QTarget2.weightSizes)}");
//             try {
//                 QTarget2.Load($"Assets/Main/Model Weights/target_{QTarget2.name}_{QTarget2.version}.json");
//                 QTarget2.LoadWeights($"Assets/Main/Model Weights/target_{QTarget2.name}_{QTarget2.version}_weights.json");
//             }
//             catch (System.Exception) { Initialization.HeInitialization(ref QTarget2); loaded = false; UnityEngine.Debug.Log("Initialized QTarget2"); }
//             RecordLayerActivity(ref QTarget2, "target Q function 2", "SAC", metricsLog);


//             string incrementString(string value)
//             {
//                 string[] parts = value.Split('-');
//                 int secondNumber = int.Parse(parts[^2]);
//                 secondNumber++;
//                 parts[^2] = secondNumber.ToString();
//                 return string.Join('-', parts);
//             }
//             UnityEngine.Debug.Log($"Loaded = {loaded}");
//             if (loaded && training)
//             {
//                 policy.version = incrementString(policy.version);
//                 buttonHead.version = incrementString(buttonHead.version);
//                 joystickHead.version = incrementString(joystickHead.version);
//                 QFunction1.version = incrementString(QFunction1.version);
//                 QFunction2.version = incrementString(QFunction2.version);
//                 QTarget1.version = incrementString(QTarget1.version);
//                 QTarget2.version = incrementString(QTarget2.version);
//             }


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
//                 stage = this.stage,
//                 shapingScale = defaultShapingScale
//             };

//             exploration = new ExplorationBonus(explorationCellSize);
//             if (curriculum == null) curriculum = GetComponent<Curriculum>();
//             BeginEpisode();

//             // Initialize Buffer
//             buffer = new ReplayBuffer(replayBufferSize);
//             subBuffer = new ReplayBuffer(replayBufferSize);
//             rewardBuffer = ObservationManager.GetRewardBuffer(stateParameters, elapsedSteps);

//             State currentState = ObservationManager.GetState(stateParameters);
//             if (debug) UnityEngine.Debug.Log($"Initial state: Exo observations: {currentState.exoObservations.nearestCoin.Count} x 3, \n Endo observations: {(currentState.endoObservation.velocity != null)} true implies 3, \nEnv observations: {currentState.environmentObservations.localEdges.Count}");
//             translatedState = ObservationManager.TranslateState(currentState);

//             // Empty controller input
//             lastControllerInput = new ControllerInput() {movement = UnityEngine.Vector2.zero, buttonA = false};

//             // UnityEngine.Debug.Log($"[INFO] sigma = {sigma}");
//             directionBuffer = new();

//             Initialization.CopyWeightsAndBiases(ref QTarget1, ref QFunction1);
//             Initialization.CopyWeightsAndBiases(ref QTarget2, ref QFunction2);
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
//                 elapsedSteps++;

//                 // Observe current state
//                 State currentState = ObservationManager.GetState(stateParameters);
//                 List<float> obs = ObservationManager.TranslateState(currentState);

//                 if (!hasPending)
//                 {
//                     rewardBuffer = ObservationManager.GetRewardBuffer(stateParameters, elapsedSteps);
//                 }
//                 else
//                 {
//                     // Score previous state
//                     (float reward, RewardBuffer newRewardBuffer, bool done, bool truncated, bool coinCollected) = ObservationManager.CalculateReward(rewardBuffer, stateParameters, gamma, numStationary, elapsedSteps, directionBuffer, maxEpochSteps);
//                     rewardBuffer = newRewardBuffer;
//                     metricsLog.Add("Environment Reward", reward);

//                     float beta = stageSettings != null ? stageSettings.explorationBeta : defaultExplorationBeta;
//                     float bonus = exploration.Visit(transform.position, beta);
//                     reward += bonus;
//                     metricsLog.Add("Exploration Bonus", bonus);

//                     if (coinCollected) // TODO: Make more dynamic/fix in general
//                     {
//                         episodeCoins++;
//                         for (int k = 5; k <= 8; k++) obs[k] = 0;
//                     }

//                     Sample sample = new()
//                     {
//                         translatedState_t = pendingState,
//                         action_t = pendingAction,
//                         reward = reward * rewardScale,
//                         translatedState_t_plus_1 = obs,
//                         done = done
//                     };
//                     buffer.Add(sample);
//                     if (coinCollected) subBuffer.Add(sample);
//                     stepCount++;

//                     if (coinCollected) UnityEngine.Debug.Log($"[INFO] [D] Coin Collected: \nSee previous distance: {sample.translatedState_t[5]}, {sample.translatedState_t[6]}, {sample.translatedState_t[7]} \nSee next distance: {sample.translatedState_t_plus_1[5]}, {sample.translatedState_t_plus_1[6]}, {sample.translatedState_t_plus_1[7]}");

//                     if (done || truncated)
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

//                             metricsLog.Add("length", episodeLength, "[SAC] Episode Lengths");
//                             metricsLog.Add("total reward", totalReward, "[SAC] Episode Metrics");
//                             metricsLog.Add("reward average", avgReward, "[SAC] Episode Metrics");
//                             metricsLog.Add("reward variance", rewardVariance, "[SAC] Episode Metrics");
//                             metricsLog.Add("reward proportion", rewardProportion, "[SAC] Episode Metrics");
//                         }

//                         bool success = episodeCoins >= BigCoin.Instance.Count;
//                         if (curriculum != null && curriculum.HasStages)
//                         {
//                             curriculum.OnEpisodeEnd(success);
//                             UnityEngine.Debug.Log($"[CURRICULUM] stage {curriculum.EpisodeStage}/{curriculum.CurrentStage} | " +
//                                 $"coins {episodeCoins}/{BigCoin.Instance.Count} | steps {elapsedSteps}/{maxEpochSteps} | " +
//                                 $"terminal {done}, truncated {truncated} | success rate {curriculum.SuccessRate:P0}");
//                             metricsLog.Add("curriculum stage", curriculum.CurrentStage);
//                             metricsLog.Add("success rate", curriculum.SuccessRate);
//                         }
//                         metricsLog.Add("cells visited", exploration.CellsVisited);
//                         BeginEpisode();

//                         hasPending = false;
//                         elapsedSteps = 0;

//                         return;
//                     }
//                 }

//                 // Run Inference

//                 policy.ForwardPass(obs, debug, metricsLog);
//                 List<float> policyOutput = MSC.NativeArrayToList(policy.Output());
//                 joystickHead.ForwardPass(policyOutput, debug, metricsLog);
//                 buttonHead.ForwardPass(policyOutput, debug, metricsLog);
//                 modelOutput = MSC.CombineLists(joystickHead.Output(), buttonHead.Output()).ToArray();

//                 // Sample action
//                 float dir1 = MathF.Tanh(MSC.RandomGaussian(modelOutput[0], Mathf.Exp(Mathf.Clamp(modelOutput[1], -20, 2))));
//                 float dir2 = MathF.Tanh(MSC.RandomGaussian(modelOutput[2], Mathf.Exp(Mathf.Clamp(modelOutput[3], -20, 2))));
//                 bool buttonPress = MSC.RandomBernoulli(1f / (1f + Mathf.Exp(-modelOutput[4])));

//                 // Connect to Input Provider
//                 ControllerInput input = Mediator.GetControllerInputVerbose(dir1, dir2, buttonPress);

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
//                 pendingAction = new float[] { dir1, dir2, buttonPress ? 1f : 0f};
//                 hasPending = true;
//             } 
//             else {
//                 stepCount = 0; // Reset step count if the limit is reached

//                 if (training && buffer.Count() >= Mathf.Max(bufferFillLevel, 1))
//                 {
//                     for (int i = 0; i < numSteps; i++) // ?
//                     {
//                         miniBatch = GetMiniBatch(subBuffer, 0.15f);
//                         int numBatches = Mathf.Min(miniBatch.Count, batchSize);

//                         if (diagnoseNow && diagnosisMode)
//                         {
//                             float avgReward = Diagnostics.GetAvgReward(ref miniBatch);
//                             float rewardVariance = Diagnostics.GetRewardVariance(ref miniBatch, avgReward);
//                             float rewardProportion = Diagnostics.GetRewardProportion(ref miniBatch);

//                             metricsLog.Add("average", avgReward, "[SAC] Minibatch Reward");
//                             metricsLog.Add("variance", rewardVariance, "[SAC] Minibatch Reward");
//                             metricsLog.Add("proportion", rewardProportion, "[SAC] Minibatch Reward");
//                         }

//                         float logAlphaGradAccum = 0;

//                         Initialization.ZeroOutWeightAndBiasGrads(ref policy);
//                         Initialization.ZeroOutWeightAndBiasGrads(ref joystickHead);
//                         Initialization.ZeroOutWeightAndBiasGrads(ref buttonHead);
//                         Initialization.ZeroOutWeightAndBiasGrads(ref QFunction1);
//                         Initialization.ZeroOutWeightAndBiasGrads(ref QFunction2);
//                         foreach (Sample sample in miniBatch)
//                         {
//                             // Train Q Functions
                            
//                             // Sample new action from policy at next state
//                             policy.ForwardPass(sample.translatedState_t_plus_1, debug, metricsLog);
//                             List<float> policyOutput = MSC.NativeArrayToList(policy.Output());
//                             joystickHead.ForwardPass(policyOutput, debug, metricsLog);
//                             buttonHead.ForwardPass(policyOutput, debug, metricsLog);
//                             modelOutput = MSC.CombineLists(joystickHead.Output(), buttonHead.Output()).ToArray();

//                             float rho_dir1 = modelOutput[1];
//                             float rho_dir2 = modelOutput[3];
//                             bool rho_dir1_clamped = rho_dir1 < -20 || rho_dir1 > 2;
//                             bool rho_dir2_clamped = rho_dir2 < -20 || rho_dir2 > 2;
//                             float sigma_dir1 = Mathf.Exp(Mathf.Clamp(rho_dir1, -20, 2));
//                             float sigma_dir2 = Mathf.Exp(Mathf.Clamp(rho_dir2, -20, 2));
//                             (float u1, float epsilon1) = MSC.ReparameterizedGaussian(modelOutput[0], sigma_dir1);
//                             float dir1 = MathF.Tanh(u1);
//                             (float u2, float epsilon2) = MSC.ReparameterizedGaussian(modelOutput[2], sigma_dir2);
//                             float dir2 = MathF.Tanh(u2);
//                             float lambda_btn = Mathf.Clamp(modelOutput[4], -20, 20);
//                             float buttonPress = MSC.SoftBernoulli(lambda_btn, tau);
//                             float hardPress = buttonPress > 0.5f ? 1f : 0f;

//                             Check("rho1", rho_dir1); Check("rho2", rho_dir2);
//                             Check("sigma1", sigma_dir1); Check("sigma2", sigma_dir2);
//                             Check("u1", u1); Check("u2", u2);
//                             Check("epsilon1", epsilon1); Check("epsilon2", epsilon2);
//                             Check("dir1", dir1); Check("dir2", dir2);
//                             Check("lambda", lambda_btn); Check("button", buttonPress); Check("hard button", hardPress);

//                             // Evaluate action taken
//                             var criticInput = MSC.CombineLists(sample.translatedState_t_plus_1, new List<float> { dir1, dir2, hardPress });
//                             QTarget1.ForwardPass(criticInput, debug, metricsLog);
//                             if (diagnoseNow && diagnosisMode) { metricsLog.Add("[SAC] Target Q Function 1 Output", QTarget1.Output()[0]); }
//                             QTarget2.ForwardPass(criticInput, debug, metricsLog);
//                             if (diagnoseNow && diagnosisMode) { metricsLog.Add("[SAC] Target Q Function 2 Output", QTarget2.Output()[0]); }

//                             int doneMask = sample.done ? 0 : 1;
//                             float Jacobian_dir1 = 2f * (Mathf.Log(2f) - u1 - MSC.Softplus(-2f * u1));
//                             float Jacobian_dir2 = 2f * (Mathf.Log(2f) - u2 - MSC.Softplus(-2f * u2));
//                             float logpi_dir1 = -0.5f * epsilon1 * epsilon1 - rho_dir1 - 0.5f * Mathf.Log(2f * Mathf.PI) - Jacobian_dir1;
//                             float logpi_dir2 = -0.5f * epsilon2 * epsilon2 - rho_dir2 - 0.5f * Mathf.Log(2f * Mathf.PI) - Jacobian_dir2;
//                             float p = 1f / (1f + Mathf.Exp(-lambda_btn));
//                             float logpi_buttonPress = p * Mathf.Log(p + 1e-6f) + (1f - p) * Mathf.Log(1f - p + 1e-6f);
//                             float logpi = logpi_dir1 + logpi_dir2 + logpi_buttonPress;
//                             float value = sample.reward + gamma * doneMask * (Mathf.Min(QTarget1.Output()[0], QTarget2.Output()[0]) - alpha * logpi);
//                             if (diagnoseNow && diagnosisMode) { metricsLog.Add("[SAC] Target Value", value); }

//                             Check("jacobian1", Jacobian_dir1); Check("jacobian2", Jacobian_dir2);
//                             Check("logpi dir1", logpi_dir1); Check("logpi dir2", logpi_dir2); Check("logpi button", logpi_buttonPress);
//                             Check("logpi", logpi);
//                             Check("sigmoid", p); 
//                             Check("value", value);

//                             // Train real Q functions
                            
//                             // Sample new action from policy at this state
//                             // policy.ForwardPass(sample.translatedState_t, debug, metricsLog);
//                             // policyOutput = MSC.NativeArrayToList(policy.Output());
//                             // joystickHead.ForwardPass(policyOutput, debug, metricsLog);
//                             // buttonHead.ForwardPass(policyOutput, debug, metricsLog);
//                             // modelOutput = MSC.CombineLists(joystickHead.Output(), buttonHead.Output()).ToArray();

//                             // (u1, _) = MSC.ReparameterizedGaussian(modelOutput[0], sigma_dir1);
//                             // dir1 = MathF.Tanh(u1);
//                             // (u2, _) = MSC.ReparameterizedGaussian(modelOutput[2], sigma_dir2);
//                             // dir2 = MathF.Tanh(u2);
//                             // lambda_btn = modelOutput[4];
//                             // buttonPress = MSC.SoftBernoulli(lambda_btn, tau); 

//                             // Sample new value prediction
//                             criticInput = MSC.CombineLists(sample.translatedState_t, sample.action_t);
//                             QFunction1.ForwardPass(criticInput, debug, metricsLog);
//                             QFunction2.ForwardPass(criticInput, debug, metricsLog);

//                             // Update based on estimated value
//                             float Q1LossGrad = QFunction1.optimizerArgs.lambda * (QFunction1.Output()[0] - value);
//                             float Q2LossGrad = QFunction2.optimizerArgs.lambda * (QFunction2.Output()[0] - value);
                            
//                             Check("Q1LossGrad", Q1LossGrad); Check("Q2LossGrad", Q2LossGrad);

//                             QFunction1.BackPass(null, Q1LossGrad, numBatches, debug, metricsLog);
//                             if (diagnoseNow && diagnosisMode) { metricsLog.Add("[SAC] Q Function 1 Loss Gradient", Q1LossGrad); }

//                             QFunction2.BackPass(null, Q2LossGrad, numBatches, debug, metricsLog);
//                             if (diagnoseNow && diagnosisMode) { metricsLog.Add("[SAC] Q Function 2 Loss Gradient", Q2LossGrad); }


//                             // Train actor
                            
//                             // Sample new action from policy at this state
//                             policy.ForwardPass(sample.translatedState_t, debug, metricsLog);
//                             policyOutput = MSC.NativeArrayToList(policy.Output());
//                             joystickHead.ForwardPass(policyOutput, debug, metricsLog);
//                             buttonHead.ForwardPass(policyOutput, debug, metricsLog);
//                             modelOutput = MSC.CombineLists(joystickHead.Output(), buttonHead.Output()).ToArray();

//                             rho_dir1 = modelOutput[1];
//                             rho_dir2 = modelOutput[3];
//                             rho_dir1_clamped = rho_dir1 < -20 || rho_dir1 > 2;
//                             rho_dir2_clamped = rho_dir2 < -20 || rho_dir2 > 2;
//                             sigma_dir1 = Mathf.Exp(Mathf.Clamp(rho_dir1, -20, 2));
//                             sigma_dir2 = Mathf.Exp(Mathf.Clamp(rho_dir2, -20, 2));
//                             (u1, epsilon1) = MSC.ReparameterizedGaussian(modelOutput[0], sigma_dir1);
//                             dir1 = MathF.Tanh(u1);
//                             (u2, epsilon2) = MSC.ReparameterizedGaussian(modelOutput[2], sigma_dir2);
//                             dir2 = MathF.Tanh(u2);
//                             lambda_btn = Mathf.Clamp(modelOutput[4], -20, 20);
//                             p = 1f / (1f + Mathf.Exp(-lambda_btn));
//                             buttonPress = MSC.SoftBernoulli(lambda_btn, tau);
//                             hardPress = buttonPress > 0.5f ? 1f : 0f;

//                             Check("rho1", rho_dir1); Check("rho2", rho_dir2);
//                             Check("sigma1", sigma_dir1); Check("sigma2", sigma_dir2);
//                             Check("u1", u1); Check("u2", u2);
//                             Check("epsilon1", epsilon1); Check("epsilon2", epsilon2);
//                             Check("dir1", dir1); Check("dir2", dir2);
//                             Check("lambda", lambda_btn); Check("soft button", buttonPress); Check("hard button", hardPress);

//                             // Learn alpha
//                             Jacobian_dir1 = 2f * (Mathf.Log(2f) - u1 - MSC.Softplus(-2f * u1));
//                             Jacobian_dir2 = 2f * (Mathf.Log(2f) - u2 - MSC.Softplus(-2f * u2));
//                             logpi_dir1 = -0.5f * epsilon1 * epsilon1 - rho_dir1 - 0.5f * Mathf.Log(2f * Mathf.PI) - Jacobian_dir1;
//                             logpi_dir2 = -0.5f * epsilon2 * epsilon2 - rho_dir2 - 0.5f * Mathf.Log(2f * Mathf.PI) - Jacobian_dir2;
//                             p = 1f / (1f + Mathf.Exp(-lambda_btn));
//                             logpi_buttonPress = p * Mathf.Log(p + 1e-6f) + (1f - p) * Mathf.Log(1f - p + 1e-6f);
//                             logpi = logpi_dir1 + logpi_dir2 + logpi_buttonPress;

//                             logAlphaGradAccum += (logpi + targetEntropy);
                            
//                             // Get the smaller Q prediction
//                             criticInput = MSC.CombineLists(sample.translatedState_t, new List<float> { dir1, dir2, hardPress });
//                             QFunction1.ForwardPass(criticInput, debug, metricsLog);
//                             QFunction2.ForwardPass(criticInput, debug, metricsLog);
//                             var chosen = (QFunction1.Output()[0] < QFunction2.Output()[0]) ? QFunction1 : QFunction2;

//                             chosen.NarrowBackPass(null, 1f, debug, metricsLog);
//                             List<float> dQda = chosen.GetInputGrads();
//                             // if (diagnoseNow && diagnosisMode) { metricsLog.Add("[SAC] dQ/da avg", dQda); }   

//                             float dmu_dir1 = 2*alpha*dir1 - (dQda[^3] * (1 - dir1*dir1));
//                             float dmu_dir2 = 2*alpha*dir2 - (dQda[^2] * (1 - dir2*dir2));
//                             float dlambda_buttonPress = alpha * lambda_btn * p * (1f - p) - dQda[^1] * buttonPress * (1f - buttonPress) / tau;

//                             float drho_dir1 = rho_dir1_clamped 
//                                 ? 0f
//                                 : alpha * (-1 + 2*dir1*sigma_dir1*epsilon1) - (dQda[^3] * (1 - dir1*dir1) * sigma_dir1 * epsilon1);
//                             float drho_dir2 = rho_dir2_clamped 
//                                 ? 0f
//                                 : alpha * (-1 + 2*dir2*sigma_dir2*epsilon2) - (dQda[^2] * (1 - dir2*dir2) * sigma_dir2 * epsilon2);

                            
//                             // Checks
//                             Check("dmu1", dmu_dir1); Check("dmu2", dmu_dir2);
//                             Check("dlambda", dlambda_buttonPress);
//                             Check("drho1", drho_dir1);
//                             Check("drho2", drho_dir2);

//                             // Propagate head gradients
//                             var josystickGrads = new List<float> { dmu_dir1, drho_dir1, dmu_dir2, drho_dir2 };
//                             var buttonGrads = new List<float> { dlambda_buttonPress };

//                             joystickHead.BackPass(null, josystickGrads, numBatches, debug, metricsLog);
//                             buttonHead.BackPass(null, buttonGrads, numBatches, debug, metricsLog);

//                             // Connect head gradients to trunk
//                             List<float> dJoystickdTrunk = joystickHead.GetInputGrads();
//                             List<float> dButtondTrunk = buttonHead.GetInputGrads();
//                             var trunkGrads = new List<float>(dJoystickdTrunk.Count);
//                             for (int j = 0; j < dJoystickdTrunk.Count; j++) trunkGrads.Add(dJoystickdTrunk[j] + dButtondTrunk[j]);

//                             // Accumulate wieght/bias gradients in trunk
//                             policy.BackPass(null, trunkGrads, numBatches, debug, metricsLog);

//                         }
//                         // if (diagnoseNow && diagnosisMode) { metricsLog.Add("[SAC] Critic Loss (minibatch avg)", criticLoss); }

//                         // Learn alpha
//                         logAlpha += alphaLR * (logAlphaGradAccum / numBatches);
//                         alpha = Mathf.Exp(logAlpha);
//                         metricsLog.Add("alpha", alpha);

//                         QFunction1.UpdatePass(debug, metricsLog);
//                         if (diagnoseNow && diagnosisMode) 
//                         {
//                             RecordLayerActivity(ref QFunction1, "Q function 1", "SAC", metricsLog);
//                             RecordLayerGradActivity(ref QFunction1, "Q function 1 Grad", "SAC", metricsLog);
//                         }

//                         QFunction2.UpdatePass(debug, metricsLog);
//                         if (diagnoseNow && diagnosisMode) 
//                         {
//                             RecordLayerActivity(ref QFunction2, "Q function 2", "SAC", metricsLog);
//                             RecordLayerGradActivity(ref QFunction2, "Q function 2 Grad", "SAC", metricsLog);
//                         }

//                         policy.UpdatePass(debug, metricsLog);
//                         if (diagnoseNow && diagnosisMode) 
//                         {
//                             RecordLayerActivity(ref policy, "policy", "SAC", metricsLog);
//                             RecordLayerGradActivity(ref policy, "policy Grad", "SAC", metricsLog);
//                         }

//                         joystickHead.UpdatePass(debug, metricsLog);
//                         if (diagnoseNow && diagnosisMode) 
//                         {
//                             RecordLayerActivity(ref joystickHead, "joystick head", "SAC", metricsLog);
//                             RecordLayerGradActivity(ref joystickHead, "joystick head function 1 Grad", "SAC", metricsLog);
//                         }
                        
//                         buttonHead.UpdatePass(debug, metricsLog);
//                         if (diagnoseNow && diagnosisMode) 
//                         {
//                             RecordLayerActivity(ref buttonHead, "button head", "SAC", metricsLog);
//                             RecordLayerGradActivity(ref buttonHead, "button head Grad", "SAC", metricsLog);
//                         }

//                         Initialization.ExponentialMovingAverage(ref QTarget1, ref QFunction1, 0.005f);
//                         if (diagnoseNow && diagnosisMode) 
//                         {
//                             RecordLayerActivity(ref QTarget1, "target Q function 1", "SAC", metricsLog);
//                             RecordLayerGradActivity(ref QTarget1, "target Q function 1 Grad", "SAC", metricsLog);
//                         }

//                         Initialization.ExponentialMovingAverage(ref QTarget2, ref QFunction2, 0.005f);
//                         if (diagnoseNow && diagnosisMode) 
//                         {
//                             RecordLayerActivity(ref QTarget2, "target Q function 2", "SAC", metricsLog);
//                             RecordLayerGradActivity(ref QTarget2, "target Q function 2 Grad", "SAC", metricsLog);
//                         }

//                         // try
//                         // {
//                         //     float actorLoss = 0f;
//                         //     List<float> actorLossGrads = new();
//                         //     for (int j = 0; j < policy.layerSizes[policy.layerSizes.Count - 1]; j++) {actorLossGrads.Add(0f);}
//                         //     Initialization.ZeroOutWeightAndBiasGrads(ref policy);
//                         //     foreach (Sample sample in miniBatch)
//                         //     {
//                         //         policy.ForwardPass(sample.translatedState_t);
//                         //         QFunction2.ForwardPass(MSC.CombineLists(sample.translatedState_t, policy.Output()));
//                         //         QFunction2.NarrowBackPass(null, 1f);
//                         //         if (debug) UnityEngine.Debug.Log($"[INFO] [A] Forward pass of Q function with state {string.Join(", ", sample.translatedState_t)} and action {string.Join(", ", policy.Output())} \nGiven {string.Join(", ", MSC.CombineLists(sample.translatedState_t, policy.Output()))}");
//                         //         List<float> inputGrads = QFunction2.GetInputGrads();
//                         //         if (debug) UnityEngine.Debug.Log($"[INFO] [A] Back pass of Q function with {QFunction2.Output()[0]} gives gradients {string.Join(", ", inputGrads)}");
//                         //         List<float> actionGrads = new List<float>(); for (int j = 0; j < sample.action_t.Length; j++) {actionGrads.Add(-inputGrads[inputGrads.Count - sample.action_t.Length + j]);}
//                         //         actorLoss += QFunction2.Output()[0] / numBatches;
//                         //         for (int j = 0; j < actionGrads.Count; j++) {actorLossGrads[j] += actionGrads[j] / -numBatches;}
//                         //         policy.BackPass(null, actionGrads, numBatches);
//                         //         if (debug) UnityEngine.Debug.Log($"[INFO] [A] Policy backpass on gradients {string.Join(", ", actorLossGrads)}");
//                         //     }
//                         //     if (diagnoseNow && diagnosisMode) 
//                         //     { 
//                         //         float actorLossMin = float.PositiveInfinity;
//                         //         float actorLossMax = float.NegativeInfinity;
//                         //         float actorLossMean = 0f;
//                         //         for (int j = 0; j < actorLossGrads.Count; j++) 
//                         //         {
//                         //             if (actorLossGrads[j] < actorLossMin) actorLossMin = actorLossGrads[j];
//                         //             if (actorLossGrads[j] > actorLossMax) actorLossMax = actorLossGrads[j];
//                         //             actorLossMean += actorLossGrads[j] / actorLossGrads.Count;
//                         //         }
//                         //         metricsLog.Add("[SAC] Actor Reward (minibatch avg Q estimate)", actorLoss);     
//                         //         metricsLog.Add("min", actorLossMin, "[SAC] Actor Reward Grads (minibatch avg)"); 
//                         //         metricsLog.Add("max", actorLossMax, "[SAC] Actor Reward Grads (minibatch avg)"); 
//                         //         metricsLog.Add("mean", actorLossMean, "[SAC] Actor Reward Grads (minibatch avg)"); 
//                         //     }

//                         //     policy.UpdatePass(debug, metricsLog);
//                         //     if (diagnoseNow && diagnosisMode) 
//                         //     {
//                         //         RecordLayerActivity(ref policy, "policy", "SAC", metricsLog);
//                         //         RecordLayerGradActivity(ref policy, "policy Grad", "SAC", metricsLog);
//                         //     }
//                         // }
//                         // catch (System.Exception e)
//                         // {
//                         //     UnityEngine.Debug.LogError($"[ACTOR] {e}");
//                         //     throw;
//                         // }
//                     }
//                 }
//             }
//         }

//         private void BeginEpisode()
//         {
//             exploration.Reset();
//             episodeCoins = 0;
//             if (curriculum == null || !curriculum.HasStages) return;

//             stageSettings = curriculum.BeginEpisode();
//             stateParameters.stage = stageSettings.rayStage;
//             stateParameters.shapingScale = stageSettings.shapingScale;
//             maxEpochSteps = stageSettings.maxEpochSteps;
//         }

//         public List<Sample> GetMiniBatch(ReplayBuffer subBuffer = null, float p = 0f)
//         {
//             // Sample replay buffer uniformally without replacement
//             int count = buffer.Count();
//             int size = Mathf.Min(batchSize, count);
//             int fraction = 0;
//             int subCount = 0;
//             if (subBuffer != null && p != 0) {subCount = subBuffer.Count(); fraction = Math.Min((int)Math.Round(size * p), subCount); size -= fraction; }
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

//             if (subBuffer != null && fraction != 0)
//             {
                
//                 if (shuffleSubIndices.Length != subCount)
//                 {
//                     shuffleSubIndices = new int[subCount];
//                     for (int i = 0; i < subCount; i++) {shuffleSubIndices[i] = i;}
//                 }

//                 for (int i = 0; i < fraction; i++)
//                 {
//                     int j = UnityEngine.Random.Range(i, subCount);
//                     (shuffleSubIndices[i], shuffleSubIndices[j]) = (shuffleSubIndices[j], shuffleSubIndices[i]); // swap places
//                     batch.Add(subBuffer.GetSample(shuffleSubIndices[i])); // add random sample to minibatch
//                 }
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

//         static void Check(string tag, float x) { if (!float.IsFinite(x)) { UnityEngine.Debug.LogError($"NaN/Inf at {tag}"); UnityEngine.Debug.Break(); } }

//         public void Dispose()
//         {
//             if (!training) return;
//             policy.Save($"Assets/Main/Model Weights/{policy.name}_{policy.version}.json");
//             policy.SaveWeights($"Assets/Main/Model Weights/{policy.name}_{policy.version}_weights.json");
//             policy.Dispose();
//             joystickHead.Save($"Assets/Main/Model Weights/{joystickHead.name}_{joystickHead.version}.json");
//             joystickHead.SaveWeights($"Assets/Main/Model Weights/{joystickHead.name}_{joystickHead.version}_weights.json");
//             joystickHead.Dispose();
//             buttonHead.Save($"Assets/Main/Model Weights/{buttonHead.name}_{buttonHead.version}.json");
//             buttonHead.SaveWeights($"Assets/Main/Model Weights/{buttonHead.name}_{buttonHead.version}_weights.json");
//             buttonHead.Dispose();
//             QFunction1.Save($"Assets/Main/Model Weights/target_{QFunction1.name}_{QFunction1.version}.json");
//             QFunction1.SaveWeights($"Assets/Main/Model Weights/{QFunction1.name}_{QFunction1.version}_weights.json");
//             QFunction1.Dispose();
//             QFunction2.Save($"Assets/Main/Model Weights/{QFunction2.name}_{QFunction2.version}.json");
//             QFunction2.SaveWeights($"Assets/Main/Model Weights/{QFunction2.name}_{QFunction2.version}_weights.json");
//             QFunction2.Dispose();
//             QTarget1.Save($"Assets/Main/Model Weights/target_{QTarget1.name}_{QTarget1.version}.json");
//             QTarget1.SaveWeights($"Assets/Main/Model Weights/target_{QTarget1.name}_{QTarget1.version}_weights.json");
//             QTarget1.Dispose();
//             QTarget2.Save($"Assets/Main/Model Weights/{QTarget2.name}_{QTarget2.version}.json");
//             QTarget2.SaveWeights($"Assets/Main/Model Weights/target_{QTarget2.name}_{QTarget2.version}_weights.json");
//             QTarget2.Dispose();
//         }

//         public void OnDestroy()
//         {
//              if (!training) return;
//             policy.Save($"Assets/Main/Model Weights/{policy.name}_{policy.version}.json");
//             policy.SaveWeights($"Assets/Main/Model Weights/{policy.name}_{policy.version}_weights.json");
//             policy.Dispose();
//             joystickHead.Save($"Assets/Main/Model Weights/{joystickHead.name}_{joystickHead.version}.json");
//             joystickHead.SaveWeights($"Assets/Main/Model Weights/{joystickHead.name}_{joystickHead.version}_weights.json");
//             joystickHead.Dispose();
//             buttonHead.Save($"Assets/Main/Model Weights/{buttonHead.name}_{buttonHead.version}.json");
//             buttonHead.SaveWeights($"Assets/Main/Model Weights/{buttonHead.name}_{buttonHead.version}_weights.json");
//             buttonHead.Dispose();
//             QFunction1.Save($"Assets/Main/Model Weights/{QFunction1.name}_{QFunction1.version}.json");
//             QFunction1.SaveWeights($"Assets/Main/Model Weights/{QFunction1.name}_{QFunction1.version}_weights.json");
//             QFunction1.Dispose();
//             QFunction2.Save($"Assets/Main/Model Weights/{QFunction2.name}_{QFunction2.version}.json");
//             QFunction2.SaveWeights($"Assets/Main/Model Weights/{QFunction2.name}_{QFunction2.version}_weights.json");
//             QFunction2.Dispose();
//             QTarget1.Save($"Assets/Main/Model Weights/target_{QTarget1.name}_{QTarget1.version}.json");
//             QTarget1.SaveWeights($"Assets/Main/Model Weights/target_{QTarget1.name}_{QTarget1.version}_weights.json");
//             QTarget1.Dispose();
//             QTarget2.Save($"Assets/Main/Model Weights/target_{QTarget2.name}_{QTarget2.version}.json");
//             QTarget2.SaveWeights($"Assets/Main/Model Weights/target_{QTarget2.name}_{QTarget2.version}_weights.json");
//             QTarget2.Dispose();

//             // GameManager.instance.BegineNewRound();
//         }
//     }
// }