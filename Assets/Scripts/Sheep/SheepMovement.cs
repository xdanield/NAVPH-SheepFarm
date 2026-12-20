using UnityEngine;
using System.Collections.Generic;

public class SheepMovement : MonoBehaviour
{
  [SerializeField] private float speed = 1f;
  [SerializeField] private float directionChangeInterval = 3f;
  [SerializeField] private float minIdleTime = 1f;
  [SerializeField] private float maxIdleTime = 3f;
  [SerializeField] private float collisionStunDuration = 0.5f;
  [SerializeField] private float fleeRange = 2f;
  [Tooltip("Speed multiplier when trotting to a treat.")]
  [SerializeField] private float walkToSpeedMultiplier = 1.6f;
  [Tooltip("Speed multiplier when an explosive sheep charges at zombies (zombies walk at about 1.5).")]
  [SerializeField] private float chargeSpeedMultiplier = 3f;

  [SerializeField] private float minSoundDelay = 5f;
  [SerializeField] private float maxSoundDelay = 60f;
  [SerializeField] private AudioClip[] sheepSounds;
  private float soundTimer;

  private Rigidbody2D rb;
  private SpriteRenderer spriteRenderer;
  private Animator animator;
  private Vector2 currentDirection;
  private AudioSource audioSource;
  private float directionChangeTimer;
  private float idleTimer;
  private bool isIdle;
  private float collisionStunTimer;
  private bool isFleeing;
  private Vector2? walkTarget;
  private bool standing;
  private bool charging;

  public bool IsFleeing => isFleeing;
  public bool IsCharging => charging;

  private const float SoundWindow = 1f;
  private const int MaxSoundsPerWindow = 4;
  private static readonly Queue<float> recentSounds = new Queue<float>();

  private static bool TryReserveSound(Queue<float> recent, int maxPerWindow)
  {
    float now = Time.time;
    while (recent.Count > 0 && now - recent.Peek() > SoundWindow || recent.Peek() > now)
    {
      recent.Dequeue();
    }
    if (recent.Count >= maxPerWindow) return false;
    recent.Enqueue(now);
    return true;
  }

  void OnEnable() => Location.Changed += OnLocationChanged;
  void OnDisable() => Location.Changed -= OnLocationChanged;

  private void OnLocationChanged(Location location)
  {
    if (location == null) return;
    if (location.DisplayName == "The Wilds")
    {
      audioSource.mute = true;
    }
    else
    {
      audioSource.mute = false;
    }
  }

  // WalkTo / StandFacing replace wandering until StopWalking (used by SheepFeeding). Fleeing always wins,
  // except over a charge (ExplosiveSheep), which also ignores WalkTo / StandFacing / StopWalking until StopCharging.

  /// <summary>Runs fast and fearless at a point (rigidbody position).</summary>
  public void ChargeAt(Vector2 point)
  {
    charging = true;
    walkTarget = point;
    standing = false;
    isIdle = false;
    collisionStunTimer = 0f;
  }

  public void StopCharging()
  {
    if (!charging) return;
    charging = false;
    StopWalking();
  }

  /// <summary>Walks straight to a point (rigidbody position).</summary>
  public void WalkTo(Vector2 point)
  {
    if (charging) return;
    walkTarget = point;
    standing = false;
    isIdle = false;
    collisionStunTimer = 0f;
  }

  /// <summary>Stands still, turned toward a point on the x axis (e.g. while eating).</summary>
  public void StandFacing(float worldX)
  {
    if (charging) return;
    walkTarget = null;
    standing = true;
    float dx = worldX - rb.position.x;
    if (dx != 0f)
    {
      currentDirection = new Vector2(Mathf.Sign(dx), 0f);
      FaceDirection();
    }
  }

  public void StopWalking()
  {
    if (charging) return;
    walkTarget = null;
    standing = false;
    collisionStunTimer = 0f;
    if (isFleeing) return;
    PickRandomDirection();
    directionChangeTimer = directionChangeInterval;
  }

  public void Bleat()
  {
    if (audioSource != null && audioSource.volume > 0f)
    {
      audioSource.PlayOneShot(sheepSounds[Random.Range(0, sheepSounds.Length)]);
    }
  }
  void Awake()
  {
    audioSource = GetComponent<AudioSource>();
  }

  void Start()
  {
    rb = GetComponent<Rigidbody2D>();
    spriteRenderer = GetComponent<SpriteRenderer>();
    animator = GetComponent<Animator>();

    float randomVolume = Random.Range(0.1f, 0.2f);
    bool mute = Random.value < 0.25f;

    audioSource.volume = mute ? 0f : randomVolume;

    PickRandomDirection();
    directionChangeTimer = directionChangeInterval;
    soundTimer = Random.Range(minSoundDelay, maxSoundDelay);
    OnLocationChanged(Location.Current);
  }

  void Update()
  {
    Vector2 fleeDirection = charging ? Vector2.zero : GetFleeDirection();
    isFleeing = fleeDirection != Vector2.zero;

    if (isFleeing)
    {
      Flee(fleeDirection);
    }
    else if (standing || walkTarget.HasValue)
    {
      UpdateWalkTo();
      return;
    }
    else if (collisionStunTimer > 0)
    {
      collisionStunTimer -= Time.deltaTime;
      if (collisionStunTimer <= 0)
      {
        PickRandomDirection();
      }
      return;
    }
    else if (isIdle)
    {
      idleTimer -= Time.deltaTime;
      if (idleTimer <= 0)
      {
        isIdle = false;
        PickRandomDirection();
        directionChangeTimer = directionChangeInterval;
      }
    }
    else
    {
      directionChangeTimer -= Time.deltaTime;
      if (directionChangeTimer <= 0)
      {
        if (Random.value < 0.3f)
        {
          StartIdle();
        }
        else
        {
          PickRandomDirection();
          directionChangeTimer = directionChangeInterval;
        }
      }
    }

    UpdateAnimation();
    soundTimer -= Time.deltaTime;
    if (soundTimer <= 0)
    {
      soundTimer = Random.Range(minSoundDelay, maxSoundDelay);
      if (!TryReserveSound(recentSounds, MaxSoundsPerWindow)) return;
      Bleat();
    }
  }

  private void UpdateWalkTo()
  {
    animator.SetBool("IsMoving", !standing);
    if (standing) return;

    Vector2 to = walkTarget.Value - rb.position;
    if (to.sqrMagnitude <= 0.0025f) return;
    currentDirection = to.normalized;
    // Small threshold, so the sheep doesn't flip back and forth when the spot is right above or below it.
    if (Mathf.Abs(to.x) > 0.05f) FaceDirection();
  }

  void FixedUpdate()
  {
    if (!isFleeing && standing)
    {
      rb.linearVelocity = Vector2.zero;
    }
    else if (!isFleeing && walkTarget.HasValue)
    {
      Vector2 to = walkTarget.Value - rb.position;
      // Slow down on the last bit so the sheep doesn't overshoot and jitter around the spot.
      rb.linearVelocity = to.magnitude < 0.05f
        ? Vector2.zero
        : Vector2.ClampMagnitude(to / Time.fixedDeltaTime, speed * (charging ? chargeSpeedMultiplier : walkToSpeedMultiplier));
    }
    else if (!isIdle && collisionStunTimer <= 0)
    {
      rb.linearVelocity = currentDirection * speed;
    }
    else
    {
      rb.linearVelocity = Vector2.zero;
    }
  }

  private void PickRandomDirection()
  {
    float angle = Random.Range(0f, 360f);
    currentDirection = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)).normalized;
    FaceDirection();
  }

  private void FaceDirection()
  {
    if (currentDirection.x != 0f)
    {
      spriteRenderer.flipX = currentDirection.x < 0f;
    }
  }

  private Vector2 GetFleeDirection()
  {
    Collider2D[] zombies = Physics2D.OverlapCircleAll(transform.position, fleeRange, LayerMask.GetMask("Enemy"));

    Vector2 away = Vector2.zero;
    float nearestDistance = float.MaxValue;
    foreach (Collider2D zombie in zombies)
    {
      Vector2 offset = transform.position - zombie.transform.position;
      if (offset.magnitude < nearestDistance)
      {
        away = offset;
        nearestDistance = offset.magnitude;
      }
    }
    return away.normalized;
  }

  private void Flee(Vector2 direction)
  {
    walkTarget = null;
    standing = false;
    isIdle = false;
    collisionStunTimer = 0f;
    directionChangeTimer = directionChangeInterval;
    currentDirection = direction;
    FaceDirection();
  }

  private void StartIdle()
  {
    isIdle = true;
    idleTimer = Random.Range(minIdleTime, maxIdleTime);
  }

  private void UpdateAnimation()
  {
    bool isMoving = !isIdle && collisionStunTimer <= 0;
    animator.SetBool("IsMoving", isMoving);
  }

  private void OnCollisionEnter2D(Collision2D collision)
  {
    if (collision.gameObject.CompareTag("PenFence") || collision.gameObject.layer == LayerMask.NameToLayer("PenFence"))
    {
      collisionStunTimer = collisionStunDuration;
      rb.linearVelocity = Vector2.zero;
    }
  }
}