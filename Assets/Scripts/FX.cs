using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Game-feel helpers: screen shake, hit-stop, debris, shockwave rings, floating damage numbers.
public static class FX
{
    public static float shake; // read by the camera; start one with Shake(), because only the runner makes it fade

    static FXRunner runner;
    static FXRunner Runner
    {
        get
        {
            if (runner == null)
            {
                var go = new GameObject("FXRunner");
                runner = go.AddComponent<FXRunner>();
            }
            return runner;
        }
    }

    public static void Shake(float amount) { shake = Mathf.Max(shake, amount); _ = Runner; }

    public static void HitStop(float seconds) { Runner.DoHitStop(seconds); }

    // Brief slow-motion (perfect dodge, boss kill). Stacks with hit-stop.
    public static void SlowMo(float realSeconds, float scale)
    {
        Runner.slowTimer = Mathf.Max(Runner.slowTimer, realSeconds);
        Runner.slowScale = scale;
    }

    // Hit / break debris. Glowing materials burst into streaking sparks; plain ones into dusty chips.
    // One pooled world-space particle system per material, so bursts cost no GameObjects.
    static readonly Dictionary<Material, ParticleSystem> burstPool = new Dictionary<Material, ParticleSystem>();

    public static void Shards(Vector3 pos, Material mat, int count, float force, float size = 0.12f)
    {
        if (mat == null) return;
        bool glow = mat.IsKeywordEnabled("_EMISSION");
        if (!burstPool.TryGetValue(mat, out var ps) || ps == null) burstPool[mat] = ps = MakeBurst(mat, glow);
        Color c;
        if (glow)
        {
            var e = mat.GetColor("_EmissionColor");
            float m = Mathf.Max(0.001f, Mathf.Max(e.r, Mathf.Max(e.g, e.b)));
            c = new Color(e.r / m, Mathf.Min(1f, e.g / m * 1.15f), e.b / m, 1f);
        }
        else c = mat.HasProperty("_Color") ? mat.color : Color.gray;

        int n = glow ? Mathf.CeilToInt(count * 1.6f) : count;
        var ep = new ParticleSystem.EmitParams();
        for (int i = 0; i < n; i++)
        {
            var dir = Random.insideUnitSphere; dir.y = Mathf.Abs(dir.y) + 0.4f;
            ep.position = pos + Random.insideUnitSphere * 0.25f;
            ep.velocity = dir.normalized * force * Random.Range(0.6f, 1.5f) * (glow ? 1.3f : 0.8f);
            ep.startSize = (glow ? size * 0.35f : size * 0.9f) * Random.Range(0.6f, 1.4f);
            ep.startLifetime = glow ? Random.Range(0.25f, 0.6f) : Random.Range(0.5f, 1f);
            ep.startColor = glow ? Color.Lerp(Color.white, c, Random.Range(0.4f, 1f)) : c * Random.Range(0.7f, 1.2f);
            ep.rotation = Random.Range(0f, 360f);
            ps.Emit(ep, 1);
        }
    }

    static ParticleSystem MakeBurst(Material src, bool glow)
    {
        var go = new GameObject("Burst_" + src.name);
        Object.DontDestroyOnLoad(go);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.playOnAwake = false; // looping so it keeps simulating Emit()ed particles forever
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = glow ? 0.9f : 1.6f;
        main.maxParticles = 600;
        var em = ps.emission; em.enabled = false;
        var sh = ps.shape; sh.enabled = false;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(glow ? new Color(1f, 0.55f, 0.3f) : Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(glow ? 0.8f : 0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, glow ? 0.3f : 0.6f));
        var lv = ps.limitVelocityOverLifetime; lv.enabled = true; lv.dampen = glow ? 0.08f : 0.15f; lv.limit = 30f;
        var coll = ps.collision; coll.enabled = true; coll.type = ParticleSystemCollisionType.Planes; coll.bounce = 0.3f; coll.dampen = 0.5f; coll.lifetimeLoss = 0.2f;
        var floor = new GameObject("Floor").transform; floor.SetParent(go.transform, false); floor.position = new Vector3(0, 0.02f, 0);
        coll.SetPlane(0, floor);
        var r = go.GetComponent<ParticleSystemRenderer>();
        var A = GameAssets.I;
        r.sharedMaterial = glow ? (A.ember != null ? A.ember : A.trail) : (A.mist != null ? A.mist : A.trail);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (glow) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.045f; r.lengthScale = 1.2f; }
        ps.Play();
        return ps;
    }

    static Mesh ringMesh;
    static Mesh RingMesh()
    {
        if (ringMesh != null) return ringMesh;
        const int n = 48;
        var v = new Vector3[n * 2]; var nr = new Vector3[n * 2]; var t = new int[n * 6];
        for (int i = 0; i < n; i++)
        {
            float a = i / (float)n * Mathf.PI * 2f;
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.5f;
            v[i * 2] = d * 0.9f; v[i * 2 + 1] = d; nr[i * 2] = nr[i * 2 + 1] = Vector3.up;
            int p = i * 2, q = (i + 1) % n * 2;
            t[i * 6] = p; t[i * 6 + 1] = q; t[i * 6 + 2] = p + 1; t[i * 6 + 3] = p + 1; t[i * 6 + 4] = q; t[i * 6 + 5] = q + 1;
        }
        ringMesh = new Mesh { name = "ShockRing", vertices = v, normals = nr, triangles = t };
        return ringMesh;
    }

    public static void Ring(Vector3 pos, Material mat, float radius, float duration)
    {
        if (mat == null) return;
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.position = new Vector3(pos.x, 0.05f, pos.z);
        g.GetComponent<MeshFilter>().sharedMesh = RingMesh(); // a thin shockwave band, not a solid disc
        g.GetComponent<Renderer>().sharedMaterial = mat;
        g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var r = g.AddComponent<ExpandingRing>();
        r.radius = radius; r.duration = duration;
    }

    public static bool showNumbers = false; // floating numbers break the weight of a fight; health bars show the damage instead

    public static void DamageNumber(Vector3 pos, float amount, bool onPlayer)
    {
        if (!showNumbers) return;
        Runner.numbers.Add(new FXRunner.Number
        {
            pos = pos + Random.insideUnitSphere * 0.3f,
            text = Mathf.RoundToInt(amount).ToString(),
            color = onPlayer ? new Color(1f, 0.3f, 0.3f) : (amount >= 30 ? new Color(1f, 0.75f, 0.2f) : Color.white),
            big = amount >= 30,
            t = 0f
        });
    }
}

public class FXRunner : MonoBehaviour
{
    public struct Number { public Vector3 pos; public string text; public Color color; public bool big; public float t; }
    public readonly List<Number> numbers = new List<Number>();
    public float slowTimer, slowScale = 1f;
    bool stopping;
    GUIStyle style;

    public void DoHitStop(float seconds)
    {
        if (!stopping) StartCoroutine(HitStopRoutine(seconds));
    }

    IEnumerator HitStopRoutine(float seconds)
    {
        stopping = true;
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(seconds);
        if (Time.timeScale > 0f) Time.timeScale = slowTimer > 0f ? slowScale : 1f;
        stopping = false;
    }

    void Update()
    {
        FX.shake = Mathf.MoveTowards(FX.shake, 0f, Time.unscaledDeltaTime * 2.5f);
        if (slowTimer > 0f)
        {
            slowTimer -= Time.unscaledDeltaTime;
            if (!stopping && Time.timeScale > 0f) Time.timeScale = slowTimer > 0f ? slowScale : 1f;
        }
        for (int i = numbers.Count - 1; i >= 0; i--)
        {
            var n = numbers[i];
            n.t += Time.unscaledDeltaTime;
            n.pos += Vector3.up * Time.unscaledDeltaTime * 1.2f;
            if (n.t > 0.9f) numbers.RemoveAt(i); else numbers[i] = n;
        }
    }

    void OnGUI()
    {
        var cam = Camera.main;
        if (cam == null) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        }
        foreach (var n in numbers)
        {
            var sp = GraphicsLevel.ScreenPoint(cam, n.pos);
            if (sp.z < 0) continue;
            style.fontSize = n.big ? 30 : 22;
            float a = 1f - Mathf.Clamp01((n.t - 0.5f) / 0.4f);
            var rect = new Rect(sp.x - 60, Screen.height - sp.y - 20, 120, 40);
            GUI.color = new Color(0, 0, 0, a * 0.8f);
            GUI.Label(new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height), n.text, style);
            GUI.color = new Color(n.color.r, n.color.g, n.color.b, a);
            GUI.Label(rect, n.text, style);
        }
        GUI.color = Color.white;
    }
}

public class Shard : MonoBehaviour
{
    public Vector3 velocity;
    float life;
    Vector3 spin;
    Vector3 startScale;

    void Start()
    {
        spin = Random.insideUnitSphere * 720f;
        startScale = transform.localScale;
        life = Random.Range(0.6f, 1.1f);
    }

    void Update()
    {
        velocity += Physics.gravity * Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        if (transform.position.y < 0.05f)
        {
            transform.position = new Vector3(transform.position.x, 0.05f, transform.position.z);
            velocity = new Vector3(velocity.x * 0.5f, -velocity.y * 0.3f, velocity.z * 0.5f);
        }
        transform.Rotate(spin * Time.deltaTime);
        life -= Time.deltaTime;
        transform.localScale = startScale * Mathf.Clamp01(life * 3f);
        if (life <= 0f) Destroy(gameObject);
    }
}

public class ExpandingRing : MonoBehaviour
{
    public float radius = 4f;
    public float duration = 0.4f;
    float t;

    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / duration);
        float r = Mathf.Lerp(0.3f, radius, 1f - (1f - k) * (1f - k));
        float h = Mathf.Lerp(0.08f, 0.01f, k);
        transform.localScale = new Vector3(r * 2f, h, r * 2f);
        if (t >= duration) Destroy(gameObject);
    }
}
