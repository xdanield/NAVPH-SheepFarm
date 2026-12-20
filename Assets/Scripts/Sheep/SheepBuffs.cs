using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Food buffs on one sheep and how they look. Buffs come from SheepFeeding.
///
///  - Love: SheepBreeder gives the pair a better chance next morning, then clears it.
///  - Sturdy: one more zombie is needed to carry the sheep off (GrabbableSheep); ends in the morning.
///  - Explosive: stays until the sheep detonates (ExplosiveSheep).
///  - Cool: the sheep stands up and shoots zombies (CoolSheep); ends in the morning.
///
/// Every buff has a small cue so the player can see which sheep are fed:
/// hearts (Love), chubbier body with a gold glint (Sturdy), a belt of dynamite with a sparking fuse (Explosive),
/// sunglasses (Cool).
/// This component owns the sheep's scale and tint, so the eating animations go through it too.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SheepBuffs : MonoBehaviour
{
    [SerializeField] private Color loveColor = new Color(1f, 0.45f, 0.6f);
    [SerializeField] private Color goldColor = PixelFx.Gold;
    [SerializeField] private Color fuseColor = new Color(1f, 0.55f, 0.15f);
    [SerializeField] private Color explosiveTint = new Color(1f, 0.7f, 0.65f);
    [SerializeField] private Color fuseFlashColor = new Color(1f, 0.35f, 0.3f);
    [SerializeField] private Vector2 sturdyScale = new Vector2(1.1f, 1.05f);

    const float PixelSize = 1f / 16f;
    // Overlays share the sheep's pivot but sit a hair lower, so y-sorting always draws them right in front of the sheep.
    const float OverlaySortBias = 0.08f;

    // Overlay origins are in pixels from the bottom-left of the four-legged sheep sprite, facing right.
    static readonly string[] DynamiteBelt =
    {
        "........F......",
        ".......F.......",
        ".......F.......",
        "........F......",
        "...oooooooooo..",
        "...occoccocco..",
        "...olrolrolro..",
        "...olrolrolro..",
        ".bbbbbbbbbbbbbb",
        "...olrolrolro..",
        "...olrolrolro..",
        "...oooooooooo..",
    };
    static readonly Vector2Int BeltOrigin = new Vector2Int(0, 5);
    static readonly Vector2Int FuseTipPixel = new Vector2Int(8, 0);   // column and row inside DynamiteBelt

    static readonly string[] Shades =
    {
        "hhhhhhh",
        "..hwhh.",
        "...hh.."
    };
    static readonly Vector2Int ShadesOrigin = new Vector2Int(14, 8);

    private readonly HashSet<SheepBuff> buffs = new HashSet<SheepBuff>();
    private SpriteRenderer sprite;
    private GrabbableSheep grabbable;
    private DayNightCycle dayNight;
    private Vector3 baseScale;
    private Color baseColor;
    private Bounds restBounds;    // the idle sprite; walk frames bob around it

    private float nibble = -1f;
    private float popTime = -1f;
    private float heartTimer, glintTimer, sparkTimer, pulseTimer;
    private float pulseTime = -1f;
    private float fuse = -1f;

    private SpriteRenderer belt;
    private SpriteRenderer shades;
    private Vector2 fuseTip;      // sheep-local, facing right, before the walk bob

    /// <summary>Set by CoolSheep while it shows its standing sprite, which has the shades drawn in.</summary>
    public bool StandingUp { get; set; }

    /// <summary>Local bounds of the idle sprite (relative to the pivot, facing right).</summary>
    public Bounds RestBounds => restBounds;

    public bool Has(SheepBuff buff) => buffs.Contains(buff);

    /// <summary>Explosive and Cool rule each other out: one sheep can't both charge and stand its ground.</summary>
    public bool Accepts(SheepBuff buff)
    {
        if (buff == SheepBuff.None || Has(buff)) return false;
        bool fighter = buff == SheepBuff.Explosive || buff == SheepBuff.Cool;
        return !fighter || (!Has(SheepBuff.Explosive) && !Has(SheepBuff.Cool));
    }

    public void Add(SheepBuff buff)
    {
        if (buff == SheepBuff.None) return;
        buffs.Add(buff);
        // Older sheep prefabs may lack the behaviour components, so the first treat adds them.
        if (buff == SheepBuff.Explosive && !TryGetComponent<ExplosiveSheep>(out _)) gameObject.AddComponent<ExplosiveSheep>();
        if (buff == SheepBuff.Cool && !TryGetComponent<CoolSheep>(out _)) gameObject.AddComponent<CoolSheep>();
    }

    public void Clear(SheepBuff buff) => buffs.Remove(buff);

    private bool FacingLeft => sprite.flipX;
    private bool FourLegged => !StandingUp && (grabbable == null || !grabbable.IsBitten);
    private float Bob => sprite.sprite != null ? sprite.sprite.bounds.min.y - restBounds.min.y : 0f;

    void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        grabbable = GetComponent<GrabbableSheep>();
        baseScale = transform.localScale;
        baseColor = sprite.color;
        if (sprite.sprite != null) restBounds = sprite.sprite.bounds;
    }

    void Start()
    {
        dayNight = FindFirstObjectByType<DayNightCycle>();
        if (dayNight != null) dayNight.PhaseChanged += OnPhaseChanged;
    }

    void OnDestroy()
    {
        if (dayNight != null) dayNight.PhaseChanged -= OnPhaseChanged;
        if (belt != null) Destroy(belt.sprite.texture);
        if (shades != null) Destroy(shades.sprite.texture);
    }

    private void OnPhaseChanged(DayPhase phase)
    {
        if (phase != DayPhase.Day) return;
        Clear(SheepBuff.Sturdy);
        Clear(SheepBuff.Cool);
    }

    // ------------------------------------------------------------ called by SheepFeeding, ExplosiveSheep

    /// <summary>Eating progress 0..1 for the head-dip animation; negative = not eating.</summary>
    public void SetNibble(float progress) => nibble = progress;

    /// <summary>Fuse progress 0..1 right before the sheep explodes; negative = not lit.</summary>
    public void SetFuse(float progress) => fuse = progress;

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

        if (fuse >= 0f)
        {
            // Swells up and trembles before the blast.
            float swell = 1f + fuse * 0.3f;
            float tremble = Mathf.Sin(Time.time * 60f) * 0.05f * fuse;
            scale = new Vector2(scale.x * (swell + tremble), scale.y * (swell - tremble));
        }

        transform.localScale = new Vector3(baseScale.x * scale.x, baseScale.y * scale.y, baseScale.z);

        if (Has(SheepBuff.Love)) UpdateLove();
        if (Has(SheepBuff.Sturdy)) UpdateSturdy();
        UpdateExplosive();
        UpdateCool();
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

    private void UpdateCool()
    {
        bool cool = Has(SheepBuff.Cool);
        if (cool && shades == null) shades = CreateOverlay("Shades", Shades, ShadesColor, ShadesOrigin);
        if (shades != null) PlaceOverlay(shades, cool);
    }

    private void UpdateExplosive()
    {
        bool armed = Has(SheepBuff.Explosive);
        if (armed && belt == null)
        {
            belt = CreateOverlay("Dynamite", DynamiteBelt, BeltColor, BeltOrigin);
            int h = DynamiteBelt.Length;
            fuseTip = (Vector2)restBounds.min + ((Vector2)BeltOrigin + new Vector2(FuseTipPixel.x + 0.5f, h - FuseTipPixel.y - 0.5f)) * PixelSize;
        }
        if (belt != null) PlaceOverlay(belt, armed);

        if (!armed && fuse < 0f)
        {
            if (pulseTime >= 0f) sprite.color = baseColor;
            pulseTime = -1f;
            return;
        }

        sparkTimer -= Time.deltaTime;
        if (sparkTimer <= 0f)
        {
            bool lit = fuse >= 0f;
            sparkTimer = lit ? 0.04f : Random.Range(0.25f, 0.45f);
            var velocity = new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(0.5f, lit ? 1.2f : 0.8f));
            PixelFx.Spawn(PixelFx.Dot, FuseTipWorld(), velocity, fuseColor, 0.45f, sprite, gravity: 1.5f);
        }

        if (fuse >= 0f)
        {
            // Blinks faster and faster as the fuse burns down.
            sprite.color = Mathf.Sin(fuse * fuse * 40f) > 0f ? fuseFlashColor : baseColor;
            return;
        }

        pulseTimer -= Time.deltaTime;
        if (pulseTimer <= 0f)
        {
            pulseTimer = 1.8f;
            pulseTime = 0f;
        }

        if (pulseTime < 0f) return;
        pulseTime += Time.deltaTime;
        float t = pulseTime / 0.3f;
        if (t >= 1f)
        {
            pulseTime = -1f;
            sprite.color = baseColor;
            return;
        }
        sprite.color = Color.Lerp(baseColor, explosiveTint, Mathf.Sin(t * Mathf.PI));
    }

    // ------------------------------------------------------------ overlays (dynamite, shades)

    private SpriteRenderer CreateOverlay(string name, string[] rows, System.Func<char, Color> palette, Vector2Int originPixels)
    {
        int w = rows[0].Length;
        int h = rows.Length;
        Vector2 bottomLeft = (Vector2)restBounds.min + (Vector2)originPixels * PixelSize;

        // Pivot at the sheep's own pivot, so flipX mirrors the overlay together with the sheep.
        var pivot = new Vector2(-bottomLeft.x / (w * PixelSize), (-OverlaySortBias - bottomLeft.y) / (h * PixelSize));

        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var overlay = PixelFx.AddRenderer(go, PixelFx.Paint(rows, palette, pivot), sprite);
        overlay.sortingOrder = sprite.sortingOrder;
        overlay.spriteSortPoint = SpriteSortPoint.Pivot;
        return overlay;
    }

    private void PlaceOverlay(SpriteRenderer overlay, bool show)
    {
        overlay.enabled = show && FourLegged;
        if (!overlay.enabled) return;
        overlay.flipX = sprite.flipX;
        overlay.transform.localPosition = new Vector3(0f, Bob - OverlaySortBias, 0f);
    }

    private static Color BeltColor(char c) => c switch
    {
        'F' => new Color(0.29f, 0.26f, 0.24f),   // fuse
        'o' => new Color(0.1f, 0.11f, 0.17f),    // outline, same as the sheep's
        'c' => new Color(0.91f, 0.78f, 0.59f),   // paper caps
        'l' => new Color(0.88f, 0.28f, 0.24f),   // stick, lit side
        'r' => new Color(0.63f, 0.14f, 0.14f),   // stick, shaded side
        'b' => new Color(0.27f, 0.19f, 0.12f),   // strap
        _ => Color.magenta,
    };

    private static Color ShadesColor(char c) => c == 'w' ? Color.white : new Color(0.07f, 0.06f, 0.09f);

    private Vector3 FuseTipWorld()
    {
        Vector3 local = new Vector3(FacingLeft ? -fuseTip.x : fuseTip.x, fuseTip.y + Bob, 0f);
        return transform.TransformPoint(local);
    }

    private Vector3 HeadPoint()
    {
        var b = sprite.bounds;
        return new Vector3(FacingLeft ? b.min.x + 0.25f : b.max.x - 0.25f, b.max.y - 0.2f, 0f);
    }
}
