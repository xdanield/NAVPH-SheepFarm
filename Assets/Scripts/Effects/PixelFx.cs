using UnityEngine;

/// <summary>
/// Tiny particles (hearts, sparkles, sparks) drawn in code, so small effects need no art assets.
/// Each particle is its own short-lived GameObject; fine for the handful we spawn.
/// </summary>
public class PixelFx : MonoBehaviour
{
    const int PixelsPerUnit = 16;
    public const int OverheadSortingOrder = 60;

    /// <summary>Buffs are gold (GDD palette).</summary>
    public static readonly Color Gold = new Color(1f, 0.85f, 0.35f);

    private static Sprite heart, sparkle, dot, puff;

    public static Sprite Heart => heart != null ? heart : heart = Make(
        ".X.X.",
        "XXXXX",
        "XXXXX",
        ".XXX.",
        "..X..");

    public static Sprite Sparkle => sparkle != null ? sparkle : sparkle = Make(
        ".X.",
        "XXX",
        ".X.");

    public static Sprite Dot => dot != null ? dot : dot = Make("X");

    public static Sprite Puff => puff != null ? puff : puff = Make(
        ".XX.",
        "XXXX",
        "XXXX",
        ".XX.");

    private Vector3 basePosition;
    private Vector2 velocity;
    private float gravity, sway, lifetime, age, phase;
    private Color color;
    private SpriteRenderer sr;

    /// <summary>
    /// Adds a SpriteRenderer drawn above characters. Material and sorting layer are copied from <paramref name="like"/>,
    /// so the sprite is lit like the world around it.
    /// </summary>
    public static SpriteRenderer AddRenderer(GameObject go, Sprite sprite, SpriteRenderer like)
    {
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (like != null)
        {
            sr.sharedMaterial = like.sharedMaterial;
            sr.sortingLayerID = like.sortingLayerID;
        }
        sr.sortingOrder = OverheadSortingOrder;
        return sr;
    }

    public static void Spawn(Sprite sprite, Vector3 position, Vector2 velocity, Color color, float lifetime,
                             SpriteRenderer like, float gravity = 0f, float sway = 0f)
    {
        var go = new GameObject("Fx");
        go.transform.position = position;
        var sr = AddRenderer(go, sprite, like);
        sr.color = color;

        var fx = go.AddComponent<PixelFx>();
        fx.sr = sr;
        fx.basePosition = position;
        fx.velocity = velocity;
        fx.color = color;
        fx.lifetime = Mathf.Max(0.05f, lifetime);
        fx.gravity = gravity;
        fx.sway = sway;
        fx.phase = Random.value * Mathf.PI * 2f;
        go.transform.localScale = Vector3.zero;
    }

    public static void Burst(Sprite sprite, Vector3 center, int count, float speed, Color color, float lifetime, SpriteRenderer like)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (i + Random.value * 0.5f) / count * Mathf.PI * 2f;
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Spawn(sprite, center, dir * speed * Random.Range(0.7f, 1.1f), color,
                  lifetime * Random.Range(0.8f, 1.2f), like, gravity: 1.5f);
        }
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        velocity.y -= gravity * Time.deltaTime;
        basePosition += (Vector3)(velocity * Time.deltaTime);
        float swayX = sway > 0f ? Mathf.Sin(age * 5f + phase) * sway : 0f;
        transform.position = basePosition + new Vector3(swayX, 0f, 0f);

        float t = age / lifetime;
        transform.localScale = Vector3.one * Mathf.Clamp01(age / 0.12f);
        float fade = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
        sr.color = new Color(color.r, color.g, color.b, color.a * fade);
    }

    static Sprite Make(params string[] rows) => Paint(rows, _ => Color.white, new Vector2(0.5f, 0.5f));

    /// <summary>
    /// Sprite from text rows: '.' is transparent, any other character gets its color from the palette.
    /// The pivot is normalized and may lie outside the sprite.
    /// </summary>
    public static Sprite Paint(string[] rows, System.Func<char, Color> palette, Vector2 pivot)
    {
        int h = rows.Length, w = rows[0].Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, h - 1 - y, rows[y][x] == '.' ? Color.clear : palette(rows[y][x]));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), pivot, PixelsPerUnit);
    }
}
