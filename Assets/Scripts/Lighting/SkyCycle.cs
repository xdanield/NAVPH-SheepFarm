using UnityEngine;

/// <summary>
/// Animated backdrop sky: banded gradient that blends day -> sunset -> night with DayNightLighting.Night,
/// a sun that matches the SpriteShadow sun and sets behind the mountains, and stars with
/// a moon at night. Replaces the static Sky sprite in Play only, so the scene and prefab stay untouched.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SkyCycle : MonoBehaviour
{
    [Header("Sky bands, top to bottom")]
    [SerializeField] private Color[] dayBands = Hex(
        "3b6fb6", "4479bf", "4e84c7", "5a90cf", "679bd5", "76a7db", "86b3e0", "98bfe5", "aacbe9", "bdd7ec");
    [SerializeField] private Color[] sunsetBands = Hex(
        "2c3e66", "3d3d6b", "564271", "7a4a73", "a3546f", "c25a5a", "e0704a", "f28c4a", "f7b267", "ffd38a");
    [SerializeField] private Color[] nightBands = Hex(
        "0d1226", "101530", "141a3a", "191f44", "1f254d", "262b55", "2e315c", "363762", "3f3c66", "48426a");
    [Tooltip("The camera sees above the sky sprite near the top of the map, so its background follows the top band.")]
    [SerializeField] private bool syncCameraBackground = true;

    [Header("Sun path (local to the sky)")]
    [Tooltip("Low enough that the sun is fully hidden behind the ground edge when it sets.")]
    [SerializeField] private float horizonY = -2.75f;
    [Tooltip("Where the sun is at noon: above anything the camera can see, so it comes into view from the top.")]
    [SerializeField] private float noonY = 13f;
    [Tooltip("How far from the centre the sun sets, on the side opposite DayNightLighting.sunriseDirection.")]
    [SerializeField] private float sunsetX = 6f;
    [SerializeField] private Color sunsetSunTint = new Color(1f, 0.78f, 0.6f);

    [Header("Night")]
    [SerializeField] private Vector2 moonPosition = new Vector2(-8f, 6f);
    [SerializeField] private int starCount = 220;

    const int SortingSky = -300, SortingStars = -299, SortingMoon = -298, SortingSun = -297;
    const int Ppu = 16;

    private SpriteRenderer sky;
    private SpriteRenderer bands, sun, stars, moon;
    private Texture2D bandsTex;
    private Color32[] bandPixels;
    private Camera cam;
    private float paintedNight = -1f;

    void Start()
    {
        sky = GetComponent<SpriteRenderer>();
        cam = Camera.main;
        Bounds area = sky.sprite != null ? sky.sprite.bounds : new Bounds(Vector3.zero, new Vector3(64f, 11f, 0f));
        int heightPx = Mathf.RoundToInt(area.size.y * Ppu);

        bandsTex = NewTexture(1, heightPx, "SkyBands");
        bandPixels = new Color32[heightPx];
        bands = CreateLayer("Bands", Sprite.Create(bandsTex, new Rect(0, 0, 1, heightPx), new Vector2(0.5f, 0.5f), Ppu), SortingSky);
        bands.transform.localPosition = area.center;
        bands.transform.localScale = new Vector3(area.size.x * Ppu, 1f, 1f);
        sky.enabled = false;

        // Stars also cover the strip above the sky sprite that the camera sees at the top of the map.
        stars = CreateLayer("Stars", StarsSprite(area.size.x, area.size.y + 6f), SortingStars);
        stars.transform.localPosition = new Vector3(area.center.x, area.center.y + 3f, 0f);
        moon = CreateLayer("Moon", MoonSprite(), SortingMoon);
        moon.transform.localPosition = moonPosition;
        sun = CreateLayer("Sun", SunSprite(), SortingSun);
    }

    void LateUpdate()
    {
        float night = DayNightLighting.Night;
        if (Mathf.Abs(night - paintedNight) > 0.002f) PaintBands(night);

        // The shadow sun rises behind the camera (bottom-left) and passes overhead at noon, so the backdrop,
        // which looks away from the camera, only shows it in the afternoon, coming down from the top to set.
        float t = DayNightLighting.SunTime;
        sun.enabled = t > 0.5f;
        float a = Mathf.InverseLerp(0.5f, 1f, t) * Mathf.PI * 0.5f;
        float side = DayNightLighting.SunRisesLeft ? 1f : -1f;
        Vector2 pos = new Vector2(sunsetX * side * Mathf.Sin(a), Mathf.Lerp(horizonY, noonY, Mathf.Cos(a)));
        sun.transform.localPosition = new Vector3(Snap(pos.x), Snap(pos.y), 0f);
        Color tint = Color.Lerp(Color.white, sunsetSunTint, Mathf.Clamp01(night * 2f));
        // During the night phase SunTime sits at noon, so the sun has to be gone by then.
        tint.a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f, 1f, night));
        sun.color = tint;

        var nightSky = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, night)));
        stars.color = nightSky;
        moon.color = nightSky;
    }

    void PaintBands(float night)
    {
        paintedNight = night;
        int n = Mathf.Min(dayBands.Length, sunsetBands.Length, nightBands.Length);
        if (n == 0) return;

        int h = bandPixels.Length;
        for (int i = 0; i < n; i++)
        {
            Color c = night < 0.5f
                ? Color.Lerp(dayBands[i], sunsetBands[i], night * 2f)
                : Color.Lerp(sunsetBands[i], nightBands[i], night * 2f - 1f);
            int fromRow = i * h / n, toRow = (i + 1) * h / n;
            for (int row = fromRow; row < toRow; row++) bandPixels[h - 1 - row] = c;
            if (i == 0 && syncCameraBackground && cam != null) cam.backgroundColor = c;
        }
        bandsTex.SetPixels32(bandPixels);
        bandsTex.Apply(false);
    }

    SpriteRenderer CreateLayer(string name, Sprite sprite, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sharedMaterial = sky.sharedMaterial;
        r.sortingLayerID = sky.sortingLayerID;
        r.sortingOrder = order;
        return r;
    }

    static float Snap(float v) => Mathf.Round(v * Ppu) / Ppu;

    static Texture2D NewTexture(int w, int h, string name)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = name
        };
    }

    static Sprite SunSprite()
    {
        const int d = 60, rim = 6;
        var outer = new Color32(0xff, 0xcf, 0x6e, 0xff);
        var inner = new Color32(0xff, 0xe2, 0xa8, 0xff);
        var px = new Color32[d * d];
        float c = (d - 1) * 0.5f, r = d * 0.5f;
        for (int y = 0; y < d; y++)
        for (int x = 0; x < d; x++)
        {
            float dist = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
            px[y * d + x] = dist > r ? new Color32(0, 0, 0, 0) : dist > r - rim ? outer : inner;
        }
        return FromPixels(px, d, d, "Sun");
    }

    static Sprite MoonSprite()
    {
        const int d = 18;
        var lit = new Color32(0xf3, 0xec, 0xcf, 0xff);
        var px = new Color32[d * d];
        float c = (d - 1) * 0.5f, r = d * 0.5f;
        for (int y = 0; y < d; y++)
        for (int x = 0; x < d; x++)
        {
            bool inMoon = (x - c) * (x - c) + (y - c) * (y - c) <= r * r;
            float sx = x - c - 6f, sy = y - c - 3f;
            bool inShade = sx * sx + sy * sy <= r * r;
            px[y * d + x] = inMoon && !inShade ? lit : new Color32(0, 0, 0, 0);
        }
        return FromPixels(px, d, d, "Moon");
    }

    Sprite StarsSprite(float widthUnits, float heightUnits)
    {
        int w = Mathf.RoundToInt(widthUnits * Ppu), h = Mathf.RoundToInt(heightUnits * Ppu);
        var px = new Color32[w * h];
        var rng = new System.Random(7); // fixed seed: same sky every night
        for (int i = 0; i < starCount; i++)
        {
            int x = rng.Next(1, w - 1);
            // Biased toward the top: low stars would mostly sit behind the mountains anyway.
            int y = Mathf.Clamp((int)(h * (0.2f + 0.8f * Mathf.Sqrt((float)rng.NextDouble()))), 1, h - 2);
            byte a = (byte)rng.Next(110, 256);
            var star = new Color32(0xff, 0xf8, 0xe8, a);
            px[y * w + x] = star;
            if (rng.Next(12) == 0)
            {
                var glow = new Color32(star.r, star.g, star.b, (byte)(a / 2));
                px[y * w + x - 1] = glow; px[y * w + x + 1] = glow;
                px[(y - 1) * w + x] = glow; px[(y + 1) * w + x] = glow;
            }
        }
        return FromPixels(px, w, h, "Stars");
    }

    static Sprite FromPixels(Color32[] px, int w, int h, string name)
    {
        var tex = NewTexture(w, h, name);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Ppu);
        s.name = name;
        return s;
    }

    static Color[] Hex(params string[] hex)
    {
        var colors = new Color[hex.Length];
        for (int i = 0; i < hex.Length; i++) ColorUtility.TryParseHtmlString("#" + hex[i], out colors[i]);
        return colors;
    }

    void OnDestroy()
    {
        foreach (var r in new[] { bands, sun, stars, moon })
        {
            if (r == null || r.sprite == null) continue;
            Destroy(r.sprite.texture);
            Destroy(r.sprite);
        }
    }
}
