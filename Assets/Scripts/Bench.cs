using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using Debug = UnityEngine.Debug;

// Rendering cost, measured without a window:  -batchmode -autotest -bench -shotdir <folder> -map N
// Renders the game camera into a texture and waits for the GPU, so vsync, a locked screen or a covered
// window can't distort the result. Each setting is toggled in turn; "base" is repeated so that thermal
// throttling during a run shows up as drift.
public class Bench : MonoBehaviour
{
    const int W = 1600, H = 900, Frames = 40;
    public string dir;
    public static bool Running;

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(6f);
        Running = true; // RenderScale leaves the camera alone from here on
        yield return null;
        var cam = Camera.main;
        var follow = cam.GetComponent<ThirdPersonCamera>();
        if (follow != null) follow.enabled = false;

        // game logic alone: frame time with the camera switched off
        cam.enabled = false;
        var sw = Stopwatch.StartNew(); int n = 0;
        while (sw.Elapsed.TotalSeconds < 2.0) { n++; yield return null; }
        Debug.Log($"[Bench] logic {sw.Elapsed.TotalMilliseconds / n:F2} ms over {n} frames, targetFrameRate={Application.targetFrameRate} vSync={QualitySettings.vSyncCount}");
        Debug.Log($"[Bench] device {SystemInfo.graphicsDeviceName}, quality={QualitySettings.names[QualitySettings.GetQualityLevel()]}");

        var views = new List<(string name, Vector3 pos, Vector3 look)>();
        views.Add(("play", cam.transform.position, cam.transform.position + cam.transform.forward * 10f));
        if (MapBuilder.Zones.Count > 0)
        {
            var z = MapBuilder.Zones[0];
            var to = z.center - z.entryPoint; to.y = 0; to.Normalize();
            views.Add(("zone", z.entryPoint + Vector3.up * 2.6f, z.center + Vector3.up * 1.2f));
        }
        views.Add(("arena", new Vector3(0, 2.8f, -16f), new Vector3(0, 1.2f, 0)));

        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        foreach (var v in views)
        {
            cam.transform.position = v.pos;
            cam.transform.rotation = Quaternion.LookRotation(v.look - v.pos);
            int shadowed = 0, points = 0, inView = 0;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type != LightType.Point || !l.enabled) continue;
                points++;
                if (l.shadows != LightShadows.None) { shadowed++; if (Vector3.Distance(l.transform.position, v.pos) < 70f) inView++; }
            }
            int rends = 0; var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.enabled && GeometryUtility.TestPlanesAABB(planes, r.bounds)) rends++;
            Debug.Log($"[Bench] view {v.name}: renderers={rends} pointLights={points} shadowedPoints={shadowed} (within 70m {inView})");
            Breakdown(cam, planes);
            bool quick = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-quick") >= 0; // short run: before things heat up
            foreach (var c in Configs(cam))
            {
                if (quick && !c.name.StartsWith("base") && !c.name.StartsWith("preset") && c.name != "beforeAll") continue;
                var undo = c.apply();
                yield return null; yield return null; // lights react in Update
                int w = c.scale < 1f ? Mathf.RoundToInt(W * c.scale) : W, h = c.scale < 1f ? Mathf.RoundToInt(H * c.scale) : H;
                var target = c.scale < 1f ? new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) : rt;
                double ms = Time1(cam, target, 12); // warm up
                ms = Time1(cam, target, Frames);
                Debug.Log($"[Bench] {v.name,-6} {c.name,-18} {ms,7:F2} ms  {1000.0 / ms,6:F1} fps");
                if (c.shot && !string.IsNullOrEmpty(dir)) Save(target, Path.Combine(dir, $"bench_{v.name}_{c.name}.png"));
                if (target != rt) target.Release();
                undo?.Invoke();
            }
        }
        Debug.Log("[Bench] done");
        Application.Quit();
    }

    static double Time1(Camera cam, RenderTexture rt, int frames)
    {
        var px = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        cam.targetTexture = rt;
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < frames; i++)
        {
            cam.Render();
            RenderTexture.active = rt; // reading a pixel back waits until the GPU has finished this frame
            px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
            RenderTexture.active = null;
        }
        double ms = sw.Elapsed.TotalMilliseconds / frames;
        cam.targetTexture = null;
        Destroy(px);
        return ms;
    }

    static void Save(RenderTexture rt, string path)
    {
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = null;
        File.WriteAllBytes(path, t.EncodeToPNG());
        Destroy(t);
    }

    struct Config { public string name; public System.Func<System.Action> apply; public float scale; public bool shot; }

    static IEnumerable<Config> Configs(Camera cam)
    {
        Config C(string name, System.Func<System.Action> f, float scale = 1f, bool shot = false) => new Config { name = name, apply = f, scale = scale, shot = shot };
        var layer = cam.GetComponent<PostProcessLayer>();
        var vol = FindAnyObjectByType<PostProcessVolume>();
        System.Action Nop() => () => { };

        yield return C("base", Nop, 1f, true);
        for (int lv = 0; lv < 3; lv++)
        {
            int l = lv; float sc = GraphicsLevel.ScaleFor(H, l);
            yield return C("preset" + GraphicsLevel.Names[l], () => { int o = GraphicsLevel.Level; GraphicsLevel.Preview(l, cam); return () => GraphicsLevel.Preview(o, cam); }, sc, true);
        }
        foreach (float s in new[] { 1f, 0.8f, 1f, 0.8f, 0.65f, 0.8f, 1f }) // interleaved, so drift can't pass for a difference
            yield return C("baseScale" + Mathf.RoundToInt(s * 100), Nop, s);
        yield return C("noPointShadows", () => LightsOff(l => l.type == LightType.Point && l.shadows != LightShadows.None, true), 1f, true);
        yield return C("noPointLights", () => LightsOff(l => l.type == LightType.Point, false));
        yield return C("noSunShadow", () => LightsOff(l => l.type == LightType.Directional && l.shadows != LightShadows.None, true));
        yield return C("pixelLights2", () => { int o = QualitySettings.pixelLightCount; QualitySettings.pixelLightCount = 2; return () => QualitySettings.pixelLightCount = o; }, 1f, true);
        yield return C("shadow2casc45m", () =>
        {
            int c = QualitySettings.shadowCascades; float d = QualitySettings.shadowDistance;
            QualitySettings.shadowCascades = 2; QualitySettings.shadowDistance = 45f;
            return () => { QualitySettings.shadowCascades = c; QualitySettings.shadowDistance = d; };
        }, 1f, true);
        yield return C("allLightsFar", () => { Flicker.limitRange = false; return () => Flicker.limitRange = true; });
        yield return C("noDistanceCull", () => { float f = cam.farClipPlane; cam.farClipPlane = 600f; GraphicsLevel.SetCulling(cam, false); return () => { cam.farClipPlane = f; GraphicsLevel.SetCulling(cam, true); }; }, 1f, true);
        yield return C("rimPerPixel", () => RimMode(LightRenderMode.Auto));
        yield return C("beforeAll", () =>
        {
            int level = GraphicsLevel.Level;
            GraphicsLevel.Preview(2, cam);
            QualitySettings.shadowCascades = 4; QualitySettings.pixelLightCount = 4; QualitySettings.shadowDistance = 70f; QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            cam.farClipPlane = 600f; GraphicsLevel.SetCulling(cam, false); Flicker.limitRange = false;
            var rim = RimMode(LightRenderMode.Auto);
            return () =>
            {
                Flicker.limitRange = true; rim(); GraphicsLevel.Preview(level, cam);
            };
        }, 1f, true);
        yield return C("base2", Nop);
        if (vol != null && vol.profile.TryGetSettings(out AmbientOcclusion ao))
            yield return C("noAO", () => { ao.active = false; return () => ao.active = true; });
        if (layer != null)
        {
            yield return C("fxaa", () => { var o = layer.antialiasingMode; layer.antialiasingMode = PostProcessLayer.Antialiasing.FastApproximateAntialiasing; return () => layer.antialiasingMode = o; });
            yield return C("noPost", () => { layer.enabled = false; return () => layer.enabled = true; });
        }
        yield return C("noFoliage", () => Hide("Foliage"));
        yield return C("noTerrain", () => Hide("Terrain"));
        yield return C("noParticles", HideParticles);
        yield return C("scale70", Nop, 0.7f);
        yield return C("scale35", Nop, 0.35f);
        yield return C("base3", Nop);
    }

    static System.Action RimMode(LightRenderMode mode)
    {
        var go = GameObject.Find("RimLight");
        if (go == null) return () => { };
        var l = go.GetComponent<Light>(); var old = l.renderMode;
        l.renderMode = mode;
        return () => l.renderMode = old;
    }

    // What the camera has to draw, grouped by material, heaviest first.
    static void Breakdown(Camera cam, Plane[] planes)
    {
        var sum = new Dictionary<string, (int n, long tris, int far)>();
        var cull = cam.layerCullDistances; int drawn = 0; long total = 0;
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || !GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue;
            float dist = Mathf.Sqrt(r.bounds.SqrDistance(cam.transform.position)), max = cull[r.gameObject.layer];
            if (max > 0f && dist > max) continue;
            long tris = 0;
            var mf = r.GetComponent<MeshFilter>();
            var mesh = mf != null ? mf.sharedMesh : r is SkinnedMeshRenderer s ? s.sharedMesh : null;
            if (mesh != null) for (int i = 0; i < mesh.subMeshCount; i++) tris += mesh.GetIndexCount(i) / 3;
            drawn++; total += tris;
            string key = (r.name.StartsWith("Merged_") ? "merged/" : "single/") + (r.sharedMaterial != null ? r.sharedMaterial.name : "-");
            sum.TryGetValue(key, out var v);
            sum[key] = (v.n + 1, v.tris + tris, v.far + (dist > 100f ? 1 : 0));
        }
        Debug.Log($"[Bench] about {drawn} renderers, {total / 1000}k triangles left after distance culling");
        var keys = new List<string>(sum.Keys);
        keys.Sort((a, b) => sum[b].n.CompareTo(sum[a].n));
        for (int i = 0; i < Mathf.Min(14, keys.Count); i++) Debug.Log($"[Bench]   {sum[keys[i]].n,5} x {keys[i]}  {sum[keys[i]].tris / 1000}k tris, {sum[keys[i]].far} beyond 100m");
    }

    static System.Action LightsOff(System.Func<Light, bool> match, bool shadowsOnly)
    {
        var hit = new List<(Light l, LightShadows s)>();
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.enabled && match(l)) { hit.Add((l, l.shadows)); if (shadowsOnly) l.shadows = LightShadows.None; else l.enabled = false; }
        return () => { foreach (var (l, s) in hit) if (l != null) { l.shadows = s; l.enabled = true; } };
    }

    static System.Action Hide(string shaderPart)
    {
        var hit = new List<Renderer>();
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.enabled && r.sharedMaterial != null && r.sharedMaterial.shader.name.Contains(shaderPart)) { hit.Add(r); r.enabled = false; }
        return () => { foreach (var r in hit) if (r != null) r.enabled = true; };
    }

    static System.Action HideParticles()
    {
        var hit = new List<Renderer>();
        foreach (var r in FindObjectsByType<ParticleSystemRenderer>(FindObjectsSortMode.None)) if (r.enabled) { hit.Add(r); r.enabled = false; }
        return () => { foreach (var r in hit) if (r != null) r.enabled = true; };
    }
}
