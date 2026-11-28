using UnityEngine;
using System.Collections.Generic;
using UnityEditor.SceneManagement;

namespace AI.Controller
{
    [RequireComponent(typeof(Rigidbody))]
    public class Curriculum : MonoBehaviour
    {
        [System.Serializable]
        public class StageSettings
        {
            public string name = "stage";

            [Header("Spawning")]
            public Transform[] spawnPoints;
            public float jitter = 0.5f;

            [Header("Observation")]
            [Tooltip("Written to StateParameters.stage. <= 1 casts only the horizontal rays.")]
            public int rayStage = 2;

            [Header("Reward")]
            [Tooltip("Weight of the straight-line distance shaping. Lower it where the route leads away from the coin.")]
            public float shapingScale = 2f;
            [Tooltip("Count-based exploration bonus weight: beta / sqrt(visits to this cell).")]
            public float explorationBeta = 0.05f;

            [Header("Episode")]
            public int maxEpochSteps = 1000;
        }

        [SerializeField] private List<StageSettings> stages = new();
        [SerializeField] private int window = 20;
        [SerializeField, Range(0f, 1f)] private float promoteAt = 0.7f;
        [SerializeField, Range(0f, 1f)] private float replayEarlierStages = 0.2f;
        [SerializeField] private int currentStage = 0;

        private readonly Queue<bool> results = new();
        private Rigidbody rb;
        private int episodeStage;

        public bool HasStages => stages != null && stages.Count > 0;
        public int CurrentStage => currentStage;   // frontier stage
        public int EpisodeStage => episodeStage;   // stage this episode is running
        public StageSettings Active => HasStages ? stages[episodeStage] : null;
    
        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (HasStages) currentStage = Mathf.Clamp(currentStage, 0, stages.Count - 1);
        }
    

        public StageSettings BeginEpisode()
        {
            if (!HasStages) return null;

            episodeStage = (currentStage > 0 && Random.value < replayEarlierStages)
                ? Random.Range(0, currentStage)
                : currentStage;

            StageSettings s = stages[episodeStage];

            if (s.spawnPoints != null && s.spawnPoints.Length > 0)
            {
                Transform point = s.spawnPoints[Random.Range(0, s.spawnPoints.Length)];
                Vector2 j = Random.insideUnitCircle * s.jitter;
                Vector3 pos = point.position + new Vector3(j.x, 0f, j.y);

                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.position = pos;
                transform.position = pos;
                UnityEngine.Physics.SyncTransforms();
            }

            return s;
        }


        public void OnEpisodeEnd(bool success)
        {
            if (!HasStages || episodeStage != currentStage) return; // replayed stages don't count

            results.Enqueue(success);
            if (results.Count > window) results.Dequeue();
            if (results.Count < window || currentStage >= stages.Count - 1) return;

            int wins = 0;
            foreach (bool r in results) if (r) wins++;

            if ((float)wins / window >= promoteAt)
            {
                currentStage++;
                results.Clear();
                Debug.Log($"[CURRICULUM] Promoted to stage {currentStage} ({stages[currentStage].name})");
            }
        }

        public float SuccessRate
        {
            get
            {
                if (results.Count == 0) return 0f;
                int w = 0; foreach (bool r in results) if (r) w++;
                return (float)w / results.Count;
            }
        }
    }
}