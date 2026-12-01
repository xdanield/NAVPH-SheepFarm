using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dynamicke tiene postavy (styl "2D sprite v 3D svete" ako Sea of Stars).
///
/// Tien je kopia spritu, cierna a priesvitna, ktora sa NEOTACA, ale SKOSI (shear):
/// nohy ostavaju na mieste a vodorovne, hlava sa posunie smerom od svetla. Kazde svetlo
/// vrha vlastny tien (max. maxShadows) - medzi dvoma lampami ma postava dva tiene.
///  - lampy/ohen (WarmLight): dlzka podla vzdialenosti a vysky lampy (podobne trojuholniky);
///    svetlo vnutri vlastneho spritu (lampa na dome) sa ignoruje
///  - slnko: smer a dlzka z DayNightLighting (SunShadow)
/// Pod nohami je navyse maly kontaktny tien (elipsa), aby postava "stala na zemi" aj vtedy,
/// ked svieti svetlo presne zboku a plochy sprite vrha len tenku ciaru.
///
/// Vsetko vznika az v Play, v prefabe ani scene nic nepribudne.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteShadow : MonoBehaviour
{
    [Header("Vrhane tiene")]
    [Tooltip("Kolko svetiel naraz moze vrhat tien (najsilnejsie vyhravaju).")]
    [Range(1, 4)] [SerializeField] private int maxShadows = 3;
    [Tooltip("Tmavost tiena tohto objektu (0 = neviditelny, 1 = ciste cierny). Este sa nasobi " +
             "DayNightLighting.shadowOpacity - tam sa nastavuju tiene celkovo, aj vyska lamp a dlzka tienov.")]
    [Range(0f, 1f)] [SerializeField] private float maxAlpha = 0.5f;
    [Tooltip("Posun linie noh od spodku spritu: odtial zacina tien. Ak nieco trci pod objekt (schody pred domom) " +
             "alebo su pod nohami prazdne pixely, nastav sem ich vysku (px / 16), inak bude medzi objektom a tienom medzera.")]
    [SerializeField] private float footOffset = 0.05f;
    [Tooltip("Sorting order tiena: nad zemou (-300..-85), pod postavami (0).")]
    [SerializeField] private int sortingOrder = -50;
    [Tooltip("Svetlo, ktore lezi vnutri spritu (lampa na dome, ohen pod hrncom), patri k objektu a tien od neho nevrha.")]
    [SerializeField] private bool ignoreLightsOnSelf = true;

    public enum ContactShape { Ellipse, Strip }

    [Header("Kontaktny tien pod nohami")]
    [Tooltip("Postavy: kruzok stale. Stromy, kamene, predmety: contactAlpha = 0, kruzok len na poludnie, " +
             "inak by popri vrhanom tieni vyzeral ako druhy tien.")]
    [SerializeField] private bool contactShadow = true;
    [Tooltip("Ellipse = kruzok (postavy, predmety). Strip = makky pas cez celu sirku spritu, susedne diely " +
             "plotu sa spoja bez svov (ploty, dom, bodaky). Nizky siroky plot by inak tien skoro nemal - " +
             "vrhany tien sa schova za plot.")]
    [SerializeField] private ContactShape contactShape = ContactShape.Ellipse;
    [Range(0f, 1f)] [SerializeField] private float contactAlpha = 0.3f;
    [Tooltip("Sirka elipsy/pasu v nasobkoch sirky spritu (pas pre ploty = 1, aby diely presne nadvazovali).")]
    [SerializeField] private float contactWidth = 0.6f;
    [Tooltip("Len pre Strip: vyska pasu v jednotkach (3/4 su pod spodkom spritu, zvysok schovany za nim).")]
    [SerializeField] private float contactHeight = 0.35f;
    [Tooltip("Ked je slnko presne nad hlavou: tmavost a sirka kruzku pod nohami.")]
    [Range(0f, 1f)] [SerializeField] private float noonContactAlpha = 0.5f;
    [SerializeField] private float noonContactWidth = 0.8f;

    private struct Caster
    {
        public Vector2 shear;   // posun hlavy na 1 jednotku vysky
        public float strength;  // 0..1
    }

    private class ShadowView
    {
        public Transform outer, inner;
        public SpriteRenderer renderer;
        public MaterialPropertyBlock block;
    }

    private SpriteRenderer body;
    private readonly List<ShadowView> views = new List<ShadowView>();
    private readonly List<Caster> casters = new List<Caster>();
    private SpriteRenderer contact;

    private static Sprite ellipse, strip;
    const float EllipseAspect = 12f / 32f; // vyska / sirka textury elipsy
    private static Material softMaterial;
    private static bool softMaterialTried;
    private static readonly Dictionary<Sprite, Vector4> uvRects = new Dictionary<Sprite, Vector4>();
    private static readonly int ShadowRectId = Shader.PropertyToID("_ShadowRect");
    private static readonly int ShadowTexelId = Shader.PropertyToID("_ShadowTexel");
    private static readonly int ShadowSoftId = Shader.PropertyToID("_ShadowSoft");

    void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        Build();
    }

    /// <summary>
    /// Vytvori objekty tienov. Vola sa aj po rekompilacii skriptov pocas Play: Unity vtedy zoznam views
    /// vyprazdni (ShadowView nie je serializovatelny), ale Awake znova nezavola a stare tiene by zamrzli.
    /// </summary>
    void Build()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i);
            bool oldView = child.name.StartsWith("Shadow") && child.Find("Shear") != null;
            if (oldView || child.name == "ContactShadow") Destroy(child.gameObject);
        }
        views.Clear();
        contact = null;

        for (int i = 0; i < maxShadows; i++) views.Add(CreateView(i));

        if (contactShadow)
        {
            var go = new GameObject("ContactShadow");
            go.transform.SetParent(transform, false);
            contact = go.AddComponent<SpriteRenderer>();
            contact.sprite = contactShape == ContactShape.Strip ? Strip() : Ellipse();
            contact.sharedMaterial = body.sharedMaterial;
            contact.sortingLayerID = body.sortingLayerID;
            contact.sortingOrder = sortingOrder;
            contact.color = new Color(0f, 0f, 0f, contactAlpha);
        }
    }

    ShadowView CreateView(int index)
    {
        // outer: pozicia noh + rotacia + nerovnomerna mierka, inner: druha rotacia.
        // Spolu daju lubovolnu 2x2 maticu, teda aj skosenie (Unity Transform skosenie priamo nema).
        var v = new ShadowView();
        v.outer = new GameObject("Shadow" + index).transform;
        v.outer.SetParent(transform, false);
        v.inner = new GameObject("Shear").transform;
        v.inner.SetParent(v.outer, false);

        var sprite = new GameObject("Sprite");
        sprite.transform.SetParent(v.inner, false);
        v.renderer = sprite.AddComponent<SpriteRenderer>();
        // Makky tien (shader SpriteShadowSoft). Ak by chybal, ostry tien s materialom postavy (cierna * svetlo = cierna).
        var soft = SoftMaterial();
        v.renderer.sharedMaterial = soft != null ? soft : body.sharedMaterial;
        if (soft != null) v.block = new MaterialPropertyBlock();
        v.renderer.sortingLayerID = body.sortingLayerID;
        v.renderer.sortingOrder = sortingOrder;
        v.renderer.color = Color.clear;
        return v;
    }

    void LateUpdate()
    {
        if (views.Count == 0) Build(); // po rekompilacii v Play

        // Mimo kamery nic nepocitame (v Explore su stovky stromov). Tien moze siahat za sprite,
        // preto je okolo obrazovky rezerva (offscreenMargin).
        bool visible = body.enabled && body.sprite != null && NearCamera(body.bounds);
        if (contact != null) contact.enabled = visible;
        if (!visible)
        {
            foreach (var v in views) v.renderer.enabled = false;
            return;
        }

        Bounds b = body.sprite.bounds; // lokalne, bez flipu
        float centerX = body.flipX ? -b.center.x : b.center.x;
        Vector2 foot = new Vector2(centerX, b.min.y + footOffset);

        if (contact != null)
        {
            float noon = DayNightLighting.SunOverhead; // slnko nad hlavou -> tien je len kruzok pod nohami
            float width = b.size.x * Mathf.Lerp(contactWidth, noonContactWidth, noon);
            float height = contactShape == ContactShape.Strip ? contactHeight : width * EllipseAspect;
            contact.transform.localScale = contactShape == ContactShape.Strip
                ? new Vector3(width, contactHeight, 1f) // pas ma 1x1 jednotku
                : new Vector3(width, width, 1f);
            // Stred mierne pod spodkom spritu: sprite sa kresli nad tienom, takze tien centrovany na nohach
            // by bol skoro cely schovany (vykukol by 1 pixel). Takto su 3/4 vidno pod nohami.
            contact.transform.localPosition = new Vector2(centerX, foot.y - height * 0.25f);
            contact.color = new Color(0f, 0f, 0f, Mathf.Lerp(contactAlpha, noonContactAlpha, noon) * body.color.a);
        }

        CollectCasters(transform.TransformPoint(foot));

        for (int i = 0; i < views.Count; i++)
        {
            var v = views[i];
            if (i >= casters.Count)
            {
                v.renderer.enabled = false;
                continue;
            }
            v.renderer.enabled = true;
            v.renderer.sprite = body.sprite;
            v.renderer.flipX = body.flipX;
            ApplyShear(v, foot, casters[i].shear);
            if (v.block != null) ApplySoftness(v);
            v.renderer.color = new Color(0f, 0f, 0f, maxAlpha * DayNightLighting.ShadowOpacity * casters[i].strength * body.color.a);
        }
    }

    void CollectCasters(Vector2 feetWorld)
    {
        casters.Clear();

        foreach (var w in WarmLight.All)
        {
            if (w.Light == null || w.transform.IsChildOf(transform)) continue; // vlastny lampas nie
            if (ignoreLightsOnSelf && OnSelf(w.transform.position)) continue;  // lampa na stene, ohen pod hrncom
            float radius = w.Light.pointLightOuterRadius;
            if (radius <= 0f) continue;

            Vector2 away = feetWorld - (Vector2)w.transform.position;
            float dist01 = away.magnitude / radius;
            if (dist01 >= 1f) continue;

            float strength = Mathf.Clamp01(w.Light.intensity) * (1f - dist01 * dist01);
            if (strength < 0.02f) continue;

            // Podobne trojuholniky: hlava vo vyske h je od lampy dalej o away * h / vyskaLampy.
            // Dlzka sa k maximu blizi plynulo (ziadne nahle zastavenie) a dlhy tien je slabsi.
            float maxLen = DayNightLighting.LampShadowMaxLength;
            float len = away.magnitude / DayNightLighting.LampHeight;
            len = len / (1f + len / maxLen);
            Vector2 dir = away.normalized * len;
            Vector2 shear = new Vector2(dir.x, dir.y * DayNightLighting.GroundTilt); // zem je zhora skratena
            strength *= Mathf.Lerp(1f, 0.55f, len / maxLen);
            casters.Add(new Caster { shear = shear, strength = strength });
        }

        float sun = DayNightLighting.SunShadowStrength;
        if (sun >= 0.02f)
            casters.Add(new Caster { shear = DayNightLighting.SunShadow, strength = sun });

        casters.Sort((x, y) => y.strength.CompareTo(x.strength));
    }

    static Material SoftMaterial()
    {
        if (!softMaterialTried)
        {
            softMaterialTried = true;
            var shader = Shader.Find("Hidden/Baa-ricade/SpriteShadowSoft");
            if (shader != null) softMaterial = new Material(shader) { name = "SpriteShadowSoft" };
            else Debug.LogWarning("SpriteShadow: shader Hidden/Baa-ricade/SpriteShadowSoft chyba (Assets/Resources/Shaders), tiene budu ostre.");
        }
        return softMaterial;
    }

    /// Shader potrebuje vediet, kde je sprite v texture (UV) a kde su nohy - odtial rata, ako daleko je pixel od zeme.
    void ApplySoftness(ShadowView v)
    {
        var sprite = body.sprite;
        if (!uvRects.TryGetValue(sprite, out var rect))
        {
            Vector2 min = Vector2.one, max = Vector2.zero;
            foreach (var uv in sprite.uv) { min = Vector2.Min(min, uv); max = Vector2.Max(max, uv); }
            rect = new Vector4(min.x, min.y, max.x, max.y);
            uvRects[sprite] = rect;
        }
        var tex = sprite.texture;
        float texelX = 1f / tex.width, texelY = 1f / tex.height;
        // Linia noh v UV: spodok spritu (= sprite.bounds.min.y) + footOffset, jednotky -> pixely cez PPU
        float footV = rect.y + footOffset * sprite.pixelsPerUnit * texelY;

        v.renderer.GetPropertyBlock(v.block);
        v.block.SetVector(ShadowRectId, rect);
        v.block.SetVector(ShadowTexelId, new Vector4(texelX, texelY, footV, 0f));
        v.block.SetVector(ShadowSoftId, new Vector4(DayNightLighting.ShadowBlurFeet, DayNightLighting.ShadowBlurHead, DayNightLighting.ShadowHeadAlpha, 0f));
        v.renderer.SetPropertyBlock(v.block);
    }

    const float offscreenMargin = 6f;
    static Rect cameraRect;
    static int cameraRectFrame = -1;

    static bool NearCamera(Bounds b)
    {
        if (cameraRectFrame != Time.frameCount)
        {
            cameraRectFrame = Time.frameCount;
            var cam = Camera.main;
            if (cam == null || !cam.orthographic) cameraRect = new Rect(-1e6f, -1e6f, 2e6f, 2e6f);
            else
            {
                float h = cam.orthographicSize + offscreenMargin, w = cam.orthographicSize * cam.aspect + offscreenMargin;
                Vector2 c = cam.transform.position;
                cameraRect = new Rect(c.x - w, c.y - h, w * 2f, h * 2f);
            }
        }
        return b.max.x >= cameraRect.xMin && b.min.x <= cameraRect.xMax && b.max.y >= cameraRect.yMin && b.min.y <= cameraRect.yMax;
    }

    bool OnSelf(Vector2 p)
    {
        Bounds b = body.bounds;
        return p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y && p.y <= b.max.y;
    }

    /// <summary>
    /// Bod spritu p sa zobrazi na foot + M * (p - foot), kde M = [[1, s.x], [0, s.y]]:
    /// x ostava (nohy sedia), hlava (vyska h = p.y - foot.y) sa posunie o s * h.
    /// M rozlozime na rotacia * mierka * rotacia (SVD 2x2), co sa da poskladat z dvoch Transformov.
    /// </summary>
    static void ApplyShear(ShadowView v, Vector2 foot, Vector2 s)
    {
        float a = 1f, bb = s.x, c = 0f, d = s.y;
        float e = (a + d) * 0.5f, f = (a - d) * 0.5f, g = (c + bb) * 0.5f, h = (c - bb) * 0.5f;
        float q = Mathf.Sqrt(e * e + h * h), r = Mathf.Sqrt(f * f + g * g);
        float sx = q + r, sy = q - r;
        if (Mathf.Abs(sy) < 0.001f) sy = sy < 0f ? -0.001f : 0.001f; // tien presne zboku = tenka ciara
        float a1 = Mathf.Atan2(g, f), a2 = Mathf.Atan2(h, e);
        float theta = (a2 - a1) * 0.5f, phi = (a2 + a1) * 0.5f;

        v.outer.localPosition = foot;
        v.outer.localRotation = Quaternion.Euler(0f, 0f, phi * Mathf.Rad2Deg);
        v.outer.localScale = new Vector3(sx, sy, 1f);
        v.inner.localRotation = Quaternion.Euler(0f, 0f, theta * Mathf.Rad2Deg);
        v.renderer.transform.localPosition = -foot;
    }

    /// <summary>Makka elipsa (1 jednotka siroka, tmavsi stred, plynuly okraj), vytvori sa raz.</summary>
    static Sprite Ellipse()
    {
        if (ellipse != null) return ellipse;
        const int w = 32, hgt = 12;
        var tex = new Texture2D(w, hgt, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            name = "ContactShadow"
        };
        for (int y = 0; y < hgt; y++)
        for (int x = 0; x < w; x++)
        {
            float nx = (x + 0.5f - w * 0.5f) / (w * 0.5f);
            float ny = (y + 0.5f - hgt * 0.5f) / (hgt * 0.5f);
            float dd = Mathf.Sqrt(nx * nx + ny * ny);
            float alpha = 1f - Mathf.SmoothStep(0.3f, 1f, dd); // plny stred, okraj sa straca
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
        }
        tex.Apply();
        ellipse = Sprite.Create(tex, new Rect(0, 0, w, hgt), new Vector2(0.5f, 0.5f), w);
        ellipse.name = "ContactShadow";
        return ellipse;
    }

    /// <summary>
    /// Makky pas 1x1 jednotka: do strany rovnaky (diely plotu vedla seba sa spoja bez svu),
    /// hore a dole sa plynulo straca. Vytvori sa raz.
    /// </summary>
    static Sprite Strip()
    {
        if (strip != null) return strip;
        const int w = 16, hgt = 16;
        var tex = new Texture2D(w, hgt, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            name = "ContactStrip"
        };
        for (int y = 0; y < hgt; y++)
        {
            float ny = Mathf.Abs((y + 0.5f - hgt * 0.5f) / (hgt * 0.5f));
            float alpha = 1f - Mathf.SmoothStep(0.2f, 1f, ny);
            for (int x = 0; x < w; x++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
        }
        tex.Apply();
        strip = Sprite.Create(tex, new Rect(0, 0, w, hgt), new Vector2(0.5f, 0.5f), w); // 1x1 jednotka
        strip.name = "ContactStrip";
        return strip;
    }
}
