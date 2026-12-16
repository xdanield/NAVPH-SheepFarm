using UnityEngine;

/// <summary>
/// The sheep notices a thrown treat nearby (SheepTreat), claims it, trots over and eats it,
/// then gets the treat's buff (SheepBuffs). Running from zombies or being bitten interrupts it.
/// </summary>
[RequireComponent(typeof(SheepMovement), typeof(SheepBuffs))]
public class SheepFeeding : MonoBehaviour
{
    [Tooltip("How far the sheep notices treats.")]
    [SerializeField, Min(0.5f)] private float noticeRadius = 4f;
    [SerializeField, Min(0.1f)] private float lookInterval = 0.4f;
    [SerializeField, Min(0.1f)] private float eatTime = 1.2f;
    [Tooltip("Gives up when the treat can't be reached (behind a fence...).")]
    [SerializeField, Min(1f)] private float giveUpAfter = 6f;
    [Tooltip("How far from the treat the sheep stands, so its head ends up above it.")]
    [SerializeField] private float headReach = 0.55f;

    private enum State { Free, Walking, Eating }

    private SheepMovement movement;
    private SheepBuffs buffs;
    private Collider2D body;

    private State state;
    private SheepTreat treat;
    private float stateTime;
    private float lookTimer;
    private float ignoreTreatsUntil;

    // The sprite pivot sits below the sheep, so gameplay position comes from the body collider instead.
    private Vector2 Feet => body != null ? (Vector2)body.bounds.center : (Vector2)transform.position;

    void Awake()
    {
        movement = GetComponent<SheepMovement>();
        buffs = GetComponent<SheepBuffs>();
        foreach (var col in GetComponents<Collider2D>())
            if (!col.isTrigger) { body = col; break; }
        lookTimer = Random.Range(0f, lookInterval);   // spread the flock's checks over frames
    }

    void OnDisable()
    {
        if (state != State.Free) Stop(false);
    }

    // A bitten sheep has its movement switched off (GrabbableSheep), so this covers being bitten and carried too.
    private bool CanFeed => movement.enabled && !movement.IsFleeing && !movement.IsCharging;

    void Update()
    {
        switch (state)
        {
            case State.Free: LookForTreat(); break;
            case State.Walking: Walk(); break;
            case State.Eating: Eat(); break;
        }
    }

    private void LookForTreat()
    {
        lookTimer -= Time.deltaTime;
        if (lookTimer > 0f) return;
        lookTimer = lookInterval;
        if (Time.time < ignoreTreatsUntil || !CanFeed) return;

        SheepTreat best = null;
        float bestDistance = noticeRadius * noticeRadius;
        foreach (var t in SheepTreat.All)
        {
            if (!t.IsFree || !buffs.Accepts(t.Food.Buff)) continue;
            float d = (t.Position - Feet).sqrMagnitude;
            if (d < bestDistance)
            {
                best = t;
                bestDistance = d;
            }
        }

        if (best == null || !best.TryClaim(this)) return;
        treat = best;
        state = State.Walking;
        stateTime = 0f;
    }

    private void Walk()
    {
        if (treat == null || !CanFeed)
        {
            Stop(false);
            return;
        }

        stateTime += Time.deltaTime;
        float side = Feet.x >= treat.Position.x ? 1f : -1f;
        Vector2 spot = treat.Position + new Vector2(side * headReach, 0f);

        if ((Feet - spot).sqrMagnitude < 0.15f * 0.15f)
        {
            state = State.Eating;
            stateTime = 0f;
            movement.StandFacing(treat.Position.x);
            return;
        }

        if (stateTime > giveUpAfter)
        {
            Stop(true);
            return;
        }

        Vector2 pivotOffset = (Vector2)transform.position - Feet;
        movement.WalkTo(spot + pivotOffset);
    }

    private void Eat()
    {
        if (treat == null || !CanFeed)
        {
            Stop(false);
            return;
        }

        stateTime += Time.deltaTime;
        float progress = Mathf.Clamp01(stateTime / eatTime);
        treat.SetEaten(Mathf.Floor(progress * 3f) / 3f);   // three bites
        buffs.SetNibble(progress);
        if (progress < 1f) return;

        buffs.Add(treat.Food.Buff);
        treat.Consume();
        treat = null;
        buffs.PlayFed();
        movement.Bleat();
        Stop(false);
    }

    private void Stop(bool gaveUp)
    {
        if (treat != null) treat.Release(this);
        treat = null;
        state = State.Free;
        buffs.SetNibble(-1f);
        if (gaveUp) ignoreTreatsUntil = Time.time + 4f;
        if (movement != null) movement.StopWalking();
    }
}
