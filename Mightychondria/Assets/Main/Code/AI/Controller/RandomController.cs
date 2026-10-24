// using UnityEngine;
// using AI.Calculation;
// using System.Collections.Generic;
// using AI.Observation;
// using AI.Saving;

// namespace AI.Controller
// {
//     public class RandomBaseline : MonoBehaviour
//     {
//         [SerializeField] private bool debug = false;
//         // Inference rate
//         [SerializeField] private int framesPerInference = 10;
//         private int frameCounter = 0;
//         [SerializeField] private int inferencePerDiagnosis = 50;
//         private int diagnosisCounter = 0;
//         [SerializeField] private MetricsLog metricsLog;

//         // Model specification, initialization, and training parameters
//         [SerializeField] private ModelSpecAsset modelSpec;
//         private SubModel targetPolicy;
//         private SubModel policy;
//         private SubModel targetQFunction;
//         private SubModel QFunction;
//         private int epochs = 20000;

//         // ! V function can be estimated as min(Q_function_1, Q_function_2) - alpha*log(policy(action|state))

//         // TODO: Add these to the model spec
//         private float tau = 0.1f; // Exponential moving average coefficient
//         private float alpha = 0.2f; // Entropy coefficient
//         private float gamma = 0.99f; // Discount factor for future rewards
//         private float mu = 0.15f; // Exploration threshold
//         private float sigma = 0.2f; // Exploration standard deviation
//         private float epsilon = 0.001f; // Exploration decay rate
//         private int replayBufferSize = 1000; // Size of the replay buffer
//         private int batchSize = 64; // Size of the mini-batch for gradient updates
//         private bool training = true;
//         private int numSteps = 1;
//         private int stepCount = 0;

//         // Replay buffer, input handling, and state translation
//         private ReplayBuffer buffer;
//         private List<Sample> miniBatch;
//         [SerializeField] private int bufferFillLevel = 100;
//         [SerializeField] private MonoBehaviour inputProvider;
//         private IControllerInputReceiver inputReceiver => inputProvider as IControllerInputReceiver;
//         private ControllerInput lastControllerInput;
//         private float[] modelOutput;
//         [SerializeField] private int rayCastRadius;
//         [SerializeField] private int rayCastCount;
//         private List<float> translatedState;
//         private StateParameters stateParameters;
//         private RewardBuffer rewardBuffer;
//         private LevelResetter levelResetter;
//         private CollectableManager collectableManager;
//         private DeathManager deathManager;

//         // Start is called once before the first execution of Update after the MonoBehaviour is created
//         void Start()
//         {
//             GetParameters();

//             modelOutput = new float[] { 0f, 0f, 0f, 0f };
//             lastControllerInput = new ControllerInput()
//             {
//                 movement = Vector2.zero,
//                 buttonA = false
//             };

//             // Get important components
//             levelResetter = transform.parent.GetComponent<LevelResetter>();
//             collectableManager = GetComponent<CollectableManager>();
//             deathManager = GetComponent<DeathManager>();

//             stateParameters = new StateParameters
//             {
//                 player = GetComponent<Rigidbody>(),
//                 radius = rayCastRadius,
//                 edgeCount = rayCastCount,
//                 levelResetter = levelResetter,
//                 collectableManager = collectableManager,
//                 deathManager = deathManager,
//             };

//             // Initialize Buffer
//             buffer = new ReplayBuffer(replayBufferSize);
//             rewardBuffer = ObservationManager.GetRewardBuffer(stateParameters);

//             // Get initial state
//             State currentState = ObservationManager.GetState(stateParameters);
//             if (debug) UnityEngine.Debug.Log($"Initial state: Exo observations: {currentState.exoObservations.nearestEntities.Count} x 3, \n Endo observations: {(currentState.endoObservation.velocity != null)} true implies 3, \nEnv observations: {currentState.environmentObservations.localEdges.Count}");
//             translatedState = ObservationManager.TranslateState(currentState);
//         }

//         // Update is called once per frame
//         void Update()
//         {
//             if (frameCounter % framesPerInference != 0 && buffer.Count() >= bufferFillLevel) {frameCounter++; return;} else {frameCounter = 0;}
//             if (diagnosisCounter % inferencePerDiagnosis != 0) {diagnosisCounter++;} else {diagnosisCounter = 0;}
//             if (debug) UnityEngine.Debug.Log($"Buffer fill level: {buffer.Count()}");
//             if (stepCount < numSteps)
//             {
//                 for (int i = 0; i < 4; i++)
//                 {
//                     modelOutput[i] = MSC.RandomGaussian(mu, sigma);
//                 }

//                 // Connect to Input Provider
//                 // ? Do I need to use ref here?
//                 ControllerInput input = Mediator.GetControllerInput(modelOutput, "actor");
//                 ControllerDelta delta = Mediator.GetInputDelta(ref lastControllerInput, ref input, debug);
//                 if (debug) UnityEngine.Debug.Log($"Controller input: {input}, Controller delta: {delta}");
//                 if (debug) UnityEngine.Debug.Log($"Input provider: {inputProvider}");
//                 if (debug) UnityEngine.Debug.Log($"Input receiver: {inputReceiver}");
//                 inputReceiver.InputControls(ref input, ref delta);

//                 // Get next state
//                 State nextState = ObservationManager.GetState(stateParameters);
//                 List<float> nextTranslatedState = ObservationManager.TranslateState(nextState);

//                 // Save to Buffer
//                 (float reward, RewardBuffer newRewardBuffer, bool doneFlag) = ObservationManager.CalculateReward(rewardBuffer, stateParameters, gamma);
//                 rewardBuffer = newRewardBuffer;
//                 Sample sample = new Sample
//                 {
//                     translatedState_t = translatedState,
//                     action_t = modelOutput,
//                     reward = reward,
//                     translatedState_t_plus_1 = nextTranslatedState,
//                     done = ObservationManager.IsDone(doneFlag, stateParameters)
//                 };
//                 buffer.Add(sample);

//                 // Check for done sample
//                 if (sample.done)
//                 {
//                     if (debug) UnityEngine.Debug.Log($"[INFO] Done sample detected.");
//                     List<Sample> episode = buffer.GetEpisode();
//                     int episodeLength = Diagnostics.GetEpisodeLength(ref episode);
//                     (float totalReward, float avgReward) = Diagnostics.GetEpisodicReward(ref episode);
//                     float rewardVariance = Diagnostics.GetRewardVariance(ref episode, avgReward);
//                     float rewardProportion = Diagnostics.GetRewardProportion(ref episode);

//                     metricsLog.Add("length", episodeLength, "[RANDOM] Episode Metrics");
//                     metricsLog.Add("total reward", totalReward, "[RANDOM] Episode Metrics");
//                     metricsLog.Add("average reward", avgReward, "[RANDOM] Episode Metrics");
//                     metricsLog.Add("reward variance", rewardVariance, "[RANDOM] Episode Metrics");
//                     metricsLog.Add("reward proportion", rewardProportion, "[RANDOM] Episode Metrics");
//                 }

//                 // Cleanup for next iteration
//                 translatedState = nextTranslatedState;

//                 stepCount++;
//             } 
//             else {
//                 stepCount = 0; // Reset step count if the limit is reached

//                 if (training && buffer.Count() >= bufferFillLevel)
//                 {
//                     // Track Diagnostics
//                     miniBatch = GetMiniBatch(); 
//                     if (diagnosisCounter == 0)
//                     {
//                         float avgReward = Diagnostics.GetAvgReward(ref miniBatch);
//                         float rewardVariance = Diagnostics.GetRewardVariance(ref miniBatch, avgReward);
//                         float rewardProportion = Diagnostics.GetRewardProportion(ref miniBatch);

//                         metricsLog.Add("average", avgReward, "[RANDOM] Minibatch Reward");
//                         metricsLog.Add("variance", rewardVariance, "[RANDOM] Minibatch Reward");
//                         metricsLog.Add("proportion", rewardProportion, "[RANDOM] Minibatch Reward");
//                     }
//                 }
//             }
//         }

//         public List<Sample> GetMiniBatch()
//         {
//             // Sample replay buffer uniformally without replacement
//             List<Sample> batch = new List<Sample>();
//             List<int> usedIndices = new List<int>();
//             while (batch.Count < batchSize)
//             {
//                 int index;
//                 do
//                 {
//                     index = UnityEngine.Random.Range(0, buffer.Count());
//                 } while (usedIndices.Contains(index));
//                 usedIndices.Add(index);
//                 batch.Add(buffer.GetSample(index));
//             }
//             usedIndices.Clear();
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
//     }
// }