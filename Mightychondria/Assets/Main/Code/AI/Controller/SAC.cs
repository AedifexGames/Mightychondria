using UnityEngine;
using AI.Calculation;

public class SAC : MonoBehaviour
{
    [SerializeField] ModelSpecAsset modelSpec;
    private SubModel policy;
    private SubModel Q_function_1;
    private SubModel Q_function_2;

    // ! V function estimated as min(Q_function_1, Q_function_2) - alpha*log(policy(action|state))

    // TODO: Add these to the model spec
    [SerializeField] float tau = 0.1f; // Exponential moving average coefficient
    [SerializeField] float alpha = 0.2f; // Entropy coefficient
    [SerializeField] float gamma = 0.99f; // Discount factor for future rewards
    [SerializeField] float replay_buffer_size = 1000; // Size of the replay buffer
    [SerializeField] float batch_size = 64; // Size of the mini-batch for gradient updates

    [SerializeField] int numSteps = 1;
    [SerializeField] int framesPerInference = 10;
    private int frameCount = 0;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        policy = new SubModel(modelSpec);
        Initialization.GaussianInitialization(ref policy);

        Q_function_1 = new SubModel(modelSpec);
        Initialization.GaussianInitialization(ref Q_function_1);

        Q_function_2 = new SubModel(modelSpec);
        Initialization.GaussianInitialization(ref Q_function_2);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}

// @torch.no_grad()
// def unpack_batch_sac(batch, val_net, twing_net, policy_net, gamma: float, ent_alpha: float, device="cpu"):
//     states_v, actions_v, ref_q_v = unpack_batch_a2c(batch, val_net, gamma, device)

//     mu_v = policy_net(states_v)
//     act_dist = distr.Normal(mu_v, torch.exp(policy_net.logstd))
//     acts_v = act_dist.sample()
//     q1_v, q2_v = twing_net(states_v, acts_v)
//     ref_vals_v = torch.min(q1_v, q2_v).squeeze() - ent_alpha * act_dist.log_prob(acts_v).sum(dim=1)
//     retutn states_v, actions_v, ref_vals_v, ref_q_v

// TODO: Multi-model control
// TODO: Mini batching & replay buffer sampling. Add done flag
// TODO: Exponential moving average of model weights
// TODO: Construct reward signals
// TODO: Unique losses
// TODO: He initialization 
// TODO: Optimizers


// Algorithm
// Initialize
//      policy = mlp        // policy pi predicts an action from a state
//      soft_Q_1 = mlp      // Q refers to an action-value function: expected return from state-action pair
//      soft_Q_2 = mlp      // What is the difference between the two Q functions?
//                          // Soft since its an approximation using NNs
//      soft_V_1 = soft_Q_1.copy        // V refers to a state-value function: expected return from a state
//      soft_V_2 = soft_Q_2.copy
//      replay_buffer: {(state, action, reward(state, action), next_state, done_flag)}
//
// for each iteration do
//      for each environment step do
//          state = observe()
//          action = policy(state)      // a_t ~ pi_theta(a_t | s_t)
//          execute(action)
//          next_state = observe()      // s_{t+1} ~ p(s_{ t + 1} | s_t, a_t)
//          reward = reward(state, action)
//          done_flag = done()      // done_flag = 1 if s_{t+1} is terminal, else 0
//          replay_buffer.append(state, action, reward, next_state, done_flag)        // D <- D \cup {(s_t, a_t, r(s_t, a_t), s_{t+1})}
//          if (done_flag) then reset_environment()
//      end for
//      for each gradient step do
//          batch = sample(replay_buffer)        // Sample a batch of transitions from the replay buffer
//          
//          psi <- psi - lamba_V * del_psi * J_V(psi)
//          theta_i <- theta_i - lambda_Q * del_theta_i * J_Q(theta_i) for i in {1, 2}
//          phi < -phi - lambda_pi * del_phi * J_pi(phi)
//          psi_bar < -tau * psi + (1 - tau) * psi_bar
//      end for
// end for