using UnityEngine;
using System.Collections.Generic;

public class ZombieAI : MonoBehaviour
{
    private enum State { WalkRight, ChasePlayer, AttackObstacle, ChaseSheep, HoldSheep }

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1.5f;
    [SerializeField] private float laneSteering = 0.5f;

    [Header("Player")]
    [SerializeField] private float aggroRange = 2f;
    [SerializeField] private float giveUpRange = 3.5f;
    [SerializeField] private float stopDistance = 0.6f;

    [Header("Sheep")]
    [SerializeField] public bool zombieSheep = false;
    [SerializeField] private float sheepSightRange = 5f;
    [SerializeField] private float grabRange = 1f;
    [SerializeField] private LayerMask sheepLayers;

    [Header("Obstacles")]
    [SerializeField] private float blockCheckDistance = 0.6f;
    [SerializeField] private float blockCheckRadius = 0.25f;
    [SerializeField] private float feetHeight = 0.15f;
    [SerializeField] private LayerMask obstacleLayers;

    [Header("Crowd")]
    [SerializeField] private float separationRadius = 0.8f;
    [SerializeField] private float separationStrength = 1f;
    [SerializeField] private LayerMask zombieLayers;
    [SerializeField] private float speedVariation = 0.1f;
    [SerializeField] private float laneOffsetRange = 0.3f;

    private Animator animator;
    private State state = State.WalkRight;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private ZombieAttack attack;
    private Transform player;
    private LaneLayout laneLayout;
    private Vector2 moveDirection;
    private Health currentObstacle;
    private GrabbableSheep heldSheep;
    private Vector2 separation;
    private float laneOffset;
    private Collider2D bodyCollider;
    private readonly RaycastHit2D[] wallHits = new RaycastHit2D[8];
    private float sideStep = 1f;
    private bool sliding;
    private float slideStartX;
    private Vector2 lastPosition;
    private float stuckTimer;
    private float bigStepTimer;
    private AudioSource audioSource;

    [Header("Audio")]
    [SerializeField] private AudioClip[] groanClips;
    [SerializeField] private AudioClip[] hitClips;
    [SerializeField] private float groanVolume = 1f;
    [SerializeField] private float hitVolume = 0.4f;
    private float groanTimer;
    private float minGroanDelay = 5f;
    private float maxGroanDelay = 25f;
    private Health health;

    private const float HitSoundChance = 0.4f;
    private const int MaxHitSoundsAtOnce = 3;
    private static readonly List<float> hitSoundEndTimes = new List<float>();

    private static bool TryReserveHitSound(AudioClip clip)
    {
        float now = Time.time;
        hitSoundEndTimes.RemoveAll(end => end <= now || end > now + 10f);

        if (hitSoundEndTimes.Count >= MaxHitSoundsAtOnce) return false;
        hitSoundEndTimes.Add(now + clip.length);
        return true;
    }

    private static float nextGroanAllowed;
    private static int zombieCount;

    private static bool TryReserveGroan()
    {
        float now = Time.time;
        if (nextGroanAllowed > now + 6f) nextGroanAllowed = 0f;
        if (now < nextGroanAllowed) return false;

        float gap = Mathf.Lerp(3f, 1.5f, zombieCount / 30f);
        nextGroanAllowed = now + gap * Random.Range(0.8f, 1.4f);
        return true;
    }

    public bool IsFree => !zombieSheep && isActiveAndEnabled && !HasSheep;

    private bool IsCarrying => heldSheep != null && heldSheep.IsCarried;
    public bool HasSheep => heldSheep != null;

    private float trappedTime;
    private float knockbackTime;
    private Vector2 knockbackVelocity;

    public void KnockBack(Vector2 velocity, float seconds)
    {
        knockbackVelocity = velocity;
        knockbackTime = seconds;
    }

    /// <summary>Pins the zombie to the spot. False if it cannot be caught right now.</summary>
    public bool TryTrap(float seconds)
    {
        // The rear carrier only follows the front one, pinning it would tear the pair apart.
        if (trappedTime > 0f || (IsCarrying && heldSheep.FrontHolder != this)) return false;
        trappedTime = seconds;
        return true;
    }

    public void Hold(GrabbableSheep sheep)
    {
        heldSheep = sheep;
    }

    public void LetGo()
    {
        heldSheep = null;
        spriteRenderer.enabled = true;
    }

    public void Hide()
    {
        spriteRenderer.enabled = false;
    }

    void Awake() { health = GetComponent<Health>(); }
    void OnEnable()
    {
        health.Damaged += OnDamaged;
        health.Died += OnDied;
        zombieCount++;
    }

    [SerializeField] private AudioClip deathClip;
    private float deathVolume = 0.6f;

    private void OnDied()
    {
        ZombieCorpse.Spawn(spriteRenderer);
        if (deathClip != null)
        {
            AudioSource.PlayClipAtPoint(deathClip, transform.position, deathVolume);
        }
    }

    private void OnDamaged(int currentHealth)
    {
        if (!health.LastDamageFromPlayer && Random.value > HitSoundChance) return;
        AudioClip clip = hitClips[Random.Range(0, hitClips.Length)];
        if (!health.LastDamageFromPlayer && !TryReserveHitSound(clip)) return;
        audioSource.pitch = Random.Range(0.9f, 1.1f);
        audioSource.PlayOneShot(clip, hitVolume);
    }

    void Start()
    {
        if (zombieSheep) transform.position += Vector3.forward * GrabbableSheep.SpriteFeetHeight;
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        attack = GetComponent<ZombieAttack>();
        bodyCollider = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
        audioSource = gameObject.GetComponent<AudioSource>();

        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null) player = playerObject.transform;

        laneLayout = FindFirstObjectByType<LaneLayout>();

        moveSpeed *= Random.Range(1f - speedVariation, 1f + speedVariation);
        laneOffset = Random.Range(-laneOffsetRange, laneOffsetRange);
        groanTimer = Random.Range(minGroanDelay, maxGroanDelay);
    }

    void Update()
    {
        if (trappedTime > 0f)
        {
            trappedTime -= Time.deltaTime;
            UpdateAnimation();
            UpdateGroanSound();
            return;
        }

        if (transform.position.x >= laneLayout.RightEdgeX)
        {
            Destroy(gameObject);
            return;
        }

        Think();
        separation = GetSeparation();

        if (state == State.AttackObstacle)
        {
            attack.Attack(currentObstacle);
        }

        if (IsCarrying)
        {
            spriteRenderer.flipX = true;
        }
        else if (moveDirection.x != 0f)
        {
            spriteRenderer.flipX = moveDirection.x < 0f;
        }
        UpdateAnimation();
        UpdateGroanSound();
    }

    private void UpdateGroanSound()
    {
        groanTimer -= Time.deltaTime;
        if (groanTimer > 0f || groanClips.Length == 0) return;

        groanTimer = Random.Range(minGroanDelay, maxGroanDelay);
        if (!TryReserveGroan()) return;

        AudioClip clip = groanClips[Random.Range(0, groanClips.Length)];
        audioSource.pitch = Random.Range(0.9f, 1.1f);
        audioSource.PlayOneShot(clip, groanVolume);
    }


    void FixedUpdate()
    {
        if (trappedTime > 0f)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (knockbackTime > 0f)
        {
            knockbackTime -= Time.fixedDeltaTime;
            rb.linearVelocity = knockbackVelocity;
            return;
        }

        if (IsCarrying && heldSheep.FrontHolder != this)
        {
            rb.linearVelocity = (heldSheep.FrontHolder.transform.position + Vector3.right - transform.position) * 5f;
            return;
        }

        bool standStill = state == State.AttackObstacle || moveDirection == Vector2.zero;
        float speed = IsCarrying ? moveSpeed * 0.5f : moveSpeed;
        Vector2 velocity = standStill ? Vector2.zero : moveDirection * speed;

        Vector2 push = separation * separationStrength;
        if (StaysInLane())
        {
            push.y = 0f;
        }
        velocity += push;

        rb.linearVelocity = velocity;
    }

    void OnDisable()
    {
        if (heldSheep != null)
        {
            heldSheep.Release(this);
            heldSheep = null;
        }
        health.Damaged -= OnDamaged;
        health.Died -= OnDied;
        zombieCount--;
    }

    private void Think()
    {
        // 1. Holding a sheep? Take it away.
        if (heldSheep != null)
        {
            state = State.HoldSheep;
            moveDirection = GetCarryDirection();
            if (IsCarrying) moveDirection = WalkAround(moveDirection, Vector2.left);
        }
        // 2. Player close?
        else if (PlayerIsClose())
        {
            state = State.ChasePlayer;
            moveDirection = GetChasePlayerDirection();
        }
        else
        {
            // 3. Sheep in sight?
            GrabbableSheep sheep = FindNearestSheep();
            if (sheep != null)
            {
                if (TryGrabSheep(sheep))
                {
                    state = State.HoldSheep;
                    moveDirection = Vector2.zero;
                    return;
                }

                state = State.ChaseSheep;
                moveDirection = ((Vector2)sheep.transform.position - (Vector2)transform.position).normalized;
            }
            else
            {
                // 4. Otherwise walk right.
                state = State.WalkRight;
                moveDirection = WalkAround(GetLaneDirection(1f), Vector2.right);
            }
        }

        // Something with HP in the way? Attack it instead of moving.
        if (moveDirection == Vector2.zero) return;

        Health blocker = FindBlocker(moveDirection);
        if (blocker != null)
        {
            state = State.AttackObstacle;
            currentObstacle = blocker;
            ResetStuckCheck();
        }
    }

    private bool StaysInLane()
    {
        return state == State.WalkRight || state == State.AttackObstacle;
    }

    private Vector2 WalkAround(Vector2 direction, Vector2 forward)
    {
        bool blocked = IsWallAhead(forward);
        if (blocked)
        {
            if (!sliding) ResetStuckCheck();
            sliding = true;
            slideStartX = transform.position.x;
        }

        if (!sliding) return direction;

        CheckIfStuck();

        if (!blocked && bigStepTimer <= 0f)
        {
            sliding = (transform.position.x - slideStartX) * forward.x < 1.5f;
            return forward;
        }

        Vector2 side = GetSideStep();
        if (side == Vector2.zero) return forward;
        return bigStepTimer > 0f ? side : (forward + side).normalized;
    }

    private void CheckIfStuck()
    {
        bigStepTimer -= Time.deltaTime;
        stuckTimer += Time.deltaTime;
        if (stuckTimer < 0.5f) return;

        if (Vector2.Distance(transform.position, lastPosition) < 0.15f)
        {
            sideStep = -sideStep;
            bigStepTimer = IsCarrying ? 3f : 1.5f;
        }
        ResetStuckCheck();
    }

    private Vector2 GetSideStep()
    {
        if (laneLayout != null)
        {
            if (transform.position.y <= laneLayout.GetLaneY(0)) sideStep = 1f;
            else if (transform.position.y >= laneLayout.GetLaneY(laneLayout.Lanes - 1)) sideStep = -1f;
        }

        if (!IsWallAhead(Vector2.up * sideStep)) return Vector2.up * sideStep;

        sideStep = -sideStep;
        return IsWallAhead(Vector2.up * sideStep) ? Vector2.zero : Vector2.up * sideStep;
    }

    private void ResetStuckCheck()
    {
        lastPosition = transform.position;
        stuckTimer = 0f;
    }

    private bool IsWallAhead(Vector2 direction)
    {
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        int count = bodyCollider.Cast(direction, filter, wallHits, 0.2f);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = wallHits[i].collider;
            if (Vector2.Dot(wallHits[i].normal, direction) > -0.1f) continue;
            if (hit.GetComponentInParent<Health>() != null) continue;
            if (hit.attachedRigidbody != null && hit.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic) continue;
            return true;
        }
        return false;
    }

    private GrabbableSheep FindNearestSheep()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, sheepSightRange, sheepLayers);

        GrabbableSheep nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (Collider2D hit in hits)
        {
            GrabbableSheep sheep = hit.GetComponentInParent<GrabbableSheep>();
            if (sheep == null || sheep.IsBitten) continue;

            float distance = Vector2.Distance(transform.position, sheep.transform.position);
            if (distance < nearestDistance)
            {
                nearest = sheep;
                nearestDistance = distance;
            }
        }
        return nearest;
    }

    private bool TryGrabSheep(GrabbableSheep sheep)
    {
        float distance = Vector2.Distance(transform.position, sheep.transform.position);
        if (distance > grabRange) return false;
        if (!sheep.TryGrab(this)) return false;

        heldSheep = sheep;
        return true;
    }

    private bool PlayerIsClose()
    {
        if (player == null) return false;

        float distance = Vector2.Distance(transform.position, player.position);
        float limit = state == State.ChasePlayer ? giveUpRange : aggroRange;
        return distance <= limit;
    }

    private Vector2 GetChasePlayerDirection()
    {
        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;
        if (toPlayer.magnitude <= stopDistance) return Vector2.zero;
        return toPlayer.normalized;
    }

    // forward: 1 = walk right (to the pen), -1 = walk left (back to the forest)
    private Vector2 GetLaneDirection(float forward)
    {
        if (laneLayout == null) return new Vector2(forward, 0f);

        float y = transform.position.y;
        float targetY = laneLayout.NearestLaneY(y) + laneOffset;
        float vertical = Mathf.Clamp(targetY - y, -1f, 1f) * laneSteering;
        return new Vector2(forward, vertical).normalized;
    }

    private Vector2 GetCarryDirection()
    {
        if (heldSheep.IsCarried)
        {
            if (laneLayout != null && transform.position.x <= laneLayout.GetSpawnPosition(0).x)
            {
                heldSheep.TakeAway();
            }
            return GetLaneDirection(-1f);
        }

        Vector2 toSheep = (Vector2)heldSheep.transform.position - (Vector2)transform.position;
        if (toSheep.magnitude <= 0.6f) return Vector2.zero;
        return toSheep.normalized;
    }

    private Health FindBlocker(Vector2 direction)
    {
        Collider2D hit = Physics2D.OverlapCircle(GetBlockCheckPoint(direction), blockCheckRadius, obstacleLayers);
        if (hit == null) return null;

        Health health = hit.GetComponentInParent<Health>();
        if (health == null || health.IsDead) return null;
        return health;
    }

    private Vector2 GetSeparation()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, separationRadius, zombieLayers);

        Vector2 push = Vector2.zero;
        foreach (Collider2D hit in hits)
        {
            if (hit.attachedRigidbody == rb) continue;

            Vector2 away = rb.position - hit.attachedRigidbody.position;
            float distance = away.magnitude;
            if (distance < 0.01f)
            {
                away = Random.insideUnitCircle;
                distance = 0.01f;
            }

            push += away.normalized * (1f - distance / separationRadius);
        }

        return Vector2.ClampMagnitude(push, 1f);
    }

    private Vector2 GetBlockCheckPoint(Vector2 direction)
    {
        Vector2 feet = (Vector2)transform.position + Vector2.up * feetHeight;
        return feet + direction * blockCheckDistance;
    }

    void OnDrawGizmosSelected()
    {
        Vector2 direction = Application.isPlaying ? moveDirection : Vector2.right;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(GetBlockCheckPoint(direction), blockCheckRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, aggroRange);
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, giveUpRange);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, sheepSightRange);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, separationRadius);
    }

    private void UpdateAnimation()
    {
        bool isMoving = rb.linearVelocity.magnitude > 0.01f;
        animator.SetBool("IsMoving", isMoving);
    }
}