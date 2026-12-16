using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Explosive Treat: the sheep charges at the nearest zombie it can reach and blows up on contact,
/// killing every zombie around it. The sheep is lost in the blast.
/// It only charges along a free path, so inside an intact pen it waits until a wall is broken (GDD).
/// The buff itself lives on SheepBuffs and stays until the sheep detonates.
/// </summary>
[RequireComponent(typeof(SheepMovement), typeof(SheepBuffs))]
public class ExplosiveSheep : MonoBehaviour
{
    [Tooltip("How far the sheep spots zombies.")]
    [SerializeField, Min(1f)] private float sightRange = 7f;
    [Tooltip("A zombie this close sets it off.")]
    [SerializeField, Min(0.1f)] private float contactRadius = 0.55f;
    [SerializeField, Min(0.5f)] private float blastRadius = 2f;
    [Tooltip("High enough to kill any zombie (zombie sheep included) in one blast.")]
    [SerializeField, Min(1)] private int blastDamage = 1000;
    [Tooltip("Short delay between contact and the blast, so the player sees it coming.")]
    [SerializeField, Min(0f)] private float fuseTime = 0.35f;
    [SerializeField, Min(0.05f)] private float lookInterval = 0.25f;
    [Tooltip("Color of the wool bits flying out of the blast.")]
    [SerializeField] private Color woolColor = new Color(0.95f, 0.95f, 0.92f);

    private static readonly List<RaycastHit2D> pathHits = new List<RaycastHit2D>();
    private static readonly List<Collider2D> nearby = new List<Collider2D>();

    private SheepMovement movement;
    private SheepBuffs buffs;
    private Rigidbody2D rb;
    private Collider2D body;
    private SpriteRenderer sprite;
    private int enemyMask;
    private ContactFilter2D enemyBodies;

    private Collider2D target;
    private float lookTimer;
    private float fuse = -1f;

    private bool Armed => buffs.Has(SheepBuff.Explosive);
    public bool IsLit => fuse >= 0f;

    // The sprite pivot sits below the sheep, so gameplay position comes from the body collider instead.
    private Vector2 Center => body != null ? (Vector2)body.bounds.center : (Vector2)transform.position;

    void Awake()
    {
        movement = GetComponent<SheepMovement>();
        buffs = GetComponent<SheepBuffs>();
        rb = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        foreach (var col in GetComponents<Collider2D>())
            if (!col.isTrigger) { body = col; break; }
        enemyMask = LayerMask.GetMask("Enemy");
        // Zombies also carry a trigger collider; only their bodies count as touching or as a crowd.
        enemyBodies = new ContactFilter2D { useTriggers = false };
        enemyBodies.SetLayerMask(enemyMask);
    }

    void Update()
    {
        if (IsLit)
        {
            BurnFuse();
            return;
        }

        // Disabled movement means the sheep was bitten before it got the buff.
        if (!Armed || !movement.enabled)
        {
            StopCharge();
            return;
        }

        Physics2D.OverlapCircle(Center, contactRadius, enemyBodies, nearby);
        foreach (var touching in nearby)
        {
            if (!PathIsClear(Center, touching.bounds.center)) continue;
            Ignite();
            return;
        }

        lookTimer -= Time.deltaTime;
        if (lookTimer <= 0f)
        {
            lookTimer = lookInterval;
            target = FindTarget();
        }

        if (target == null)
        {
            StopCharge();
            return;
        }

        Vector2 pivotOffset = (Vector2)transform.position - Center;
        movement.ChargeAt((Vector2)target.bounds.center + pivotOffset);
    }

    /// <summary>Lights the fuse. Returns false when the sheep isn't explosive.</summary>
    public bool Ignite()
    {
        if (IsLit) return true;
        if (!Armed) return false;

        fuse = 0f;
        target = null;
        movement.StopCharging();
        movement.Bleat();
        movement.enabled = false;
        rb.linearVelocity = Vector2.zero;
        if (TryGetComponent(out Animator animator)) animator.SetBool("IsMoving", false);
        return true;
    }

    private void BurnFuse()
    {
        fuse += Time.deltaTime;
        buffs.SetFuse(fuseTime > 0f ? Mathf.Clamp01(fuse / fuseTime) : 1f);
        if (fuse >= fuseTime) Explode();
    }

    private void Explode()
    {
        Vector2 at = Center;

        // A zombie can have more than one collider; hit each one once.
        var damaged = new HashSet<Health>();
        foreach (var col in Physics2D.OverlapCircleAll(at, blastRadius, enemyMask))
        {
            var health = col.GetComponentInParent<Health>();
            if (health != null && damaged.Add(health)) health.TakeDamage(blastDamage);
        }

        ExplosionFx.Play(at, blastRadius, sprite, woolColor);

        // Untag first: the flock is counted by tag and Destroy only happens at the end of the frame.
        gameObject.tag = "Untagged";
        var tracker = FindFirstObjectByType<BittenSheepTracker>();
        if (tracker != null) tracker.RegisterExplodedSheep();
        Destroy(gameObject);
    }

    private void StopCharge()
    {
        target = null;
        movement.StopCharging();
    }

    // Heads for the thickest crowd the blast would catch; among equal crowds, the nearest one.
    private Collider2D FindTarget()
    {
        Vector2 from = Center;
        Physics2D.OverlapCircle(from, sightRange, enemyBodies, nearby);
        var seen = nearby.ToArray();
        Collider2D best = null;
        int bestCrowd = 0;
        float bestDistance = float.MaxValue;
        foreach (var col in seen)
        {
            Vector2 at = col.bounds.center;
            int crowd = 0;
            foreach (var other in seen)
                if (((Vector2)other.bounds.center - at).sqrMagnitude <= blastRadius * blastRadius) crowd++;

            float d = (at - from).sqrMagnitude;
            bool better = crowd > bestCrowd || (crowd == bestCrowd && d < bestDistance);
            if (better && PathIsClear(from, at))
            {
                best = col;
                bestCrowd = crowd;
                bestDistance = d;
            }
        }
        return best;
    }

    // Pen walls, fences and trees block the way; moving bodies (zombies, other sheep, the player) don't.
    private bool PathIsClear(Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        if (delta.sqrMagnitude < 0.0001f) return true;

        var filter = new ContactFilter2D { useTriggers = false };
        Physics2D.CircleCast(from, 0.15f, delta.normalized, filter, pathHits, delta.magnitude);
        foreach (var hit in pathHits)
        {
            if (hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.rigidbody != null && hit.rigidbody.bodyType == RigidbodyType2D.Dynamic) continue;
            return false;
        }
        return true;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(Center, sightRange);
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(Center, blastRadius);
    }
}
