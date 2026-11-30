using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

// Graphics presets and draw distances. Distant small things are skipped (the fog hides most of them);
// castles, hills and towers always stay visible.
public static class GraphicsLevel
{
    public static readonly string[] Names = { "LOW", "MEDIUM", "HIGH" };
    const string Pref = "graphics";
    static int level = -1;
    public static int Level { get { if (level < 0) level = Mathf.Clamp(PlayerPrefs.GetInt(Pref, 1), 0, 2); return level; } }
    public static string Label => "GRAPHICS:  " + Names[Level];

    // Renderers without colliders are sorted into these unused layers by size (see Sort).
    const int Tiny = 20, Small = 21, Medium = 22, Large = 23;
    public static float LightRange => Level == 0 ? 26f : Level == 1 ? 38f : 55f;       // point lights fade out beyond this
    public static float LightShadowRange => Level == 0 ? 0f : Level == 1 ? 12f : 22f;  // and cast shadows only this close

    // How much of the window's resolution the 3D scene uses. The cap matters most in fullscreen on high-resolution screens.
    public static float ScaleFor(int height) => ScaleFor(height, Level);
    public static float ScaleFor(int height, int lv)
    {
        float scale = lv == 0 ? 0.65f : lv == 1 ? 0.8f : 1f, cap = lv == 0 ? 640f : lv == 1 ? 900f : 1440f;
        return Mathf.Min(scale, cap / Mathf.Max(1, height));
    }

    // Position on the window in pixels. Use instead of Camera.WorldToScreenPoint, which counts the scaled scene's pixels.
    public static Vector3 ScreenPoint(Camera cam, Vector3 world)
    {
        var v = cam.WorldToViewportPoint(world);
        return new Vector3(v.x * Screen.width, v.y * Screen.height, v.z);
    }

    public static void Cycle()
    {
        level = (Level + 1) % 3;
        PlayerPrefs.SetInt(Pref, level); PlayerPrefs.Save();
        Apply();
    }

    public static void Preview(int l, Camera cam) { level = l; Apply(cam); } // Bench: try a preset without saving it

    // cam: pass it when the camera may be switched off, because Camera.main only finds enabled ones.
    public static void Apply(Camera cam = null)
    {
        QualitySettings.vSyncCount = 1;
        QualitySettings.shadowDistance = Level == 0 ? 35f : Level == 1 ? 50f : 70f;
        QualitySettings.shadowCascades = Level == 2 ? 4 : 2;
        QualitySettings.shadowResolution = Level == 0 ? ShadowResolution.Medium : Level == 1 ? ShadowResolution.High : ShadowResolution.VeryHigh;
        QualitySettings.pixelLightCount = Level == 0 ? 1 : Level == 1 ? 2 : 4;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        cam.farClipPlane = 420f; // nothing is left of the scene beyond this: the fog is opaque
        SetCulling(cam, true);
        RenderScale.Ensure(cam);
        var layer = cam.GetComponent<PostProcessLayer>();
        if (layer != null)
            layer.antialiasingMode = Level < 2 ? PostProcessLayer.Antialiasing.FastApproximateAntialiasing : PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;
        var vol = Object.FindAnyObjectByType<PostProcessVolume>();
        if (vol == null) return;
        if (vol.profile.TryGetSettings(out AmbientOcclusion ao)) ao.active = Level > 0;
        if (vol.profile.TryGetSettings(out Bloom bloom)) bloom.fastMode.Override(Level < 2);
        if (vol.profile.TryGetSettings(out ChromaticAberration ca)) ca.active = Level == 2;
    }

    public static void SetCulling(Camera cam, bool on)
    {
        var d = new float[32]; // 0 = the camera's far plane
        if (on)
        {
            float k = Level == 0 ? 0.65f : Level == 1 ? 1f : 1.5f;
            d[Tiny] = 45f * k; d[Small] = 85f * k; d[Medium] = 150f * k;
            d[Large] = Level == 0 ? 210f : Level == 1 ? 320f : 0f;
        }
        cam.layerCullDistances = d;
        cam.layerCullSpherical = true; // same distance in every direction, so turning never makes things pop
    }

    public static void Sort(Transform root)
    {
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
        {
            if (!r.enabled || r.gameObject.layer != 0 || r.GetComponent<Collider>() != null) continue;
            float size = r.bounds.extents.magnitude;
            if (r.name.StartsWith("Cards_")) r.gameObject.layer = Small; // grass and ivy: big patches of tiny blades
            else if (size < 1.5f) r.gameObject.layer = Tiny;
            else if (size < 4.5f) r.gameObject.layer = Small;
            else if (size < 10f) r.gameObject.layer = Medium;
            else if (size < 25f) r.gameObject.layer = Large; // stretches of wall; towers of them fade into the fog
        }
    }
}
