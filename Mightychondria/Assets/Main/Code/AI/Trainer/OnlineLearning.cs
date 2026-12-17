using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;

namespace AI.Controller
{
    // In-game learning for the CPUs, on the same object as SACTrainer (with Gameplay Mode on) and GameplayRounds
    //
    // Three sets of weights:
    //   default   - the shipped model, read-only, always available to fall back to
    //   live      - what the CPUs play with (SACTrainer's live copy of the actor)
    //   candidate - SACTrainer's own networks, which keep training on CPU and player experience
    // Every few thousand updates the candidate's health is checked. A healthy candidate becomes live and is on probation for
    // a number of CPU episodes; if CPU play gets clearly worse than the shipped model's, the previous live weights come back.
    // Repeated failures reset everything to the default and halve the learning rate; too many resets stop learning for good
    // (until a new model version ships). Accepted weights are saved in the player's save folder and picked up next session.
    [DefaultExecutionOrder(-40)] // After SACTrainer (-50)
    public class OnlineLearning : MonoBehaviour
    {
        [Header("Learning")]
        [SerializeField] private bool learnDuringPlay = true;
        [Tooltip("Fraction of the SAC.asset learning rates (and alpha's) used in play.")]
        [SerializeField, Range(0.001f, 1f)] private float learningRateScale = 0.1f;
        [Tooltip("Most gradient updates per second. Each update is spread over Frames Per Update frames on SACTrainer.")]
        [SerializeField, Min(0.1f)] private float maxUpdatesPerSecond = 4f;
        [Tooltip("Pull toward the shipped weights after every update: w += strength * (shipped - w). Bounds how far play can drift.")]
        [SerializeField, Range(0f, 0.05f)] private float anchorStrength = 0.001f;
        [Tooltip("CPUs play the mean action (no jitter). Off = they sample like in training.")]
        [SerializeField] private bool deterministicCPUs = true;

        [Header("Health checks (on the training weights, before they play)")]
        [SerializeField, Min(10)] private int checkEveryUpdates = 1500;
        [SerializeField, Range(0f, 1f)] private float maxTDClipShare = 0.01f;
        [SerializeField, Range(0f, 1f)] private float maxValueClampShare = 0f;
        [Tooltip("Mean target value may move this far from the first check's: band = this x max(1, |first|).")]
        [SerializeField, Min(0.1f)] private float targetValueBand = 1.5f;
        [Tooltip("Policy entropy may fall this far below the first check's.")]
        [SerializeField, Min(0f)] private float maxEntropyDrop = 1f;
        [Tooltip("Critic mean |weight| may grow to this multiple of the first check's.")]
        [SerializeField, Min(1f)] private float maxCriticWeightGrowth = 1.5f;
        [Tooltip("||actor - shipped actor|| / ||shipped actor|| may reach this.")]
        [SerializeField, Min(0f)] private float maxActorDrift = 0.15f;

        [Header("Play checks (on the live weights, while CPUs play)")]
        [Tooltip("CPU episodes used to measure the starting model's play before anything new is allowed to play.")]
        [SerializeField, Min(5)] private int baselineEpisodes = 20;
        [Tooltip("CPU episodes a newly promoted model plays before it counts as good.")]
        [SerializeField, Min(3)] private int probationEpisodes = 12;
        [Tooltip("Roll back when CPU reward per 1000 steps on probation falls this many standard errors below the shipped model's.")]
        [SerializeField, Min(0.5f)] private float rollbackSigmas = 2f;
        [Tooltip("Episodes shorter than this (in steps) are ignored for the play checks.")]
        [SerializeField, Min(1)] private int minEpisodeSteps = 50;

        [Header("Failures")]
        [SerializeField, Min(1)] private int failuresBeforeReset = 3;
        [Tooltip("Resets to the shipped model before learning is switched off for this model version.")]
        [SerializeField, Min(0)] private int maxResets = 3;

        [Header("Saving")]
        [SerializeField] private bool resumeLearnedWeights = true;
        [SerializeField] private string saveFolder = "AI";
        [Tooltip("Clear the in-memory metrics at every check so a long session doesn't keep growing.")]
        [SerializeField] private bool trimMetrics = true;

        private const int saveMagic = 0x4F4E4C4E; // "ONLN"
        private const int saveFormat = 1;

        private SACTrainer trainer;
        private bool initialized = false;
        private TrainerSnapshot defaultSnapshot;   // Shipped
        private TrainerSnapshot liveSnapshot;      // Playing now
        private TrainerSnapshot previousLive;      // What comes back if the one on probation fails
        private float tokens = 0f;
        private float metricsTimer = 0f;
        private int updatesSinceCheck = 0;

        // Baselines
        private bool hasHealthBaseline = false;
        private float baseTargetValue, baseEntropy, baseCriticWeight;
        private readonly List<float> baselineRates = new();
        private bool hasRewardBaseline = false;
        private float baseRateMean, baseRateStd;

        // Probation and failures
        private bool onProbation = false;
        private readonly List<float> probationRates = new();
        private int consecutiveFailures = 0;
        private int resets = 0;
        private float currentScale;
        private bool learningDisabled = false;
        private int promotions = 0, rollbacks = 0;

        public bool LearningActive => initialized && learnDuringPlay && !learningDisabled;
        public string Status { get; private set; } = "starting";

        private string SavePath => $"{Application.persistentDataPath}/{saveFolder}/online_{trainer.Version}.bin";
        private string LogPath => $"{Application.persistentDataPath}/{saveFolder}/online_log.txt";

        void Start()
        {
            trainer = SACTrainer.Instance;
            if (trainer == null || !trainer.Ready) { Debug.LogError("[ONLINE] No ready SACTrainer in the scene."); enabled = false; return; }
            if (!trainer.GameplayMode) Debug.LogWarning("[ONLINE] SACTrainer's Gameplay Mode is off: weights could be written back over the training files.");

            currentScale = learningRateScale;
            trainer.UseSafeContinualSettings();
            defaultSnapshot = trainer.CaptureSnapshot();

            if (resumeLearnedWeights) Load();
            trainer.SetLearningRateScale(currentScale);
            trainer.EnableLiveModels(deterministicCPUs);
            liveSnapshot ??= trainer.CaptureSnapshot();
            trainer.TakeHealth(); // Start the first window clean

            trainer.UpdateGate = AllowUpdate;
            trainer.UpdateApplied += OnUpdateApplied;
            trainer.EpisodeReported += OnEpisode;
            trainer.ShuttingDown += OnShutdown;
            initialized = true;
            trainer.Training = LearningActive;
            Status = learningDisabled ? "learning off (too many failures)" : hasRewardBaseline ? "learning" : "measuring baseline";
            Note($"Started: version {trainer.Version}, learning {(LearningActive ? "on" : "off")}, LR scale {currentScale:G3}, resets so far {resets}");
        }

        void OnDestroy()
        {
            if (trainer == null) return;
            trainer.UpdateGate = null;
            trainer.UpdateApplied -= OnUpdateApplied;
            trainer.EpisodeReported -= OnEpisode;
            trainer.ShuttingDown -= OnShutdown;
        }

        void Update()
        {
            // The agents log every step even when nothing trains; keep a long session's memory flat
            if (trimMetrics && trainer != null && (metricsTimer += Time.unscaledDeltaTime) > 60f)
            {
                metricsTimer = 0f;
                trainer.Metrics.metrics.Clear();
            }
            if (!LearningActive) return;
            tokens = Mathf.Min(tokens + Time.unscaledDeltaTime * maxUpdatesPerSecond, 2f);
        }

        private bool AllowUpdate()
        {
            if (!LearningActive || tokens < 1f) return false;
            tokens -= 1f;
            return true;
        }

        private void OnUpdateApplied()
        {
            if (!LearningActive) return;
            trainer.PullToward(defaultSnapshot, anchorStrength);
            if (++updatesSinceCheck >= checkEveryUpdates)
            {
                updatesSinceCheck = 0;
                CheckCandidate();
                if (trimMetrics) trainer.Metrics.metrics.Clear();
            }
        }

        #region Health checks

        // Returns why the candidate is unhealthy, or null
        private string Diagnose(TrainerHealth h, float drift)
        {
            if (h.nonFinite) return "NaN or infinite weights";
            if (h.valueClampShare > maxValueClampShare) return $"{h.valueClampShare:P1} of critic targets hit the value ceiling";
            if (h.tdClipShare > maxTDClipShare) return $"{h.tdClipShare:P2} of TD errors clipped";
            if (h.alphaAtCap) return $"alpha stuck at its cap ({h.alpha:F3})";
            if (drift > maxActorDrift) return $"actor drifted {drift:P1} from the shipped one";
            if (!hasHealthBaseline) return null;

            float band = targetValueBand * Mathf.Max(1f, Mathf.Abs(baseTargetValue));
            if (Mathf.Abs(h.meanTargetValue - baseTargetValue) > band) return $"mean target value {h.meanTargetValue:F2} vs {baseTargetValue:F2} at the start";
            if (h.meanEntropy < baseEntropy - maxEntropyDrop) return $"entropy fell to {h.meanEntropy:F2} from {baseEntropy:F2}";
            if (baseCriticWeight > 0f && h.criticMeanAbsWeight > maxCriticWeightGrowth * baseCriticWeight)
                return $"critic weights grew to {h.criticMeanAbsWeight / baseCriticWeight:F2}x";
            return null;
        }

        private void CheckCandidate()
        {
            TrainerHealth health = trainer.TakeHealth();
            if (health.updates == 0) return;
            float drift = trainer.RelativeDrift(defaultSnapshot);
            string problem = Diagnose(health, drift);

            if (problem != null)
            {
                Fail($"candidate unhealthy: {problem}", candidateOnly: true);
                return;
            }

            if (!hasHealthBaseline)
            {
                hasHealthBaseline = true;
                baseTargetValue = health.meanTargetValue;
                baseEntropy = health.meanEntropy;
                baseCriticWeight = health.criticMeanAbsWeight;
                Note($"Health baseline: target value {baseTargetValue:F2}, entropy {baseEntropy:F2}, critic |w| {baseCriticWeight:F4}");
            }

            // Nothing new plays until the starting model's play has been measured, or while another is on probation
            if (!hasRewardBaseline || onProbation) return;
            Promote(drift);
        }

        #endregion

        #region Promotion, probation, rollback

        private void Promote(float drift)
        {
            previousLive = liveSnapshot;
            liveSnapshot = trainer.CaptureSnapshot();
            trainer.PublishToLive();
            onProbation = true;
            probationRates.Clear();
            promotions++;
            Status = "new weights on probation";
            Note($"Promoted candidate to live (#{promotions}, actor drift {drift:P1}), probation for {probationEpisodes} CPU episodes");
        }

        private void OnEpisode(EpisodeReport report)
        {
            if (report.human || report.length < minEpisodeSteps || !initialized) return;
            float rate = report.RewardRate;

            if (!hasRewardBaseline)
            {
                baselineRates.Add(rate);
                if (baselineRates.Count < baselineEpisodes) return;
                (baseRateMean, baseRateStd) = MeanStd(baselineRates);
                hasRewardBaseline = true;
                Status = "learning";
                Note($"Play baseline from {baselineRates.Count} CPU episodes: {baseRateMean:F2} +- {baseRateStd:F2} reward / 1000 steps");
                return;
            }

            if (!onProbation) return;
            probationRates.Add(rate);
            if (probationRates.Count < probationEpisodes) return;

            (float mean, float _) = MeanStd(probationRates);
            float standardError = Mathf.Max(baseRateStd, 1e-3f) * Mathf.Sqrt(1f / probationRates.Count + 1f / Mathf.Max(baselineRates.Count, baselineEpisodes));
            float threshold = baseRateMean - rollbackSigmas * standardError;
            onProbation = false;

            if (mean < threshold)
            {
                Fail($"CPU play fell to {mean:F2} reward / 1000 steps (shipped model {baseRateMean:F2}, limit {threshold:F2})", candidateOnly: false);
                return;
            }

            consecutiveFailures = 0;
            Status = "learning";
            Note($"Probation passed: {mean:F2} reward / 1000 steps (shipped model {baseRateMean:F2})");
            Save();
        }

        // candidateOnly: the training weights failed a health check, the live ones are untouched
        // Otherwise the weights on probation failed in play and the previous live weights come back
        private void Fail(string reason, bool candidateOnly)
        {
            consecutiveFailures++;
            rollbacks++;
            if (!candidateOnly && previousLive != null)
            {
                liveSnapshot = previousLive;
                onProbation = false;
            }
            trainer.RestoreSnapshot(liveSnapshot);
            trainer.PublishToLive();
            Note($"Rolled back ({reason}); {consecutiveFailures} failure(s) in a row");

            if (consecutiveFailures >= failuresBeforeReset) ResetToDefault();
            else Status = "learning (after a rollback)";
        }

        private void ResetToDefault()
        {
            resets++;
            consecutiveFailures = 0;
            onProbation = false;
            previousLive = null;
            liveSnapshot = defaultSnapshot;
            trainer.RestoreSnapshot(defaultSnapshot);
            trainer.PublishToLive();
            currentScale *= 0.5f;
            trainer.SetLearningRateScale(currentScale);

            if (resets > maxResets)
            {
                learningDisabled = true;
                trainer.Training = false;
                Status = "learning off (too many failures)";
                Note($"Reset to the shipped model; {resets} resets, learning is off for version {trainer.Version}");
            }
            else
            {
                Status = "learning (reset to shipped model)";
                Note($"Reset to the shipped model ({resets}/{maxResets}), learning rate scale now {currentScale:G3}");
            }
            Save();
        }

        // Back to the shipped model and a clean slate (e.g. from a settings menu)
        public void ForgetLearning()
        {
            if (trainer == null) return;
            trainer.RestoreSnapshot(defaultSnapshot);
            trainer.PublishToLive();
            liveSnapshot = defaultSnapshot;
            previousLive = null;
            onProbation = false;
            consecutiveFailures = resets = 0;
            learningDisabled = false;
            currentScale = learningRateScale;
            trainer.SetLearningRateScale(currentScale);
            trainer.Training = learnDuringPlay;
            try { if (File.Exists(SavePath)) File.Delete(SavePath); } catch (Exception e) { Debug.LogWarning($"[ONLINE] Couldn't delete {SavePath}: {e.Message}"); }
            Status = hasRewardBaseline ? "learning" : "measuring baseline";
            Note("Forgot everything learned in play, back to the shipped model");
        }

        private static (float mean, float std) MeanStd(List<float> values)
        {
            if (values.Count == 0) return (0f, 0f);
            double sum = 0;
            foreach (float v in values) sum += v;
            double mean = sum / values.Count;
            double sq = 0;
            foreach (float v in values) sq += (v - mean) * (v - mean);
            double std = values.Count > 1 ? Math.Sqrt(sq / (values.Count - 1)) : 0;
            return ((float)mean, (float)std);
        }

        #endregion

        #region Saving

        private void OnShutdown()
        {
            // Only weights that passed probation are kept; a candidate still training or on probation is dropped
            Save();
        }

        private void Save()
        {
            if (trainer == null || liveSnapshot == null) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
                string temp = SavePath + ".tmp";
                using (BinaryWriter writer = new BinaryWriter(File.Open(temp, FileMode.Create)))
                {
                    writer.Write(saveMagic);
                    writer.Write(saveFormat);
                    writer.Write(resets);
                    writer.Write(currentScale);
                    writer.Write(learningDisabled);
                    writer.Write(hasHealthBaseline);
                    writer.Write(baseTargetValue);
                    writer.Write(baseEntropy);
                    writer.Write(baseCriticWeight);
                    writer.Write(hasRewardBaseline);
                    writer.Write(baseRateMean);
                    writer.Write(baseRateStd);
                    writer.Write(baselineRates.Count);
                    // While on probation the last accepted weights are the ones worth keeping
                    TrainerSnapshot keep = onProbation && previousLive != null ? previousLive : liveSnapshot;
                    keep.Write(writer);
                }
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(temp, SavePath);
            }
            catch (Exception e) { Debug.LogError($"[ONLINE] Save failed: {e.Message}"); }
        }

        private void Load()
        {
            if (!File.Exists(SavePath)) return;
            try
            {
                using BinaryReader reader = new BinaryReader(File.OpenRead(SavePath));
                if (reader.ReadInt32() != saveMagic || reader.ReadInt32() != saveFormat) throw new InvalidDataException("not an online learning save");
                resets = reader.ReadInt32();
                currentScale = reader.ReadSingle();
                learningDisabled = reader.ReadBoolean();
                hasHealthBaseline = reader.ReadBoolean();
                baseTargetValue = reader.ReadSingle();
                baseEntropy = reader.ReadSingle();
                baseCriticWeight = reader.ReadSingle();
                hasRewardBaseline = reader.ReadBoolean();
                baseRateMean = reader.ReadSingle();
                baseRateStd = reader.ReadSingle();
                int baselineCount = reader.ReadInt32();
                for (int i = 0; i < baselineCount; i++) baselineRates.Add(baseRateMean); // Only the count matters from here on
                TrainerSnapshot learned = TrainerSnapshot.Read(reader);

                if (!trainer.RestoreSnapshot(learned)) throw new InvalidDataException("saved weights don't fit this model");
                liveSnapshot = learned;
                Note($"Resumed learned weights from {SavePath}");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ONLINE] Learned weights not loaded ({e.Message}), starting from the shipped model.");
                trainer.RestoreSnapshot(defaultSnapshot);
                resets = 0; currentScale = learningRateScale; learningDisabled = false;
                hasHealthBaseline = hasRewardBaseline = false;
                baselineRates.Clear();
                liveSnapshot = null;
            }
        }

        private void Note(string message)
        {
            Debug.Log($"[ONLINE] {message}");
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
                File.AppendAllText(LogPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}\n");
            }
            catch { } // The log is a convenience, never a reason to fail
        }

        #endregion
    }
}