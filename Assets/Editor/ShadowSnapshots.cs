using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Screenshoty tienov na kontrolu: spusti Play, nastavi rozne casy dna (rano, poludnie, vecer, noc)
/// a odfoti ploty, dom a hraca do PNG. Tools > Tiene > Screenshoty tienov (vystup v Temp/ShadowSnaps).
/// Da sa spustit aj zvonka: subor Temp/shadowsnap_request.txt s cestou k vystupnemu priecinku.
/// </summary>
[InitializeOnLoad]
static class ShadowSnapshots
{
    const string RequestFile = "Temp/shadowsnap_request.txt";
    const string DoneFile = "Temp/shadowsnap_done.txt";
    const string OutKey = "ShadowSnap.OutDir";
    const int Width = 960, Height = 540;

    struct Shot { public string view, time; }

    static readonly (string name, float sun)[] Times =
    {
        ("1_rano", 0.08f), ("2_doobeda", 0.3f), ("3_poludnie", 0.5f), ("4_poobede", 0.72f), ("5_vecer", 0.86f), ("6_noc", -1f),
    };

    static List<Shot> plan;
    static int index, waitUntil;
    static bool prepared;
    static StringBuilder log;

    static ShadowSnapshots() => EditorApplication.update += Tick;

    [MenuItem("Tools/Tiene/Screenshoty tienov")]
    static void Menu() => Begin(Path.GetFullPath("Temp/ShadowSnaps"));

    static void Begin(string outDir)
    {
        Directory.CreateDirectory(outDir);
        SessionState.SetString(OutKey, outDir);
        plan = null;
        if (!EditorApplication.isPlaying) EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (File.Exists(RequestFile))
        {
            // Najprv nech Unity nacita zmenene skripty. Rekompilacia az pocas Play by rozbila stav objektov.
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            AssetDatabase.Refresh();
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            string dir = File.ReadAllText(RequestFile).Trim();
            File.Delete(RequestFile);
            if (File.Exists(DoneFile)) File.Delete(DoneFile);
            Begin(dir);
            return;
        }

        string outDir = SessionState.GetString(OutKey, "");
        if (outDir == "" || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;

        try { Run(outDir); }
        catch (Exception e) { Finish(outDir, "CHYBA: " + e); }
    }

    static void Run(string outDir)
    {
        if (plan == null)
        {
            plan = new List<Shot>();
            foreach (var view in new[] { "ohrada", "plot_detail", "dom", "hrac" })
            foreach (var t in Times) plan.Add(new Shot { view = view, time = t.name });
            index = 0;
            prepared = false;
            log = new StringBuilder();
            waitUntil = Time.frameCount + 60; // nech sa scena nacita a vsetko prebehne Awake/Start
            return;
        }
        if (Time.frameCount < waitUntil) return;

        if (index >= plan.Count)
        {
            Finish(outDir, log.ToString());
            return;
        }

        var shot = plan[index];
        var cam = Camera.main;
        if (!prepared)
        {
            Time.timeScale = 0f; // cas dna stoji, aby sedel na nastavenu hodnotu
            foreach (var b in cam.GetComponents<Behaviour>())
                if (b != cam && (b.GetType().Name == "CameraFollow" || b.GetType().Name == "PixelPerfectCamera")) b.enabled = false;

            SetTime(shot.time);
            if (!Frame(shot.view, cam, out string info)) log.AppendLine($"{shot.view}: {info}");
            prepared = true;
            waitUntil = Time.frameCount + 4; // SpriteShadow.LateUpdate s novou kamerou a casom
            return;
        }

        string file = Path.Combine(outDir, $"{shot.view}_{shot.time}.png");
        Capture(cam, file);
        log.AppendLine($"{shot.view}_{shot.time}: kamera {cam.transform.position} size {cam.orthographicSize}, Night {DayNightLighting.Night:0.00}, " +
                       $"slnko {DayNightLighting.SunShadow} sila {DayNightLighting.SunShadowStrength:0.00}, frame {Time.frameCount}");
        index++;
        prepared = false;
    }

    static void Finish(string outDir, string text)
    {
        SessionState.EraseString(OutKey);
        plan = null;
        Time.timeScale = 1f;
        File.WriteAllText(DoneFile, text);
        File.WriteAllText(Path.Combine(outDir, "log.txt"), text);
        EditorApplication.isPlaying = false;
    }

    // ---- cas dna

    static void SetTime(string name)
    {
        float sun = Times.First(t => t.name == name).sun;
        var cycle = UnityEngine.Object.FindFirstObjectByType<DayNightCycle>();
        var lighting = UnityEngine.Object.FindFirstObjectByType<DayNightLighting>();

        if (cycle != null)
        {
            SetBacking(cycle, "Phase", sun < 0f ? DayPhase.Night : DayPhase.Day);
            SetBacking(cycle, "DayNumber", 1);
            float len = cycle.PhaseLength;
            SetBacking(cycle, "TimeLeft", sun < 0f ? len * 0.5f : len * (1f - sun));
        }
        if (lighting != null)
        {
            var f = typeof(DayNightLighting).GetField("debugSunTime", BindingFlags.Instance | BindingFlags.NonPublic);
            f?.SetValue(lighting, sun < 0f ? -1f : sun);
        }
    }

    static void SetBacking(object target, string property, object value)
    {
        var f = target.GetType().GetField($"<{property}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        f?.SetValue(target, value);
    }

    // ---- zaber kamery

    static bool Frame(string view, Camera cam, out string info)
    {
        info = "";
        var renderers = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        Vector3 center;
        float size;

        switch (view)
        {
            case "ohrada":
            case "plot_detail":
            {
                var fences = renderers.Where(r => r.name.StartsWith("PenFence")).ToList();
                if (fences.Count == 0) { info = "ziadne PenFence"; return false; }
                var b = fences[0].bounds;
                foreach (var r in fences) b.Encapsulate(r.bounds);
                if (view == "ohrada")
                {
                    center = b.center;
                    size = Mathf.Max(b.extents.y + 1f, (b.extents.x + 1f) * Height / Width);
                    size = Mathf.Ceil(size / 2.8125f) * 2.8125f; // cele nasobky pixelov
                }
                else
                {
                    // lavy dolny roh ohrady: vodorovny aj zvisly plot naraz
                    center = new Vector3(b.min.x + 3f, b.min.y + 1.6f, 0f);
                    size = 2.8125f; // 6x pixel art
                }
                break;
            }
            case "dom":
            {
                var house = renderers.FirstOrDefault(r => r.name.StartsWith("House"));
                if (house == null) { info = "dom nenajdeny"; return false; }
                center = house.bounds.center - new Vector3(0f, house.bounds.extents.y * 0.3f, 0f);
                size = Mathf.Max(house.bounds.extents.y + 1.5f, 2.8125f);
                size = Mathf.Ceil(size / 2.8125f) * 2.8125f;
                break;
            }
            default:
            {
                var player = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>();
                if (player == null) { info = "hrac nenajdeny"; return false; }
                center = player.transform.position + new Vector3(0f, 0.5f, 0f);
                size = 2.8125f;
                break;
            }
        }

        cam.orthographic = true;
        cam.orthographicSize = size;
        cam.transform.position = new Vector3(center.x, center.y, cam.transform.position.z);
        return true;
    }

    static void Capture(Camera cam, string file)
    {
        var rt = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
        var prevTarget = cam.targetTexture;
        var prevActive = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        tex.Apply();
        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;
        RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(file, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }
}
