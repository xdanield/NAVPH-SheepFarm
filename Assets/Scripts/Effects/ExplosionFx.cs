using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// One explosion: fire, smoke and debris particles, a shock ring on the ground, a short flash of light
/// and a camera shake. Only visual; whoever calls Play deals the damage.
/// </summary>
public class ExplosionFx : MonoBehaviour
{
    const float Duration = 0.45f;
    const int RingPixels = 24;
    const int PixelsPerUnit = 16;
    const int GroundSortingOrder = -40;   // above ground and shadows, below characters
    const float FlashIntensity = 2.5f;

    static readonly Color Fire = new Color(1f, 0.55f, 0.15f);
    static readonly Color Flame = new Color(1f, 0.9f, 0.45f);
    static readonly Color Smoke = new Color(0.32f, 0.3f, 0.3f);

    private static Sprite ring;

    private SpriteRenderer ringRenderer;
    private Light2D flash;
    private float radius;
    private float age;

    public static void Play(Vector3 at, float radius, SpriteRenderer like, Color debris)
    {
        for (int i = 0; i < 20; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            Sprite shape = i % 3 == 0 ? PixelFx.Puff : PixelFx.Dot;
            PixelFx.Spawn(shape, at, dir * Random.Range(1.5f, 4f), i % 2 == 0 ? Fire : Flame,
                          Random.Range(0.25f, 0.5f), like, gravity: 2f);
        }

        for (int i = 0; i < 8; i++)
        {
            Vector3 from = at + (Vector3)(Random.insideUnitCircle * 0.35f);
            var velocity = new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(0.4f, 0.9f));
            PixelFx.Spawn(PixelFx.Puff, from, velocity, Smoke, Random.Range(0.8f, 1.3f), like, sway: 0.08f);
        }

        for (int i = 0; i < 10; i++)
        {
            var velocity = new Vector2(Random.Range(-3f, 3f), Random.Range(2f, 4f));
            PixelFx.Spawn(PixelFx.Puff, at, velocity, debris, Random.Range(0.7f, 1.1f), like, gravity: 7f);
        }

        var go = new GameObject("Explosion");
        go.transform.position = at;
        var fx = go.AddComponent<ExplosionFx>();
        fx.radius = radius;

        fx.ringRenderer = PixelFx.AddRenderer(go, Ring, like);
        fx.ringRenderer.color = Flame;
        fx.ringRenderer.sortingOrder = GroundSortingOrder;
        go.transform.localScale = Vector3.zero;

        var lightGo = new GameObject("Flash");
        lightGo.transform.SetParent(go.transform, false);
        fx.flash = lightGo.AddComponent<Light2D>();
        fx.flash.lightType = Light2D.LightType.Point;
        fx.flash.color = Fire;
        fx.flash.pointLightInnerRadius = radius * 0.5f;
        fx.flash.pointLightOuterRadius = radius * 3f;
        fx.flash.intensity = FlashIntensity;

        CameraFollow.Shake(0.12f, 0.35f);
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = age / Duration;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        // The light child would scale with the ring, so only the ring's own scale changes and the light radius is fixed.
        float grow = 1f - (1f - t) * (1f - t);
        float size = radius * 2f / ((float)RingPixels / PixelsPerUnit) * grow;
        transform.localScale = new Vector3(size, size, 1f);
        if (flash != null) flash.transform.localScale = size > 0.001f ? Vector3.one / size : Vector3.one;

        var c = ringRenderer.color;
        ringRenderer.color = new Color(c.r, c.g, c.b, 1f - t);
        if (flash != null) flash.intensity = FlashIntensity * (1f - t) * (1f - t);
    }

    static Sprite Ring
    {
        get
        {
            if (ring != null) return ring;
            var tex = new Texture2D(RingPixels, RingPixels, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            float center = (RingPixels - 1) * 0.5f;
            for (int y = 0; y < RingPixels; y++)
                for (int x = 0; x < RingPixels; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    tex.SetPixel(x, y, d <= center && d > center - 2f ? Color.white : Color.clear);
                }
            tex.Apply();
            ring = Sprite.Create(tex, new Rect(0, 0, RingPixels, RingPixels), new Vector2(0.5f, 0.5f), PixelsPerUnit);
            return ring;
        }
    }
}
