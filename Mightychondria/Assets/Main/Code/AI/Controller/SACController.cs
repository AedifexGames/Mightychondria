// using UnityEngine;
// using AI.Calculation;
// using System.Collections.Generic;
// using AI.Observation;
// using AI.Saving;

// namespace AI.Controller
// {
//     public class SAC : MonoBehaviour
//     {
//         // Inference rate
//         [SerializeField] private int framesPerInference = 10;
//         private int frameCounter = 0;

//         // Model specification, initialization, and training parameters
//         [SerializeField] private ModelSpecAsset modelSpec;
//         private SubModel policy;
//         private SubModel Q_function_1;
//         private SubModel Q_function_2;
//         private SubModel V_function;
//         private SubModel V_function_EMA;

//         // ! V function can be estimated as min(Q_function_1, Q_function_2) - alpha*log(policy(action|state))

//         // TODO: Add these to the model spec
//         [SerializeField] float tau = 0.1f; // Exponential moving average coefficient
//         [SerializeField] float alpha = 0.2f; // Entropy coefficient
//         [SerializeField] float gamma = 0.99f; // Discount factor for future rewards
//         [SerializeField] float replay_buffer_size = 1000; // Size of the replay buffer
//         [SerializeField] float batchSize = 64; // Size of the mini-batch for gradient updates
//         [SerializeField] bool training;
//         [SerializeField] int numSteps = 1;
//         private int stepCount = 0;

//         // Replay buffer, input handling, and state translation
//         private ReplayBuffer buffer;
//         IControllerInputReceiver inputReceiver;
//         [SerializeField] ControllerInput lastControllerInput;
//         float[] modelOutput;
//         [SerializeField] int rayCastRadius;
//         [SerializeField] int rayCastCount;
//         List<float> translatedState;
//         StateParameters stateParameters;
//         RewardBuffer rewardBuffer;


//         // Start is called once before the first execution of Update after the MonoBehaviour is created
//         void Start()
//         {
//             policy = new SubModel(modelSpec);
//             Initialization.GaussianInitialization(ref policy);

//             Q_function_1 = new SubModel(modelSpec);
//             Initialization.GaussianInitialization(ref Q_function_1);

//             Q_function_2 = new SubModel(modelSpec);
//             Initialization.GaussianInitialization(ref Q_function_2);

//             // Initialize Buffer
//             buffer = new ReplayBuffer(1000);
//             rewardBuffer = ObservationManager.GetRewardBuffer();

//             // Get initial state
//             stateParameters = new StateParameters
//             {
//                 player = GetComponent<Rigidbody>(),
//                 radius = rayCastRadius,
//                 edgeCount = rayCastCount
//             };
//             State currentState = ObservationManager.GetState(stateParameters);
//             translatedState = ObservationManager.TranslateState(currentState);
//         }

//         // Update is called once per frame
//         void Update()
//         {
//             if (frameCounter % framesPerInference != 0) {frameCounter++; return;} else {frameCounter = 0;}

//             if (stepCount < numSteps)
//             {
//                 // Run Inference
//                 policy.ForwardPass(ObservationManager.StateActionPair(translatedState, modelOutput));
//                 modelOutput = policy.Output().ToArray();

//                 // Connect to Input Provider
//                 // ? Do I need to use ref here?
//                 ControllerInput input = Mediator.GetControllerInput(modelOutput, policy.name);
//                 ControllerDelta delta = Mediator.GetInputDelta(ref lastControllerInput, ref input);
//                 inputReceiver.InputControls(ref input, ref delta);

//                 // Get next state
//                 State nextState = ObservationManager.GetState(stateParameters);
//                 List<float> nextTranslatedState = ObservationManager.TranslateState(nextState);

//                 // Save to Buffer
//                 (float reward, RewardBuffer newRewardBuffer) = ObservationManager.CalculateReward(rewardBuffer);
//                 rewardBuffer = newRewardBuffer;
//                 Sample sample = new Sample
//                 {
//                     translatedState_t = translatedState,
//                     action_t = modelOutput,
//                     reward = reward, // ? min(Q_function_1(translatedState, modelOutput), Q_function_2(translatedState, modelOutput)),
//                     translatedState_t_plus_1 = nextTranslatedState,
//                     done = ObservationManager.IsDone(nextState)
//                 };
//                 buffer.Add(sample);

//                 // Cleanup for next iteration
//                 translatedState = nextTranslatedState;

//                 stepCount++;
//             } 
//             // else {
//             //     stepCount = 0; // Reset step count if the limit is reached

//             //     if (training)
//             //     {
//             //         for (int i = 0; i < numSteps; i++)
//             //         // TODO: Handle done flag
//             //         List<Sample> miniBatch = GetMiniBatch();
//             //         // TODO: Unique losses
//             //     }
//             // }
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

//         // public float GetMiniBatchLoss(ref SubModel model)
//         // {
//         //     // Compute predictions for each sample under current model parameters
//         //     // Compute the mean loss for the batch
//         //     // Return loss for the gradients to be computed
//         // }

//         // Losses

//         // Soft Value Function Loss = E[1/2 * (V(s) - E[Q(s,a) - log pi(a|s)] ^ 2]
//         // = Expectation over a distribution of states from the replay buffer of the following squared residual error:
//         // 1/2 * (predicted state-action value - Expectation over a distribution actions from the current policy (on the replay buffer states) of [predicted action value - log probability that the policy takes that action given the state])^2
//         // Gradient = abla V(s) * (V(s) - Q(s,a) + log pi(a|s))
//         // = the gradient with respect to the parameters of the value function (to propagate the error) * (predicted state-action value - prediction action value + log probability that the policy takes that action given the state)

//         // Soft Q Function Loss = E[1/2 * (Q(s,a) - Q^(s,a))^2]
//         // = Expectation over the distribution of state-action pairs from the replay buffer of the following soft Bellman residual error:
//         // 1/2 * (predicted action value - target action value)^2
//         // Where the target action value Q^(s,a) = r(s,a) + gamma * E[V^(s')]
//         // = reward signal at state-action pair (s,a) + discount factor * expectation over the transition probability distribution (result of MDP) of [exponential moving average prediction of the next state's value]
//         // Gradient = abla Q(s,a) * (Q(s,a) - r(s,a) + gamma * V^(s'))
//         // = the gradient with respect to the parameters of the Q function (to propagate the error) * (predicted action value - reward signal at state-action pair + discount factor * exponential moving average prediction of the next state's value)
        
//         // Policy Loss = E[DKL(pi(.|s) || exp(Q(s,.))/Z(s))]
//         // = Expectation over the distribution of states from the replay buffer of the following KL divergence:
//         // DKL(pi(.|s) || exp(Q(s,.))/Z(s))
//         // = KL divergence between the current policy and the distribution proportional to the exponential of the Q function, normalized by Z(s)
//         // ! Redefined using a_t = f_phi(epsilon_t; s_t) where epsilon_t is a random noise sample and f_phi is the policy network parameterized by phi.
//         // = E[log pi(f(epsilon; s) | s) - Q(s, f(epsilon; s))]
//         // = Expectation over the distribution of states from the replay buffer, epsilon a random noise sample of N(0,1), of the following:
//         // the log probability of the action generated by the policy given the state minus the predicted action value of that action.
//         // Gradient = abla_phi log pi(a,s) + (abla_a_t log pi(a,s) - abla_a_t Q(s,a)) * abla_phi f_phi(epsilon; s)
//         // = the gradient with respect to the parameters of the policy network (to propagate the error) * (the derivative of the log probability of the action with respect to the action minus the derivative of the Q function with respect to the action) * (the derivative of the action with respect to the policy parameters)
//     }
// }

// // @torch.no_grad()
// // def unpack_batch_sac(batch, val_net, twing_net, policy_net, gamma: float, ent_alpha: float, device="cpu"):
// //     states_v, actions_v, ref_q_v = unpack_batch_a2c(batch, val_net, gamma, device)

// //     mu_v = policy_net(states_v)
// //     act_dist = distr.Normal(mu_v, torch.exp(policy_net.logstd))
// //     acts_v = act_dist.sample()
// //     q1_v, q2_v = twing_net(states_v, acts_v)
// //     ref_vals_v = torch.min(q1_v, q2_v).squeeze() - ent_alpha * act_dist.log_prob(acts_v).sum(dim=1)
// //     retutn states_v, actions_v, ref_vals_v, ref_q_v


// // Algorithm
// // Initialize
// //      policy = mlp        // policy pi predicts an action from a state
// //      soft_Q_1 = mlp      // Q refers to an action-value function: expected return from state-action pair
// //      soft_Q_2 = mlp      // What is the difference between the two Q functions?
// //                          // Soft since its an approximation using NNs
// //      soft_V_1 = soft_Q_1.copy        // V refers to a state-value function: expected return from a state
// //      soft_V_2 = soft_Q_2.copy
// //      replay_buffer: {(state, action, reward(state, action), next_state, done_flag)}
// //
// // for each iteration do
// //      for each environment step do
// //          state = observe()
// //          action = policy(state)      // a_t ~ pi_theta(a_t | s_t)
// //          execute(action)
// //          next_state = observe()      // s_{t+1} ~ p(s_{ t + 1} | s_t, a_t)
// //          reward = reward(state, action)
// //          done_flag = done()      // done_flag = 1 if s_{t+1} is terminal, else 0
// //          replay_buffer.append(state, action, reward, next_state, done_flag)        // D <- D \cup {(s_t, a_t, r(s_t, a_t), s_{t+1})}
// //          if (done_flag) then reset_environment()
// //      end for
// //      for each gradient step do
// //          batch = sample(replay_buffer)        // Sample a batch of transitions from the replay buffer
// //          
// //          psi <- psi - lamba_V * del_psi * J_V(psi)
// //          theta_i <- theta_i - lambda_Q * del_theta_i * J_Q(theta_i) for i in {1, 2}
// //          phi < -phi - lambda_pi * del_phi * J_pi(phi)
// //          psi_bar < -tau * psi + (1 - tau) * psi_bar
// //      end for
// // end for