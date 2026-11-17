using Physics;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// While active, a jump that hits a wall is reflected off of it instead of stopping dead.
/// Attach this to the same GameObject as the player's Rigidbody / RigidbodyManager / JumpModule
/// (collision messages are only delivered to scripts on the Rigidbody's GameObject).
/// </summary>
[RequireComponent(typeof(RigidbodyManager))]
public class RicochetPowerup : BasePowerup
{
    #region Variables
    [Header("Wall Detection")]
    [Tooltip("Layers that count as ricochet-able walls.")]
    [SerializeField] private LayerMask wallLayers;

    [Tooltip("Surfaces whose normal has a |Y| larger than this are treated as floor/ceiling and ignored.")]
    [SerializeField, Range(0f, 1f)] private float maxSurfaceNormalY = 0.3f;

    [Header("Bounce Settings")]
    [Tooltip("Multiplier applied to the jump velocity after reflecting. 1 = no energy lost.")]
    [SerializeField] private float bounceMultiplier = 1f;

    [Tooltip("Minimum time between ricochets, prevents multiple triggers from one impact.")]
    [SerializeField] private float bounceCooldown = 0.1f;

    [Tooltip("Rotate the player (yaw only) to face the new bounce direction.")]
    [SerializeField] private bool faceBounceDirection = true;

    [Header("Events")]
    /// <summary>Invoked on each ricochet with the contact point (useful for VFX/SFX).</summary>
    public UnityEvent<Vector3> onRicochet;

    private RigidbodyManager _rb;
    private bool _active;
    private float _nextBounceTime;
    #endregion

    #region Functions
    private void Awake()
    {
        _rb = GetComponent<RigidbodyManager>();
        wallLayers = LayerMask.NameToLayer("Ground");
        maxSurfaceNormalY = 0.3f;
        bounceMultiplier = 1f;
        bounceCooldown = 0.1f;
        faceBounceDirection = true;
    }

    public override void ActivatePowerup()
    {
        _active = true;
    }

    public override void DeactivatePowerup()
    {
        _active = false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!_active) return;
        if (Time.time < _nextBounceTime) return;

        // Layer filter
        if ((wallLayers.value & (1 << collision.gameObject.layer)) == 0) return;

        // Only ricochet while a jump is actually in progress
        if (!_rb.HasForce("Jump")) return;

        // Combine all wall-like contacts into a single horizontal normal
        // (handles corners and ignores floors/ceilings).
        Vector3 normal = Vector3.zero;
        Vector3 contactPoint = transform.position;
        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);
            if (Mathf.Abs(contact.normal.y) > maxSurfaceNormalY) continue;

            normal += contact.normal;
            contactPoint = contact.point;
        }

        normal.y = 0f;
        if (normal.sqrMagnitude < 0.0001f) return;
        normal.Normalize();

        Force jump = _rb.GetForce("Jump");
        if (jump == null) return;

        // Make sure the jump is actually travelling into the wall
        Vector3 velocity = jump.ApplyVelocity;
        if (Vector3.Dot(velocity, normal) >= 0f) return;

        // Reflect the jump force itself. RigidbodyManager rebuilds the horizontal velocity
        // from its forces every FixedUpdate, so editing the force (rather than the Rigidbody's
        // velocity) is what actually makes the bounce stick. The force keeps its DecayRate,
        // so the bounce fades out the same way the original jump would have.
        Vector3 reflected = Vector3.Reflect(velocity, normal) * bounceMultiplier;
        jump.ApplyVelocity = reflected;

        if (faceBounceDirection)
        {
            Vector3 flat = new Vector3(reflected.x, 0f, reflected.z);
            if (flat.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
            }
        }

        _nextBounceTime = Time.time + bounceCooldown;
        onRicochet?.Invoke(contactPoint);
    }
    #endregion
}