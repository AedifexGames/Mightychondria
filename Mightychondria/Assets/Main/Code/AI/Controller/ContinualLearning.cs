using System;
using System.Collections.Generic;
using UnityEngine;
using AI.Calculation;
using System.IO;

// Note: This file used Generative AI due to time constraint.

namespace AI.Controller
{
    public enum ConsolidationTrigger { MapChange, StageChange, EveryNUpdates, Manual }

    // Continual learning settings for SACTrainer
    //   Plasticity:  Continual Backprop (Dohare et al., "Continual Backprop: SGD with Persistent Randomness" and
    //                "Loss of plasticity in deep continual learning", Nature 2024) plus a small L2 penalty, which is how
    //                the Nature paper ran it in RL
    //   Primacy bias: periodic Shrink & Perturb (Ash & Adams) and optional last-layer resets (Nikishin et al.), both cited
    //                in the Nature paper; resets keep the replay buffer
    //   Forgetting:  Synaptic Intelligence (Zenke et al. 2017) with consolidation at map or stage changes
    [Serializable]
    public class ContinualLearningSettings
    {
        [Header("Plasticity: Continual Backprop")]
        public bool continualBackprop = true;
        [Tooltip("rho: expected fraction of mature units replaced per layer per update. 1e-4 on a 64-unit layer is one unit every ~160 updates.")]
        public float replacementRate = 1e-4f;
        [Tooltip("eta: decay of the running contribution utility.")]
        [Range(0f, 1f)] public float utilityDecay = 0.99f;
        [Tooltip("m: updates a new unit is protected from replacement.")]
        public int maturityThreshold = 1000;

        [Header("Plasticity: L2")]
        [Tooltip("Added to the gradient as weightDecay * w before Adam. Keeps weights small, one of the plasticity correlates in the Nature paper.")]
        public float weightDecay = 1e-5f;

        [Header("Primacy bias: soft and hard resets")]
        [Tooltip("Updates between Shrink & Perturb steps (w = shrink * w + perturb * fresh init). 0 = off.")]
        public int shrinkPerturbEvery = 20000;
        [Range(0f, 1f)] public float shrinkFactor = 0.98f;
        public float perturbScale = 0.02f;
        [Tooltip("Updates between resets of the last layer of the actor heads and the critics (targets follow). 0 = off.")]
        public int resetLastLayersEvery = 0;
        [Tooltip("No shrink & perturb or resets before this many updates.")]
        public int resetWarmup = 10000;

        [Header("Forgetting: Synaptic Intelligence")]
        public bool synapticIntelligence = true;
        [Tooltip("c for the actor trunk and heads.")]
        public float siStrengthActor = 0.1f;
        [Tooltip("c for the critics and the powerup head. Lower than the actor because TD targets keep moving.")]
        public float siStrengthCritic = 0.01f;
        [Tooltip("xi: damping in Omega = omega / (delta^2 + xi).")]
        public float siDamping = 0.1f;
        [Tooltip("Importance kept at each consolidation. 1 = sum over all tasks as in the paper, < 1 forgets old importance so the network doesn't stiffen (which would cost plasticity).")]
        [Range(0f, 1f)] public float siImportanceDecay = 0.9f;
        public ConsolidationTrigger consolidateOn = ConsolidationTrigger.MapChange;
        public int consolidateEveryNUpdates = 5000;
        [Tooltip("A task shorter than this many updates is folded into the next one.")]
        public int minUpdatesBetweenConsolidations = 200;

        [Header("Measurement")]
        [Tooltip("tau for dormant units: mean |h| below tau x the layer's mean (Sokar et al. 2023).")]
        public float dormantThreshold = 0.025f;
        [Tooltip("Rows of the representation matrix kept for stable / effective rank.")]
        public int rankSamples = 256;
    }

    // A network that reads this network's output layer as its input, so that layer counts as hidden for continual backprop
    public struct Consumer
    {
        public SubModel model;          // A copy of the struct still shares the NativeArrays, so writes reach the real model
        public ContinualLearner learner;
        public Consumer(SubModel model, ContinualLearner learner) { this.model = model; this.learner = learner; }
    }

    // Per-network state for continual learning and plasticity measurement
    // Call order for one update: Record (every training forward pass) -> BeforeUpdate -> UpdatePass -> AfterUpdate -> StepContinualBackprop
    public class ContinualLearner
    {
        public readonly string label;
        private readonly ContinualLearningSettings settings;
        private readonly float siStrength;
        private readonly bool outputIsHidden;
        private readonly bool scaleOutputLayer;

        private readonly int numLayers;
        private readonly int numNodes;
        private readonly int numWeights;
        private readonly List<int> layerSizes;
        private readonly List<int> layerStarts;
        private readonly List<int> weightStarts;
        private readonly List<string> activationNames;

        // Activity: per minibatch (continual backprop) and per diagnosis window (measurements)
        private readonly float[] batchAbs;
        private int batchN;
        private readonly float[] windowAbs;
        private readonly int[] windowActive;
        private readonly int[] windowSaturated;
        private int windowN;
        private readonly int rankLayer;
        private readonly List<float[]> rankRows = new();
        private int rankCursor;

        // Continual backprop
        private readonly float[] utility;
        private readonly int[] age;
        private readonly float[] replaceDebt;
        private int replacedSinceLog;
        public int ReplacedTotal { get; private set; }

        // Synaptic intelligence (weights then biases)
        private readonly float[] wOmega, wImportance, wAnchor, wStart, wPrev, wGrad;
        private readonly float[] bOmega, bImportance, bAnchor, bStart, bPrev, bGrad;
        private bool siInitialized;
        private int updatesSinceConsolidation;
        public int Consolidations { get; private set; }
        public int UpdatesSinceConsolidation => updatesSinceConsolidation;

        public ContinualLearner(SubModel model, ContinualLearningSettings settings, string label, bool isCritic, bool outputIsHidden = false, bool scaleOutputLayer = true)
        {
            this.label = label;
            this.settings = settings;
            this.outputIsHidden = outputIsHidden;
            this.scaleOutputLayer = scaleOutputLayer;
            siStrength = isCritic ? settings.siStrengthCritic : settings.siStrengthActor;

            layerSizes = new List<int>(model.layerSizes);
            layerStarts = new List<int>(model.layerStartIndices);
            weightStarts = new List<int>(model.weightStartIndices);
            activationNames = new List<string>(model.layerActivations);
            numLayers = layerSizes.Count;
            numNodes = model.activations.Length;
            numWeights = model.weights.Length;

            batchAbs = new float[numNodes];
            windowAbs = new float[numNodes];
            windowActive = new int[numNodes];
            windowSaturated = new int[numNodes];
            utility = new float[numNodes];
            age = new int[numNodes];
            replaceDebt = new float[numLayers];

            // Representation used for stable / effective rank: the output when it feeds another network, else the last hidden layer
            rankLayer = outputIsHidden ? numLayers - 1 : numLayers - 2;

            wOmega = new float[numWeights]; wImportance = new float[numWeights]; wAnchor = new float[numWeights];
            wStart = new float[numWeights]; wPrev = new float[numWeights]; wGrad = new float[numWeights];
            bOmega = new float[numNodes]; bImportance = new float[numNodes]; bAnchor = new float[numNodes];
            bStart = new float[numNodes]; bPrev = new float[numNodes]; bGrad = new float[numNodes];
        }

        private bool IsHidden(int layer) => layer >= 1 && (layer <= numLayers - 2 || (layer == numLayers - 1 && outputIsHidden));
        private bool IsReLU(int layer) => activationNames[layer].ToLower() == "relu";
        private bool IsTanh(int layer) => activationNames[layer].ToLower() == "tanh";

        #region Activity

        // Call right after a training forward pass of this network
        public void Record(ref SubModel model)
        {
            batchN++;
            windowN++;
            for (int layer = 1; layer < numLayers; layer++)
            {
                if (!IsHidden(layer)) continue;
                bool relu = IsReLU(layer);
                bool tanh = IsTanh(layer);
                int start = layerStarts[layer];
                for (int i = 0; i < layerSizes[layer]; i++)
                {
                    int n = start + i;
                    float h = model.activations[n];
                    float a = Mathf.Abs(h);
                    batchAbs[n] += a;
                    windowAbs[n] += a;
                    if (relu ? h > 0f : a > 1e-6f) windowActive[n]++;
                    if (tanh && a > 0.99f) windowSaturated[n]++;
                }
            }

            if (rankLayer >= 1 && settings.rankSamples > 0)
            {
                int size = layerSizes[rankLayer];
                float[] row;
                if (rankRows.Count < settings.rankSamples) { row = new float[size]; rankRows.Add(row); }
                else { row = rankRows[rankCursor]; rankCursor = (rankCursor + 1) % rankRows.Count; }
                int start = layerStarts[rankLayer];
                for (int i = 0; i < size; i++) row[i] = model.activations[start + i];
            }
        }

        #endregion

        #region Gradient step hooks

        // Before UpdatePass: remember the task gradient and parameters, then add the SI and L2 penalty gradients
        public void BeforeUpdate(ref SubModel model)
        {
            if (!siInitialized) InitializeAnchors(ref model);

            bool si = settings.synapticIntelligence && siStrength > 0f;
            float wd = settings.weightDecay;
            for (int k = 0; k < numWeights; k++)
            {
                float g = model.weightGrads[k];
                float w = model.weights[k];
                wGrad[k] = g;
                wPrev[k] = w;
                float extra = wd * w;
                if (si) extra += 2f * siStrength * wImportance[k] * (w - wAnchor[k]);
                model.weightGrads[k] = g + extra;
            }
            for (int k = 0; k < numNodes; k++)
            {
                float g = model.biasGrads[k];
                float b = model.biases[k];
                bGrad[k] = g;
                bPrev[k] = b;
                if (si) model.biasGrads[k] = g + 2f * siStrength * bImportance[k] * (b - bAnchor[k]);
            }
        }

        // After UpdatePass: SI path integral, omega += -g * delta theta (g is the task gradient, without the penalties)
        public void AfterUpdate(ref SubModel model)
        {
            updatesSinceConsolidation++;
            if (!settings.synapticIntelligence) return;
            for (int k = 0; k < numWeights; k++) wOmega[k] -= wGrad[k] * (model.weights[k] - wPrev[k]);
            for (int k = 0; k < numNodes; k++) bOmega[k] -= bGrad[k] * (model.biases[k] - bPrev[k]);
        }

        private void InitializeAnchors(ref SubModel model)
        {
            for (int k = 0; k < numWeights; k++) { wAnchor[k] = wStart[k] = model.weights[k]; }
            for (int k = 0; k < numNodes; k++) { bAnchor[k] = bStart[k] = model.biases[k]; }
            siInitialized = true;
        }

        // End of a task: Omega = decay * Omega + max(omega, 0) / (delta^2 + xi), anchors move to the current parameters
        public bool Consolidate(ref SubModel model, bool force = false)
        {
            if (!settings.synapticIntelligence) return false;
            if (!siInitialized) { InitializeAnchors(ref model); return false; }
            if (!force && updatesSinceConsolidation < settings.minUpdatesBetweenConsolidations) return false;

            float decay = settings.siImportanceDecay;
            float xi = Mathf.Max(settings.siDamping, 1e-8f);
            for (int k = 0; k < numWeights; k++)
            {
                float w = model.weights[k];
                float delta = w - wStart[k];
                wImportance[k] = decay * wImportance[k] + Mathf.Max(wOmega[k], 0f) / (delta * delta + xi);
                wOmega[k] = 0f;
                wAnchor[k] = wStart[k] = w;
            }
            for (int k = 0; k < numNodes; k++)
            {
                float b = model.biases[k];
                float delta = b - bStart[k];
                bImportance[k] = decay * bImportance[k] + Mathf.Max(bOmega[k], 0f) / (delta * delta + xi);
                bOmega[k] = 0f;
                bAnchor[k] = bStart[k] = b;
            }
            updatesSinceConsolidation = 0;
            Consolidations++;
            return true;
        }

        public float SIPenalty(ref SubModel model)
        {
            if (!settings.synapticIntelligence || !siInitialized) return 0f;
            double sum = 0;
            for (int k = 0; k < numWeights; k++) { float d = model.weights[k] - wAnchor[k]; sum += wImportance[k] * d * d; }
            for (int k = 0; k < numNodes; k++) { float d = model.biases[k] - bAnchor[k]; sum += bImportance[k] * d * d; }
            return (float)(siStrength * sum);
        }

        public float MeanImportance()
        {
            double sum = 0;
            for (int k = 0; k < numWeights; k++) sum += wImportance[k];
            return numWeights > 0 ? (float)(sum / numWeights) : 0f;
        }

        // A reinitialized parameter is a new synapse: no importance, anchored at its new value
        private void ForgetParameter(bool isWeight, int k, float value)
        {
            if (isWeight) { wOmega[k] = 0f; wImportance[k] = 0f; wAnchor[k] = value; wStart[k] = value; wPrev[k] = value; }
            else { bOmega[k] = 0f; bImportance[k] = 0f; bAnchor[k] = value; bStart[k] = value; bPrev[k] = value; }
        }

        #endregion

        #region Continual backprop

        // Generate-and-test after the gradient step. Uses the minibatch average of |h| (the minibatch variant in the Nature paper)
        public int StepContinualBackprop(ref SubModel model, Consumer[] consumers = null)
        {
            if (batchN == 0) return 0;
            int replaced = 0;
            float eta = settings.utilityDecay;

            for (int layer = 1; layer < numLayers; layer++)
            {
                if (!IsHidden(layer)) continue;
                bool isOutput = layer == numLayers - 1;
                if (isOutput && (consumers == null || consumers.Length == 0)) continue;

                int start = layerStarts[layer];
                int size = layerSizes[layer];
                int eligible = 0;
                for (int i = 0; i < size; i++)
                {
                    int n = start + i;
                    float meanAbs = batchAbs[n] / batchN;
                    float outgoing = isOutput ? ConsumerOutgoing(consumers, i) : OutgoingMagnitude(ref model, layer, i);
                    utility[n] = eta * utility[n] + (1f - eta) * meanAbs * outgoing;
                    age[n]++;
                    if (age[n] > settings.maturityThreshold) eligible++;
                }

                if (!settings.continualBackprop || eligible == 0) continue;
                replaceDebt[layer] += eligible * settings.replacementRate;
                while (replaceDebt[layer] >= 1f)
                {
                    int worst = -1;
                    float worstUtility = float.MaxValue;
                    for (int i = 0; i < size; i++)
                    {
                        int n = start + i;
                        if (age[n] <= settings.maturityThreshold) continue;
                        if (utility[n] < worstUtility) { worstUtility = utility[n]; worst = i; }
                    }
                    if (worst < 0) { replaceDebt[layer] = 0f; break; }
                    ReinitializeUnit(ref model, layer, worst, consumers);
                    replaceDebt[layer] -= 1f;
                    replaced++;
                }
            }

            Array.Clear(batchAbs, 0, batchAbs.Length);
            batchN = 0;
            replacedSinceLog += replaced;
            ReplacedTotal += replaced;
            return replaced;
        }

        private float OutgoingMagnitude(ref SubModel model, int layer, int unit)
        {
            int start = weightStarts[layer];
            int cols = layerSizes[layer];
            int rows = layerSizes[layer + 1];
            float sum = 0f;
            for (int r = 0; r < rows; r++) sum += Mathf.Abs(model.weights[start + r * cols + unit]);
            return sum;
        }

        private static float ConsumerOutgoing(Consumer[] consumers, int unit)
        {
            float sum = 0f;
            foreach (Consumer consumer in consumers)
            {
                SubModel c = consumer.model;
                int start = c.weightStartIndices[0];
                int cols = c.layerSizes[0];
                int rows = c.layerSizes[1];
                if (unit >= cols) continue;
                for (int r = 0; r < rows; r++) sum += Mathf.Abs(c.weights[start + r * cols + unit]);
            }
            return sum;
        }

        // Fresh input weights from the initial distribution, outgoing weights 0 so the network's function doesn't change
        // Adam: m = 0 and v = the layer's mean v, so the first steps of the new unit aren't oversized (no per-weight Adam step count here)
        private void ReinitializeUnit(ref SubModel model, int layer, int unit, Consumer[] consumers)
        {
            int inLayer = layer - 1;
            int inStart = weightStarts[inLayer];
            int inCols = layerSizes[inLayer];
            float std = Initialization.HeStd(ref model, inLayer, scaleOutputLayer);
            float vFill = MeanV(model.vWeights, inStart, inCols * layerSizes[layer]);
            for (int j = 0; j < inCols; j++)
            {
                int k = inStart + unit * inCols + j;
                float w = MSC.RandomGaussian(0f, std);
                model.weights[k] = w;
                model.mWeights[k] = 0f;
                model.vWeights[k] = vFill;
                ForgetParameter(true, k, w);
            }

            int b = layerStarts[layer] + unit;
            model.biases[b] = Initialization.BiasConstant;
            model.mBiases[b] = 0f;
            model.vBiases[b] = MeanV(model.vBiases, layerStarts[layer], layerSizes[layer]);
            ForgetParameter(false, b, Initialization.BiasConstant);

            if (layer == numLayers - 1)
            {
                foreach (Consumer consumer in consumers) ZeroIncoming(consumer.model, consumer.learner, unit);
            }
            else
            {
                int outStart = weightStarts[layer];
                int outCols = layerSizes[layer];
                int outRows = layerSizes[layer + 1];
                float outV = MeanV(model.vWeights, outStart, outCols * outRows);
                for (int r = 0; r < outRows; r++)
                {
                    int k = outStart + r * outCols + unit;
                    model.weights[k] = 0f;
                    model.mWeights[k] = 0f;
                    model.vWeights[k] = outV;
                    ForgetParameter(true, k, 0f);
                }
            }

            int n = layerStarts[layer] + unit;
            utility[n] = 0f;
            age[n] = 0;
        }

        private static void ZeroIncoming(SubModel c, ContinualLearner owner, int unit)
        {
            int start = c.weightStartIndices[0];
            int cols = c.layerSizes[0];
            int rows = c.layerSizes[1];
            if (unit >= cols) return;
            float v = MeanV(c.vWeights, start, cols * rows);
            for (int r = 0; r < rows; r++)
            {
                int k = start + r * cols + unit;
                c.weights[k] = 0f;
                c.mWeights[k] = 0f;
                c.vWeights[k] = v;
                owner?.ForgetParameter(true, k, 0f);
            }
        }

        private static float MeanV(Unity.Collections.NativeArray<float> v, int start, int length)
        {
            if (length <= 0) return 0f;
            double sum = 0;
            for (int i = start; i < start + length; i++) sum += v[i];
            return (float)(sum / length);
        }

        #endregion

        #region Resets (primacy bias)

        // Shrink & Perturb: w = shrink * w + perturb * (sample from the initial distribution)
        public void ShrinkAndPerturb(ref SubModel model)
        {
            float shrink = settings.shrinkFactor;
            float perturb = settings.perturbScale;
            for (int layer = 0; layer < weightStarts.Count; layer++)
            {
                float std = Initialization.HeStd(ref model, layer, scaleOutputLayer);
                int start = weightStarts[layer];
                int size = layerSizes[layer] * layerSizes[layer + 1];
                for (int k = start; k < start + size; k++) model.weights[k] = shrink * model.weights[k] + perturb * MSC.RandomGaussian(0f, std);
            }
            for (int k = layerStarts[1]; k < numNodes; k++) model.biases[k] = shrink * model.biases[k] + (1f - shrink) * Initialization.BiasConstant;
        }

        // Fresh last weight layer and output biases, Adam state and SI importance for them cleared
        public void ResetLastLayer(ref SubModel model)
        {
            int last = weightStarts.Count - 1;
            float std = Initialization.HeStd(ref model, last, scaleOutputLayer);
            int start = weightStarts[last];
            int size = layerSizes[last] * layerSizes[last + 1];
            for (int k = start; k < start + size; k++)
            {
                float w = MSC.RandomGaussian(0f, std);
                model.weights[k] = w; model.mWeights[k] = 0f; model.vWeights[k] = 0f;
                ForgetParameter(true, k, w);
            }
            int outStart = layerStarts[numLayers - 1];
            for (int k = outStart; k < numNodes; k++)
            {
                model.biases[k] = Initialization.BiasConstant; model.mBiases[k] = 0f; model.vBiases[k] = 0f;
                ForgetParameter(false, k, Initialization.BiasConstant);
            }
        }

        #endregion

        #region Checkpoint

        // Synaptic Intelligence importance and anchors plus continual backprop utilities and ages, so a resumed run keeps
        // its forgetting protection. Per-minibatch and per-window statistics are not saved (they restart empty)
        public void WriteState(BinaryWriter writer)
        {
            writer.Write(numWeights);
            writer.Write(numNodes);
            writer.Write(numLayers);
            writer.Write(siInitialized);
            writer.Write(updatesSinceConsolidation);
            writer.Write(Consolidations);
            writer.Write(ReplacedTotal);
            foreach (float[] values in new[] { wOmega, wImportance, wAnchor, wStart, bOmega, bImportance, bAnchor, bStart, utility, replaceDebt })
            {
                writer.Write(values.Length);
                foreach (float v in values) writer.Write(v);
            }
            writer.Write(age.Length);
            foreach (int a in age) writer.Write(a);
        }

        // Returns false, leaving this learner untouched, when the saved network has a different shape
        public bool ReadState(BinaryReader reader)
        {
            if (reader.ReadInt32() != numWeights || reader.ReadInt32() != numNodes || reader.ReadInt32() != numLayers) return false;
            bool initialized = reader.ReadBoolean();
            int sinceConsolidation = reader.ReadInt32();
            int consolidations = reader.ReadInt32();
            int replacedTotal = reader.ReadInt32();
            float[][] targets = { wOmega, wImportance, wAnchor, wStart, bOmega, bImportance, bAnchor, bStart, utility, replaceDebt };
            float[][] loaded = new float[targets.Length][];
            for (int t = 0; t < targets.Length; t++)
            {
                int length = reader.ReadInt32();
                if (length != targets[t].Length) return false;
                loaded[t] = new float[length];
                for (int i = 0; i < length; i++) loaded[t][i] = reader.ReadSingle();
            }
            int ageLength = reader.ReadInt32();
            if (ageLength != age.Length) return false;
            int[] loadedAge = new int[ageLength];
            for (int i = 0; i < ageLength; i++) loadedAge[i] = reader.ReadInt32();

            for (int t = 0; t < targets.Length; t++) Array.Copy(loaded[t], targets[t], targets[t].Length);
            Array.Copy(loadedAge, age, age.Length);
            siInitialized = initialized;
            updatesSinceConsolidation = sinceConsolidation;
            Consolidations = consolidations;
            ReplacedTotal = replacedTotal;
            return true;
        }

        #endregion

        #region Measurement

        // Writes the plasticity measurements for the window since the last call, then starts a new window
        //   dead      ReLU units that output 0 for every recorded input (the Nature paper's definition, over all inputs in the window
        //             rather than the single last forward pass)
        //   saturated tanh units with |h| > 0.99 for every recorded input
        //   dormant   units whose mean |h| is under dormantThreshold x their layer's mean (Sokar et al.)
        //   stable rank / effective rank of the representation layer, from its singular values over the recorded inputs
        public void LogDiagnostics(ref SubModel model, MetricsLog log)
        {
            if (log == null || windowN == 0) return;

            int hiddenUnits = 0, deadUnits = 0, dormantUnits = 0;
            for (int layer = 1; layer < numLayers; layer++)
            {
                if (!IsHidden(layer)) continue;
                int start = layerStarts[layer];
                int size = layerSizes[layer];
                bool relu = IsReLU(layer);
                bool tanh = IsTanh(layer);

                float layerMean = 0f;
                for (int i = 0; i < size; i++) layerMean += windowAbs[start + i] / windowN;
                layerMean /= Mathf.Max(1, size);

                int dead = 0, dormant = 0, saturated = 0;
                for (int i = 0; i < size; i++)
                {
                    int n = start + i;
                    if (relu && windowActive[n] == 0) dead++;
                    if (tanh && windowSaturated[n] == windowN) saturated++;
                    float meanAbs = windowAbs[n] / windowN;
                    if (layerMean <= 0f || meanAbs <= settings.dormantThreshold * layerMean) dormant++;
                }
                string graph = $"[SAC] Plasticity {label} (layer {layer})";
                if (relu) log.Add("dead", (float)dead / size, graph);
                if (tanh) log.Add("saturated", (float)saturated / size, graph);
                log.Add("dormant", (float)dormant / size, graph);

                hiddenUnits += size;
                deadUnits += relu ? dead : saturated;
                dormantUnits += dormant;
            }

            if (hiddenUnits > 0)
            {
                log.Add(label, (float)deadUnits / hiddenUnits, "[SAC] Dead Units (fraction, whole window)");
                log.Add(label, (float)dormantUnits / hiddenUnits, "[SAC] Dormant Units (fraction)");
            }

            if (rankRows.Count >= 2)
            {
                (float stable, float effective) = Ranks(rankRows, layerSizes[rankLayer]);
                log.Add(label, stable, "[SAC] Stable Rank (representation)");
                log.Add(label, effective, "[SAC] Effective Rank (representation)");
            }

            double absSum = 0;
            for (int k = 0; k < numWeights; k++) absSum += Mathf.Abs(model.weights[k]);
            log.Add(label, numWeights > 0 ? (float)(absSum / numWeights) : 0f, "[SAC] Mean |weight|");

            log.Add(label, replacedSinceLog, "[SAC] CBP Units Replaced");
            if (settings.synapticIntelligence)
            {
                log.Add(label, SIPenalty(ref model), "[SAC] SI Penalty");
                log.Add(label, MeanImportance(), "[SAC] SI Mean Importance");
            }

            Array.Clear(windowAbs, 0, windowAbs.Length);
            Array.Clear(windowActive, 0, windowActive.Length);
            Array.Clear(windowSaturated, 0, windowSaturated.Length);
            windowN = 0;
            rankRows.Clear();
            rankCursor = 0;
            replacedSinceLog = 0;
        }

        // Singular values of the n x d representation matrix from the eigenvalues of its d x d Gram matrix
        // Stable rank: smallest k with sum of the top k singular values > 99% of the total (Nature paper, Fig. 2d)
        // Effective rank: exp(entropy of the normalized singular values) (Nature paper, eq. 2)
        public static (float stable, float effective) Ranks(List<float[]> rows, int d)
        {
            double[,] gram = new double[d, d];
            foreach (float[] row in rows)
                for (int i = 0; i < d; i++)
                {
                    double ri = row[i];
                    if (ri == 0) continue;
                    for (int j = i; j < d; j++) gram[i, j] += ri * row[j];
                }
            for (int i = 0; i < d; i++) for (int j = 0; j < i; j++) gram[i, j] = gram[j, i];

            double[] eig = SymmetricEigenvalues(gram, d);
            double[] sigma = new double[d];
            double total = 0;
            for (int i = 0; i < d; i++) { sigma[i] = Math.Sqrt(Math.Max(eig[i], 0)); total += sigma[i]; }
            if (total <= 1e-12) return (0f, 0f);
            Array.Sort(sigma);
            Array.Reverse(sigma);

            int stable = d;
            double cumulative = 0;
            for (int k = 0; k < d; k++)
            {
                cumulative += sigma[k];
                if (cumulative / total > 0.99) { stable = k + 1; break; }
            }

            double entropy = 0;
            for (int k = 0; k < d; k++)
            {
                double p = sigma[k] / total;
                if (p > 0) entropy -= p * Math.Log(p);
            }
            return (stable, (float)Math.Exp(entropy));
        }

        // Cyclic Jacobi rotations, fine for the small (<= 64) layers here. Destroys the input
        public static double[] SymmetricEigenvalues(double[,] a, int n)
        {
            for (int sweep = 0; sweep < 64; sweep++)
            {
                double off = 0, diag = 0;
                for (int p = 0; p < n; p++)
                {
                    diag += a[p, p] * a[p, p];
                    for (int q = p + 1; q < n; q++) off += a[p, q] * a[p, q];
                }
                if (off <= 1e-22 * Math.Max(diag, 1e-300)) break;

                for (int p = 0; p < n - 1; p++)
                {
                    for (int q = p + 1; q < n; q++)
                    {
                        double apq = a[p, q];
                        if (Math.Abs(apq) < 1e-300) continue;
                        double theta = (a[q, q] - a[p, p]) / (2.0 * apq);
                        double t = (theta >= 0 ? 1.0 : -1.0) / (Math.Abs(theta) + Math.Sqrt(theta * theta + 1.0));
                        double c = 1.0 / Math.Sqrt(t * t + 1.0);
                        double s = t * c;
                        for (int k = 0; k < n; k++)
                        {
                            double akp = a[k, p], akq = a[k, q];
                            a[k, p] = c * akp - s * akq;
                            a[k, q] = s * akp + c * akq;
                        }
                        for (int k = 0; k < n; k++)
                        {
                            double apk = a[p, k], aqk = a[q, k];
                            a[p, k] = c * apk - s * aqk;
                            a[q, k] = s * apk + c * aqk;
                        }
                    }
                }
            }
            double[] values = new double[n];
            for (int i = 0; i < n; i++) values[i] = a[i, i];
            return values;
        }

        #endregion
    }
}
