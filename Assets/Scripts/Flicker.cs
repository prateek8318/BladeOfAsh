using UnityEngine;

// A point light that flickers (amount 0 = steady), fades out with distance and casts shadows only up close.
// Every lit object is drawn again for each light that reaches it, so far-away lights are worth switching off.
public class Flicker : MonoBehaviour
{
    public float baseIntensity = 2.5f;
    public float amount = 0.6f;
    public static bool limitRange = true; // Bench switches this off to compare
    Light l;
    float seed;
    LightShadows shadows;
    Transform cam;

    void Awake() { l = GetComponent<Light>(); seed = Random.value * 100f; if (l != null) shadows = l.shadows; }

    void Update()
    {
        if (l == null) return;
        float fade = 1f;
        if (cam == null) { var c = Camera.main; if (c != null) cam = c.transform; }
        if (cam != null && limitRange)
        {
            float d = Vector3.Distance(cam.position, transform.position) - l.range;
            float max = GraphicsLevel.LightRange;
            fade = Mathf.Clamp01((max - d) / 10f);
            l.shadows = d < GraphicsLevel.LightShadowRange ? shadows : LightShadows.None;
        }
        else l.shadows = shadows;
        l.enabled = fade > 0f;
        if (l.enabled) l.intensity = fade * (baseIntensity + (Mathf.PerlinNoise(seed, Time.time * 6f) - 0.5f) * 2f * amount);
    }
}
