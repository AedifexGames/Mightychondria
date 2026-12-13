using UnityEngine;
using Physics;
using AI.Controller;

namespace AI.Observation.Entity_Tracking
{
    public class BigCharacter : MultitonBehavior<BigCharacter>
    {
        [SerializeField] private string killForceName = "Jump";
        // Components are grabbed when first used, MultitonBehavior.Awake is private so no Awake here
        private DeathManager deathManager;
        private Rigidbody rb;
        private RigidbodyManager rigidbodyManager;
        private CollectableManager collectableManager;

        public DeathManager Death { get { if (deathManager == null) deathManager = GetComponent<DeathManager>(); return deathManager; } }
        public Rigidbody Body { get { if (rb == null) rb = GetComponent<Rigidbody>(); return rb; } }
        public RigidbodyManager Forces { get { if (rigidbodyManager == null) rigidbodyManager = GetComponent<RigidbodyManager>(); return rigidbodyManager; } }
        public CollectableManager Collector { get { if (collectableManager == null) collectableManager = GetComponent<CollectableManager>(); return collectableManager; } }

        public bool IsAlive => gameObject.activeInHierarchy && (Death == null || !Death.IsDead);

        public void OnEnable()
        {
            if (Death == null) return;
            Death.isAttacking = IsAttacking;
            Death.OnDied += ReportDeath;
        }
        
        private void OnDisable()
        {
            if (Death != null) Death.OnDied -= ReportDeath;
        }

        private bool IsAttacking()
        {
            return Forces != null && Forces.HasForce(killForceName);
        }

        private void ReportDeath(DeathManager victim, DeathManager killer)
        {
            if (TrainingHost.Instance == null || TrainingHost.Instance.TrainingMode || victim.cellId < 0) return;
            int killerID = (killer != null && killer.cellId >= 0) ? killer.cellId : victim.cellId;
            TrainingHost.Instance.OnPlayerKilled(victim.cellId, killerID);
        }

        public static int GetLiveCount()
        {
            int count = 0;
            foreach (BigCharacter instance in instances)
            {
                if (instance.IsAlive) {count++;}
            }
            return count;
        }

        public static BigCharacter FromCollider(Collider collider)
        {
            if (collider == null) return null;
            return collider.GetComponentInParent<BigCharacter>();
        }
    }
}