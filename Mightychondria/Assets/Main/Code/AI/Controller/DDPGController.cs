using UnityEngine;
using AI.Calculation;
using System.Collections.Generic;
using AI.Observation;
using AI.Saving;

namespace AI.Controller
{
    public class DDPG : MonoBehaviour
    {
        // Inference rate
        [SerializeField] private int framesPerInference = 10;
        private int frameCounter = 0;

        // Model specification, initialization, and training parameters
        // TODO: Add sophisticated model selection logic
        [SerializeField] private ModelSpecAsset modelSpec;
        private SubModel targetPolicy;
        private SubModel policy;
        private SubModel TargetQFunction;
        private SubModel QFunction;

        // ! V function can be estimated as min(Q_function_1, Q_function_2) - alpha*log(policy(action|state))

        // TODO: Add these to the model spec
        [SerializeField] float tau = 0.1f; // Exponential moving average coefficient
        // [SerializeField] float alpha = 0.2f; // Entropy coefficient
        [SerializeField] float gamma = 0.99f; // Discount factor for future rewards
        [SerializeField] float replay_buffer_size = 1000; // Size of the replay buffer
        [SerializeField] float batchSize = 64; // Size of the mini-batch for gradient updates
        [SerializeField] bool training;
        [SerializeField] int numSteps = 1;
        private int stepCount = 0;

        // Replay buffer, input handling, and state translation
        private ReplayBuffer buffer;
        [SerializeField] int bufferFillLevel = 100;
        IControllerInputReceiver inputReceiver;
        [SerializeField] ControllerInput lastControllerInput;
        float[] modelOutput;
        [SerializeField] int rayCastRadius;
        [SerializeField] int rayCastCount;
        List<float> translatedState;
        StateParameters stateParameters;
        RewardBuffer rewardBuffer;


        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            // TODO: He initialization 
            targetPolicy = new SubModel(modelSpec);
            Initialization.GaussianInitialization(ref targetPolicy);

            policy = new SubModel(modelSpec);
            Initialization.GaussianInitialization(ref policy);

            targetQFunction = new SubModel(modelSpec);
            Initialization.GaussianInitialization(ref targetQFunction);

            QFunction = new SubModel(modelSpec);
            Initialization.GaussianInitialization(ref QFunction);

            // Initialize Buffer
            buffer = new ReplayBuffer(replay_buffer_size);
            rewardBuffer = ObservationManager.GetRewardBuffer();

            // Get initial state
            stateParameters = new StateParameters
            {
                player = GetComponent<Rigidbody>(),
                radius = rayCastRadius,
                edgeCount = rayCastCount
            };
            State currentState = ObservationManager.GetState(stateParameters);
            translatedState = ObservationManager.TranslateState(currentState);
        }

        // Update is called once per frame
        void Update()
        {
            if (frameCounter % framesPerInference != 0 && buffer.Count >= bufferFillLevel) {frameCounter++; return;} else {frameCounter = 0;}

            if (stepCount < numSteps)
            {
                // Run Inference
                policy.ForwardPass(ObservationManager.StateActionPair(translatedState));
                modelOutput = policy.Output().ToArray();

                // Connect to Input Provider
                // ? Do I need to use ref here?
                ControllerInput input = Mediator.GetControllerInput(modelOutput, policy.name);
                ControllerDelta delta = Mediator.GetInputDelta(ref lastControllerInput, ref input);
                inputReceiver.InputControls(ref input, ref delta);

                // Get next state
                State nextState = ObservationManager.GetState(stateParameters);
                List<float> nextTranslatedState = ObservationManager.TranslateState(nextState);

                // Save to Buffer
                (float reward, RewardBuffer newRewardBuffer) = ObservationManager.CalculateReward(rewardBuffer);
                rewardBuffer = newRewardBuffer;
                Sample sample = new Sample
                {
                    translatedState_t = translatedState,
                    action_t = modelOutput,
                    reward = reward, // ? min(Q_function_1(translatedState, modelOutput), Q_function_2(translatedState, modelOutput)),
                    translatedState_t_plus_1 = nextTranslatedState,
                    done = ObservationManager.IsDone(nextState)
                };
                buffer.Add(sample);

                // Cleanup for next iteration
                translatedState = nextTranslatedState;

                stepCount++;
            } 
            else {
                stepCount = 0; // Reset step count if the limit is reached

                if (training && buffer.Count >= bufferFillLevel)
                {
                    for (int i = 0; i < numSteps; i++)
                    // TODO: Handle done flag --> Env reset
                    List<Sample> miniBatch = GetMiniBatch();
                    float criticLossSum = 0;
                    float criticLossGradSum = 0;
                    foreach (Sample sample in miniBatch)
                    {
                        targetPolicy.ForwardPass(sample.translatedState_t_plus_1);
                        targetQFunction.ForwardPass(Common.CombineLists(sample.translatedState_t_plus_1, targetPolicy.Output()));
                        float target = sample.reward + (sample.done ? 0f : gamma * targetQFunction.Output()[0]);
                        QFunction.ForwardPass(Common.CombineLists(sample.translatedState_t, sample.action_t));
                        float estimate = QFunction.Output()[0];
                        criticLossSum += Math.Pow(target - estimate, 2);
                        criticLossGradSum += Gradient.CalcMSEGrad(estimate, target);
                    }
                    int N = min(miniBatch.Count, batchSize);
                    float criticLoss = criticLossSum / N; // For graphing
                    float criticLossGrad = criticLossGradSum / N;

                    QFunction.BackwardPass(targets = NativeArray<float>.Null, criticLossGrad);

                    float actorLossSum = 0;
                    List<float> actorLossGrads = new();
                    for (int i = 0; i < sample.action_t.Length; i++) {actorLossGrads.Add(0f);}
                    foreach (Sample sample in miniBatch)
                    {
                        policy.ForwardPass(sample.translatedState_t);
                        QFunction.ForwardPass(Common.CombineLists(sample.translatedState_t, policy.Output()));
                        QFunction.NarrowBackPass(targets = List<float>.Null, 1f);
                        List<float> inputGrads = QFunction.GetInputGrads();
                        List<float> actionGrads = inputGrads.Skip(inputGrads.Count - sample.action_t.Length).ToList();
                        actorLossSum += QFunction.Output()[0];
                        for (int i = 0; i < actionGrads.Count; i++) {actorLossGrads[i] += actionGrads[i];}
                    }
                    for (int i = 0; i < actorLossGrads.Count; i++) {actorLossGrads[i] /= -N;}
                    float actorLoss = actorLossSum / N; // For graphing

                    policy.BackwardPass(targets = NativeArray<float>.Null, actorLossGrads);

                    Initialization.ExponentialMovingAverage(ref targetQFunction, ref QFunction, tau);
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

        public float GetExplorationNoise()
        {
            // Gaussian noise for exploration
            return UnityEngine.Random.normalRandom();
        }

        // public float GetMiniBatchLoss(ref SubModel model)
        // {
        //     // Compute predictions for each sample under current model parameters
        //     // Compute the mean loss for the batch
        //     // Return loss for the gradients to be computed
        // }
    }
}