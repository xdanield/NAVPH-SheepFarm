using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Trigger Treat: for one night the sheep wears shades, and whenever a zombie comes within range it stands up
/// on its hind legs and shoots. While standing it holds its ground (no fleeing, no wandering); once the zombies
/// are gone it drops back on all fours. Bullets fly over fences. The buff lives on SheepBuffs and ends in the morning.
/// </summary>
[RequireComponent(typeof(SheepMovement), typeof(SheepBuffs))]
public class CoolSheep : MonoBehaviour
{
    [Tooltip("How far the sheep shoots.")]
    [SerializeField, Min(1f)] private float range = 5f;
    [SerializeField, Min(0.1f)] private float fireInterval = 0.7f;
    [Tooltip("Damage per bullet. A zombie has 100 HP, a zombie sheep 200.")]
    [SerializeField, Min(1)] private int damage = 20;
    [SerializeField, Min(1f)] private float bulletSpeed = 12f;
    [Tooltip("Pause between standing up and the first shot.")]
    [SerializeField, Min(0f)] private float drawTime = 0.3f;
    [Tooltip("How long the sheep keeps standing after the last zombie leaves its range.")]
    [SerializeField, Min(0f)] private float standDownDelay = 1.5f;
    [SerializeField, Min(0.05f)] private float lookInterval = 0.2f;
    [SerializeField] private Color muzzleColor = new Color(1f, 0.85f, 0.4f);

    const float PixelSize = 1f / 16f;

    // Standing pose, facing right: shades, pistol in the front hooves. The pivot column sits under the body's middle.
    static readonly string[] StandingRows =
    {
        "......aaa...........",
        ".....acca...........",
        "...aaacccaaaa.......",
        "..abbaddddddda......",
        "..abddddddddddaa....",
        "...ahhhhhhhhhhhha...",
        "...adhwhhhdhwhhha...",
        "...addhhhddhhhhda...",
        "...addddddddddddia..",
        "....adddddddddiia...",
        "....aaadddddaaa.....",
        "..aacceaaaaaecaa....",
        ".acceccccecccca.....",
        ".accccceccccccaaaaaa",
        ".acceccccccaaammmmma",
        ".accccecccccaaggggga",
        ".accecccccccaggaaaaa",
        ".acccccecccaagga....",
        ".acceccccccccaaa....",
        ".acccceccecca.......",
        "..acceccccca........",
        "..aeeeeeeeea........",
        "...aaeaaeaa.........",
        "....aa..aa..........",
        "....aa..aa..........",
    };
    const int PivotColumn = 7;
    // In pixels from the bottom-left of StandingRows.
    static readonly Vector2 MuzzlePixel = new Vector2(20f, 10f);
    static readonly Vector2 EjectPixel = new Vector2(16f, 11.5f);
    static readonly Vector2 GlintPixel = new Vector2(6.5f, 18.5f);

    private static readonly List<Collider2D> nearby = new List<Collider2D>();
    private static Sprite standingSprite;

    private SheepMovement movement;
    private SheepBuffs buffs;
    private GrabbableSheep grabbable;
    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer sprite;
    private Collider2D body;
    private ContactFilter2D enemyBodies;

    private bool standing;
    private Health target;
    private SpriteRenderer targetSprite;
    private float lookTimer, fireTimer, calmTimer;

    public bool IsStanding => standing;

    private bool FacingLeft => sprite.flipX;
    private float GroundY => buffs.RestBounds.min.y;

    // The sprite pivot sits below the sheep, so gameplay position comes from the body collider instead.
    private Vector2 Center => body != null ? (Vector2)body.bounds.center : (Vector2)transform.position;

    void Awake()
    {
        movement = GetComponent<SheepMovement>();
        buffs = GetComponent<SheepBuffs>();
        grabbable = GetComponent<GrabbableSheep>();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
        foreach (var col in GetComponents<Collider2D>())
            if (!col.isTrigger) { body = col; break; }

        // Zombies also carry a trigger collider; one body per zombie is enough.
        enemyBodies = new ContactFilter2D { useTriggers = false };
        enemyBodies.SetLayerMask(LayerMask.GetMask("Enemy"));
    }

    void Update()
    {
        bool bitten = grabbable != null && grabbable.IsBitten;
        if (!buffs.Has(SheepBuff.Cool) || bitten)
        {
            if (standing) SitDown();
            return;
        }

        lookTimer -= Time.deltaTime;
        if (lookTimer <= 0f)
        {
            lookTimer = lookInterval;
            FindTarget();
        }

        bool hasTarget = target != null && !target.IsDead && targetSprite != null && targetSprite.enabled;
        if (hasTarget)
        {
            calmTimer = standDownDelay;
            if (!standing) StandUp();
            sprite.flipX = targetSprite.bounds.center.x < Center.x;

            fireTimer -= Time.deltaTime;
            if (fireTimer <= 0f) Fire();
            return;
        }

        target = null;
        if (!standing) return;
        calmTimer -= Time.deltaTime;
        if (calmTimer <= 0f) SitDown();
    }

    void OnDisable()
    {
        if (standing) SitDown();
    }

    private void FindTarget()
    {
        Vector2 from = Center;
        Physics2D.OverlapCircle(from, range, enemyBodies, nearby);

        Health best = null;
        SpriteRenderer bestSprite = null;
        float bestDistance = float.MaxValue;
        foreach (var col in nearby)
        {
            // Zombies carrying a sheep off are hidden; leave them be.
            var sr = col.GetComponentInParent<SpriteRenderer>();
            var health = col.GetComponentInParent<Health>();
            if (sr == null || !sr.enabled || health == null || health.IsDead) continue;

            float d = ((Vector2)col.bounds.center - from).sqrMagnitude;
            if (d < bestDistance)
            {
                best = health;
                bestSprite = sr;
                bestDistance = d;
            }
        }
        target = best;
        targetSprite = bestSprite;
    }

    private void StandUp()
    {
        standing = true;
        buffs.StandingUp = true;
        movement.enabled = false;
        rb.linearVelocity = Vector2.zero;
        if (animator != null) animator.enabled = false;
        sprite.sprite = StandingSprite(GroundY);
        fireTimer = drawTime;
        PixelFx.Spawn(PixelFx.Sparkle, PixelToWorld(GlintPixel), Vector2.zero, Color.white, 0.4f, sprite);
    }

    private void SitDown()
    {
        standing = false;
        buffs.StandingUp = false;
        target = null;
        targetSprite = null;

        // A bite has already taken over the sprite, the animator and the movement.
        if (grabbable != null && grabbable.IsBitten) return;
        if (animator != null) animator.enabled = true;
        movement.enabled = true;
    }

    private void Fire()
    {
        fireTimer = fireInterval;
        Vector3 muzzle = PixelToWorld(MuzzlePixel);
        SheepBullet.Fire(muzzle, target, targetSprite, bulletSpeed, damage, sprite);

        float forward = FacingLeft ? -1f : 1f;
        for (int i = 0; i < 3; i++)
        {
            var velocity = new Vector2(forward * Random.Range(1f, 2f), Random.Range(-0.5f, 0.5f));
            PixelFx.Spawn(PixelFx.Dot, muzzle, velocity, muzzleColor, 0.12f, sprite);
        }

        var casing = new Vector2(-forward * Random.Range(0.6f, 1f), Random.Range(1.2f, 1.8f));
        PixelFx.Spawn(PixelFx.Dot, PixelToWorld(EjectPixel), casing, PixelFx.Gold, 0.5f, sprite, gravity: 6f);
    }

    private Vector3 PixelToWorld(Vector2 pixel)
    {
        float x = (pixel.x - PivotColumn) * PixelSize;
        var local = new Vector3(FacingLeft ? -x : x, GroundY + pixel.y * PixelSize, 0f);
        return transform.TransformPoint(local);
    }

    // Shared by all sheep; the feet line up with the bottom of the four-legged sprite.
    private static Sprite StandingSprite(float groundY)
    {
        if (standingSprite != null) return standingSprite;
        int w = StandingRows[0].Length;
        int h = StandingRows.Length;
        var pivot = new Vector2((float)PivotColumn / w, -groundY / (h * PixelSize));
        standingSprite = PixelFx.Paint(StandingRows, StandingColor, pivot);
        return standingSprite;
    }

    private static Color StandingColor(char c) => c switch
    {
        'a' => new Color32(0x1e, 0x1d, 0x39, 0xff),   // outline
        'b' => new Color32(0x5b, 0x5a, 0x60, 0xff),   // ear
        'c' => new Color32(0xff, 0xff, 0xff, 0xff),   // wool
        'e' => new Color32(0xeb, 0xed, 0xe9, 0xff),   // wool shade
        'd' => new Color32(0x8a, 0x87, 0x94, 0xff),   // face
        'i' => new Color32(0x4a, 0x4f, 0x66, 0xff),   // nose
        'h' => new Color32(0x11, 0x10, 0x18, 0xff),   // shades
        'w' => new Color32(0xff, 0xff, 0xff, 0xff),   // shades glint
        'g' => new Color32(0x3a, 0x3a, 0x44, 0xff),   // pistol
        'm' => new Color32(0x7a, 0x7a, 0x86, 0xff),   // pistol highlight
        _ => Color.magenta,
    };

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(Center, range);
    }
}
