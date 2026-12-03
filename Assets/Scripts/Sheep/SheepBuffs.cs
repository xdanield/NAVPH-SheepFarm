using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Food buffs on one sheep and how they look. Buffs come from SheepFeeding.
///
///  - Love: SheepBreeder gives the pair a better chance next morning, then clears it.
///  - Sturdy: one more zombie is needed to carry the sheep off (GrabbableSheep); ends in the morning.
///  - Explosive: stays until the sheep detonates.
///
/// Every buff has a small cue so the player can see which sheep are fed:
/// hearts (Love), chubbier body with a gold glint (Sturdy), fuse sparks and a faint red pulse (Explosive).
/// This component owns the sheep's scale and tint, so the eating animations go through it too.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SheepBuffs : MonoBehaviour
{
    [SerializeField] private Color loveColor = new Color(1f, 0.45f, 0.6f);
    [SerializeField] private Color goldColor = PixelFx.Gold;
    [SerializeField] private Color fuseColor = new Color(1f, 0.55f, 0.15f);
    [SerializeField] private Color explosiveTint = new Color(1f, 0.7f, 0.65f);
    [SerializeField] private Vector2 sturdyScale = new Vector2(1.1f, 1.05f);

    private readonly HashSet<SheepBuff> buffs = new HashSet<SheepBuff>();
    private SpriteRenderer sprite;
    private DayNightCycle dayNight;
    private Vector3 baseScale;
    private Color baseColor;

    private float nibble = -1f;
    private float popTime = -1f;
    private float heartTimer, glintTimer, sparkTimer, pulseTimer;
    private float pulseTime = -1f;

    public bool Has(SheepBuff buff) => buffs.Contains(buff);

    public void Add(SheepBuff buff)
    {
        if (buff != SheepBuff.None) buffs.Add(buff);
    }

    public void Clear(SheepBuff buff) => buffs.Remove(buff);

    private bool FacingLeft => sprite.flipX;

    void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
        baseColor = sprite.color;
    }

    void Start()
    {
        dayNight = FindFirstObjectByType<DayNightCycle>();
        if (dayNight != null) dayNight.PhaseChanged += OnPhaseChanged;
    }

    void OnDestroy()
    {
        if (dayNight != null) dayNight.PhaseChanged -= OnPhaseChanged;
    }

    private void OnPhaseChanged(DayPhase phase)
    {
        if (phase == DayPhase.Day) Clear(SheepBuff.Sturdy);
    }

    // ------------------------------------------------------------ called by SheepFeeding

    /// <summary>Eating progress 0..1 for the head-dip animation; negative = not eating.</summary>
    public void SetNibble(float progress) => nibble = progress;

    /// <summary>Gold sparkles and a happy little boing after eating.</summary>
    public void PlayFed()
    {
        PixelFx.Burst(PixelFx.Sparkle, HeadPoint(), 6, 1.1f, goldColor, 0.5f, sprite);
        popTime = 0f;
    }

    // ------------------------------------------------------------ visuals

    void LateUpdate()
    {
        Vector2 scale = Has(SheepBuff.Sturdy) ? sturdyScale : Vector2.one;

        if (nibble >= 0f)
        {
            // Head dips once per bite.
            float dip = Mathf.Abs(Mathf.Sin(nibble * Mathf.PI * 3f)) * 0.07f;
            scale = new Vector2(scale.x * (1f + dip * 0.4f), scale.y * (1f - dip));
        }

        if (popTime >= 0f)
        {
            popTime += Time.deltaTime;
            float t = popTime / 0.35f;
            if (t >= 1f) popTime = -1f;
            else
            {
                float wave = Mathf.Sin(t * Mathf.PI * 2f) * (1f - t);
                scale = new Vector2(scale.x * (1f - wave * 0.08f), scale.y * (1f + wave * 0.12f));
            }
        }

        transform.localScale = new Vector3(baseScale.x * scale.x, baseScale.y * scale.y, baseScale.z);

        if (Has(SheepBuff.Love)) UpdateLove();
        if (Has(SheepBuff.Sturdy)) UpdateSturdy();
        UpdateExplosive();
    }

    private void UpdateLove()
    {
        heartTimer -= Time.deltaTime;
        if (heartTimer > 0f) return;
        heartTimer = Random.Range(1.4f, 2.6f);

        var b = sprite.bounds;
        var at = new Vector3(b.center.x + Random.Range(-0.2f, 0.2f), b.max.y, 0f);
        PixelFx.Spawn(PixelFx.Heart, at, new Vector2(0f, 0.45f), loveColor, 1.3f, sprite, sway: 0.06f);
    }

    private void UpdateSturdy()
    {
        glintTimer -= Time.deltaTime;
        if (glintTimer > 0f) return;
        glintTimer = Random.Range(2f, 3.5f);

        var b = sprite.bounds;
        var at = new Vector3(Random.Range(b.min.x + 0.25f, b.max.x - 0.25f), b.max.y - 0.2f, 0f);
        PixelFx.Spawn(PixelFx.Sparkle, at, Vector2.zero, goldColor, 0.4f, sprite);
    }

    private void UpdateExplosive()
    {
        bool armed = Has(SheepBuff.Explosive);

        if (armed)
        {
            sparkTimer -= Time.deltaTime;
            if (sparkTimer <= 0f)
            {
                sparkTimer = Random.Range(0.25f, 0.45f);
                var b = sprite.bounds;
                var tail = new Vector3(FacingLeft ? b.max.x - 0.15f : b.min.x + 0.15f, b.center.y + 0.15f, 0f);
                var velocity = new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.5f, 0.8f));
                PixelFx.Spawn(PixelFx.Dot, tail, velocity, fuseColor, 0.45f, sprite, gravity: 1.5f);
            }

            pulseTimer -= Time.deltaTime;
            if (pulseTimer <= 0f)
            {
                pulseTimer = 1.8f;
                pulseTime = 0f;
            }
        }

        if (pulseTime < 0f) return;
        pulseTime += Time.deltaTime;
        float t = pulseTime / 0.3f;
        if (t >= 1f || !armed)
        {
            pulseTime = -1f;
            sprite.color = baseColor;
            return;
        }
        sprite.color = Color.Lerp(baseColor, explosiveTint, Mathf.Sin(t * Mathf.PI));
    }

    private Vector3 HeadPoint()
    {
        var b = sprite.bounds;
        return new Vector3(FacingLeft ? b.min.x + 0.25f : b.max.x - 0.25f, b.max.y - 0.2f, 0f);
    }
}
