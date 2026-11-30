using UnityEngine;

// Renders the 3D scene at a lower resolution and stretches it over the window. Menus and the HUD are
// drawn afterwards, so text stays sharp. Lives on a second camera that draws nothing itself.
public class RenderScale : MonoBehaviour
{
    Camera scene, self;
    RenderTexture rt;

    // Automatic part of the scale: steps down when the game runs slowly and back up when there is time to spare.
    public static float Auto = 1f;
    public static float Fixed; // AutoTest -scale <0-1>: hold one scale to compare
    const float MinAuto = 0.6f;
    float sum, wait = 4f, raiseDelay = 4f; int count;

    void Adapt()
    {
        float dt = Time.unscaledDeltaTime;
        if (!Application.isFocused || dt > 0.5f) { sum = 0f; count = 0; return; } // loading, or not on screen
        wait -= dt; sum += dt; count++;
        if (sum < 1f) return;
        float avg = sum / count; sum = 0f; count = 0;
        if (wait > 0f) return;
        if (avg > 0.029f && Auto > MinAuto)
        {
            Auto = Mathf.Max(MinAuto, Auto - 0.1f); wait = 1f;
            raiseDelay = Mathf.Min(60f, raiseDelay * 2f); // each step down makes the next step up slower, so it settles
        }
        else if (avg < 0.0185f && Auto < 1f) { Auto = Mathf.Min(1f, Auto + 0.1f); wait = raiseDelay; }
    }

    public static void Ensure(Camera sceneCam)
    {
        if (FindAnyObjectByType<RenderScale>() != null) return;
        var go = new GameObject("RenderScale");
        var c = go.AddComponent<Camera>();
        c.cullingMask = 0; c.clearFlags = CameraClearFlags.Nothing; c.depth = sceneCam.depth + 1;
        c.allowHDR = false; c.allowMSAA = false; c.useOcclusionCulling = false;
        c.enabled = false;
        var rs = go.AddComponent<RenderScale>();
        rs.self = c; rs.scene = sceneCam;
    }

    void Update()
    {
        if (scene == null || Bench.Running) return;
        if (Fixed <= 0f) Adapt();
        float k = Fixed > 0f ? Fixed : Mathf.Max(0.35f, GraphicsLevel.ScaleFor(Screen.height) * Auto);
        bool scaled = k < 0.99f;
        int w = Mathf.Max(16, Mathf.RoundToInt(Screen.width * k)), h = Mathf.Max(16, Mathf.RoundToInt(Screen.height * k));
        if (rt != null && (!scaled || rt.width != w || rt.height != h)) Free();
        if (scaled && rt == null)
        {
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear, name = "Scene" };
            scene.targetTexture = rt;
        }
        self.enabled = scaled;
    }

    void Free()
    {
        if (scene != null && scene.targetTexture == rt) scene.targetTexture = null;
        rt.Release(); Destroy(rt); rt = null;
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst) => Graphics.Blit(rt != null ? rt : src, dst);

    void OnDestroy() { if (rt != null) Free(); }
}
