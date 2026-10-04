using UnityEngine;

public class SAC : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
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
// TODO: Mini batching & replay buffer sampling
// TODO: Exponential moving average of model weights
// TODO: Construct reward signals
// TODO: Unique losses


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