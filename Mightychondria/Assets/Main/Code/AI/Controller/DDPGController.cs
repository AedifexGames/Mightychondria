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
        [SerializeField] private ModelSpecAsset modelSpec;
        private SubModel targetPolicy;
        private SubModel policy;
        private SubModel targetQFunction;
        private SubModel QFunction;

        // ! V function can be estimated as min(Q_function_1, Q_function_2) - alpha*log(policy(action|state))

        // TODO: Add these to the model spec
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
        private IControllerInputReceiver inputReceiver;
        private ControllerInput lastControllerInput;
        private float[] modelOutput;
        [SerializeField] private int rayCastRadius;
        [SerializeField] private int rayCastCount;
        private List<float> translatedState;
        private StateParameters stateParameters;
        private RewardBuffer rewardBuffer;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            // TODO: He initialization 
            GetParameters();

            targetPolicy = new SubModel(modelSpec, "actor");
            Initialization.GaussianInitialization(ref targetPolicy);

            policy = new SubModel(modelSpec, "actor");
            Initialization.GaussianInitialization(ref policy);

            targetQFunction = new SubModel(modelSpec, "critic");
            Initialization.GaussianInitialization(ref targetQFunction);

            QFunction = new SubModel(modelSpec, "critic");
            Initialization.GaussianInitialization(ref QFunction);

            // Initialize Buffer
            buffer = new ReplayBuffer(replayBufferSize);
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
            if (frameCounter % framesPerInference != 0 && buffer.Count() >= bufferFillLevel) {frameCounter++; return;} else {frameCounter = 0;}

            if (stepCount < numSteps)
            {
                // Run Inference
                policy.ForwardPass(translatedState);
                modelOutput = policy.Output().ToArray();
                for (int i = 0; i < modelOutput.Length; i++)
                {
                    modelOutput[i] += MSC.GetNoise(mu, sigma);
                }
                mu *= 1 - epsilon;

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
                    reward = reward,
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

                if (training && buffer.Count() >= bufferFillLevel)
                {
                    for (int i = 0; i < numSteps; i++)
                    miniBatch = GetMiniBatch();
                    float criticLossSum = 0;
                    float criticLossGradSum = 0;
                    foreach (Sample sample in miniBatch)
                    {
                        targetPolicy.ForwardPass(sample.translatedState_t_plus_1);
                        targetQFunction.ForwardPass(MSC.CombineLists(sample.translatedState_t_plus_1, targetPolicy.Output()));
                        float target = sample.reward + (sample.done ? 0f : gamma * targetQFunction.Output()[0]);
                        QFunction.ForwardPass(MSC.CombineLists(sample.translatedState_t, sample.action_t));
                        float estimate = QFunction.Output()[0];
                        criticLossSum += Mathf.Pow(target - estimate, 2);
                        criticLossGradSum += AI.Calculation.Gradient.CalcMSEGrad(estimate, target);
                    }
                    int N = Mathf.Min(miniBatch.Count, batchSize);
                    float criticLoss = criticLossSum / N; // For graphing
                    float criticLossGrad = criticLossGradSum / N;

                    QFunction.BackPass(null, criticLossGrad);
                    QFunction.UpdatePass();

                    float actorLossSum = 0;
                    List<float> actorLossGrads = new();
                    for (int i = 0; i < policy.layerSizes[policy.layerSizes.Count - 1]; i++) {actorLossGrads.Add(0f);}
                    foreach (Sample sample in miniBatch)
                    {
                        policy.ForwardPass(sample.translatedState_t);
                        QFunction.ForwardPass(MSC.CombineLists(sample.translatedState_t, policy.Output()));
                        QFunction.NarrowBackPass(null, 1f);
                        List<float> inputGrads = QFunction.GetInputGrads();
                        List<float> actionGrads = new List<float>(); for (int i = 0; i < sample.action_t.Length; i++) {actionGrads.Add(inputGrads[inputGrads.Count - 1 - sample.action_t.Length + i]);}
                        actorLossSum += QFunction.Output()[0];
                        for (int i = 0; i < actionGrads.Count; i++) {actorLossGrads[i] += actionGrads[i];}
                    }
                    for (int i = 0; i < actorLossGrads.Count; i++) {actorLossGrads[i] /= -N;}
                    float actorLoss = actorLossSum / N; // For graphing

                    policy.BackPass(null, actorLossGrads);
                    policy.UpdatePass();

                    Initialization.ExponentialMovingAverage(ref targetQFunction, ref QFunction, tau);
                    Initialization.ExponentialMovingAverage(ref targetPolicy, ref policy, tau);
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
        }
    }
}