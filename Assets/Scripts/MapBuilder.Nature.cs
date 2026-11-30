using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Everything that grows or flows: rolling terrain with river gorges, branching trees, pines,
// bushes, grass and ivy. Trees share a few instanced meshes; grass and ivy are batched by cell.
public static partial class MapBuilder
{
    class Flora { public Color leafA, leafB, grassA, grassB, groundA, groundB, rock, water; public float pine, dead, grass = 1f; }
    static Flora flora;

    // Good camera spots (position, look-at), used by AutoTest -vista.
    public static readonly List<(Vector3 pos, Vector3 look)> Vistas = new List<(Vector3, Vector3)>();

    static void BeginNature(int map)
    {
        Vistas.Clear();
        nrnd = new System.Random(900 + map * 17);
        cards.Clear(); bridges.Clear();
        Color C(float r, float g, float b) => new Color(r, g, b);
        flora = map switch
        {
            // snow-dusted pines
            1 => new Flora { leafA = C(.40f, .52f, .46f), leafB = C(.74f, .82f, .86f), grassA = C(.66f, .72f, .68f), grassB = C(.86f, .9f, .94f), groundA = C(.9f, .94f, 1f), groundB = C(.78f, .85f, .95f), rock = C(.62f, .67f, .75f), water = C(.16f, .36f, .46f), pine = 0.8f, dead = 0.15f, grass = 0.45f },
            // wind-bitten highland heather
            2 => new Flora { leafA = C(.34f, .42f, .40f), leafB = C(.50f, .44f, .58f), grassA = C(.40f, .48f, .42f), grassB = C(.55f, .48f, .62f), groundA = C(.31f, .38f, .30f), groundB = C(.42f, .40f, .40f), rock = C(.44f, .45f, .48f), water = C(.14f, .2f, .32f), pine = 0.3f, dead = 0.5f, grass = 0.7f },
            // the abandoned capital, overgrown and green
            3 => new Flora { leafA = C(.27f, .40f, .17f), leafB = C(.45f, .50f, .23f), grassA = C(.34f, .44f, .2f), grassB = C(.52f, .53f, .29f), groundA = C(.35f, .42f, .22f), groundB = C(.52f, .49f, .32f), rock = C(.66f, .62f, .55f), water = C(.12f, .31f, .33f), pine = 0.2f, dead = 0.1f },
            // sacred golden groves
            4 => new Flora { leafA = C(.86f, .60f, .16f), leafB = C(.98f, .80f, .34f), grassA = C(.66f, .56f, .22f), grassB = C(.84f, .70f, .34f), groundA = C(.36f, .42f, .22f), groundB = C(.54f, .49f, .28f), rock = C(.58f, .53f, .46f), water = C(.34f, .28f, .12f), pine = 0f, dead = 0.1f },
            // late-autumn hills around the colosseum
            _ => new Flora { leafA = C(.74f, .36f, .12f), leafB = C(.84f, .60f, .20f), grassA = C(.56f, .52f, .24f), grassB = C(.72f, .60f, .32f), groundA = C(.42f, .43f, .25f), groundB = C(.58f, .48f, .34f), rock = C(.66f, .56f, .47f), water = C(.16f, .28f, .3f), pine = 0.15f, dead = 0.25f },
        };
        var A = GameAssets.I;
        void Tint(Material m, Color a, Color b) { if (m != null) { m.SetColor("_Color", a); m.SetColor("_Color2", b); } }
        Tint(A.leaves, flora.leafA, flora.leafB);
        Tint(A.needles, map == 1 ? flora.leafA : Color.Lerp(flora.leafA, new Color(.2f, .36f, .2f), 0.75f), map == 1 ? flora.leafB : new Color(.32f, .46f, .26f));
        Tint(A.grass, flora.grassA, flora.grassB);
        Tint(A.ivy, map == 1 ? flora.leafA : new Color(.26f, .4f, .16f), map == 0 || map == 4 ? flora.leafA : flora.leafB);
        Tint(A.terrain, flora.groundA, flora.groundB);
        A.terrain.SetColor("_RockColor", flora.rock);
        A.water.SetColor("_Color", flora.water);
    }

    // ================================================================ card batches (grass, ivy)
    class Cards { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(); public List<Color> c = new List<Color>(); public List<int> t = new List<int>(); }
    static readonly Dictionary<(Material, int, int), Cards> cards = new Dictionary<(Material, int, int), Cards>();

    static void Card(Cards b, Vector3 foot, Vector3 side, Vector3 up, Vector3 normal, float shade, float swayFoot, float swayTop)
    {
        int i = b.v.Count;
        b.v.Add(foot - side * 0.5f); b.v.Add(foot + side * 0.5f); b.v.Add(foot - side * 0.5f + up); b.v.Add(foot + side * 0.5f + up);
        b.uv.Add(new Vector2(0, 0)); b.uv.Add(new Vector2(1, 0)); b.uv.Add(new Vector2(0, 1)); b.uv.Add(new Vector2(1, 1));
        for (int k = 0; k < 4; k++) { b.n.Add(normal); b.c.Add(new Color(shade, shade, shade, k < 2 ? swayFoot : swayTop)); }
        b.t.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
    }

    static Mesh ToMesh(Cards b, string name)
    {
        var m = new Mesh { name = name, indexFormat = b.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        m.SetVertices(b.v); m.SetNormals(b.n); m.SetUVs(0, b.uv); m.SetColors(b.c); m.SetTriangles(b.t, 0);
        m.RecalculateBounds();
        return m;
    }

    static Cards CardsAt(Material m, Vector3 p)
    {
        var key = (m, Mathf.FloorToInt(p.x / 24f), Mathf.FloorToInt(p.z / 24f));
        if (!cards.TryGetValue(key, out var b)) cards[key] = b = new Cards();
        return b;
    }

    static void GrassTuft(Vector3 p, float h)
    {
        if (GameAssets.I.grass == null || !Chance(flora.grass)) return;
        var b = CardsAt(GameAssets.I.grass, p);
        float a = N(0f, 180f), shade = N(0.8f, 1.1f);
        for (int k = 0; k < 2; k++)
            Card(b, p + Vector3.down * 0.03f, Quaternion.Euler(0, a + k * 90f, 0) * Vector3.right * h * 1.3f, Vector3.up * h, Vector3.up, shade, 0f, 0.6f);
    }

    // Creeper climbing a wall face whose surface normal is `outward`.
    static void Ivy(Vector3 foot, Vector3 outward, float width, float height, int count)
    {
        if (GameAssets.I.ivy == null) return;
        var b = CardsAt(GameAssets.I.ivy, foot);
        var side = Vector3.Cross(Vector3.up, outward).normalized;
        for (int i = 0; i < count; i++)
        {
            float s = N(1.3f, 2.1f);
            var p = foot + side * N(-0.5f, 0.5f) * width + Vector3.up * Mathf.Max(0f, N(-0.1f, 1f) * (height - s)) + outward * N(0.05f, 0.16f);
            var tilt = Quaternion.AngleAxis(N(-18f, 18f), outward);
            Card(b, p, tilt * side * s, tilt * Vector3.up * s, (outward + Vector3.up * 0.4f).normalized, N(0.75f, 1.05f), 0.1f, 0.3f);
        }
    }

    static void EndNature()
    {
        foreach (var kv in cards)
        {
            var go = new GameObject("Cards_" + kv.Key.Item1.name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = ToMesh(kv.Value, "Cards");
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = kv.Key.Item1;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        cards.Clear();
    }

    // Soft drifting cloud tops below a summit.
    static void CloudSea(float y)
    {
        var A = GameAssets.I;
        if (A.mist == null) return;
        var go = new GameObject("CloudSea");
        go.transform.SetParent(root, false);
        go.transform.position = Vector3.up * y;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.prewarm = true; main.duration = 40f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(30f, 45f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(35f, 70f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(0.82f, 0.82f, 0.93f, 0.5f);
        main.maxParticles = 130;
        var em = ps.emission; em.rateOverTime = 3.2f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(330f, 9f, 330f);
        var vel = ps.velocityOverLifetime; vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(0.6f, 1.2f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = A.mist; r.maxParticleSize = 3f;
        r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        r.shadowCastingMode = ShadowCastingMode.Off;
        ps.Play();
    }

    // ================================================================ trees
    class TreeMesh { public Mesh wood, leaf; }
    static readonly Dictionary<string, TreeMesh> treeCache = new Dictionary<string, TreeMesh>();

    static void Tube(Cards w, Vector3 a, Vector3 b, float ra, float rb, float v0)
    {
        const int sides = 6;
        var d = (b - a).normalized;
        var x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        var y = Vector3.Cross(d, x);
        int i = w.v.Count;
        float len = Vector3.Distance(a, b);
        for (int ring = 0; ring < 2; ring++)
            for (int k = 0; k <= sides; k++)
            {
                float ang = k / (float)sides * Mathf.PI * 2f;
                var n = x * Mathf.Cos(ang) + y * Mathf.Sin(ang);
                w.v.Add((ring == 0 ? a : b) + n * (ring == 0 ? ra : rb));
                w.n.Add(n); w.c.Add(Color.white);
                w.uv.Add(new Vector2((v0 + ring * len) * 0.35f, k / (float)sides));
            }
        for (int k = 0; k < sides; k++)
        {
            int p = i + k, q = p + sides + 1;
            w.t.AddRange(new[] { p, p + 1, q, p + 1, q + 1, q });
        }
    }

    static TreeMesh GetTree(string kind, int variant)
    {
        string key = kind + variant;
        if (treeCache.TryGetValue(key, out var tm) && tm.wood != null) return tm;
        var rr = new System.Random(key.Length * 100 + variant * 37 + kind[0]);
        float T(float a, float b) => a + (float)rr.NextDouble() * (b - a);
        Cards wood = new Cards(), leaf = new Cards();

        if (kind == "pine")
        {
            float h = 9f;
            Tube(wood, Vector3.down * 0.4f, Vector3.up * h * 0.5f, 0.3f, 0.19f, 0f);
            Tube(wood, Vector3.up * h * 0.5f, Vector3.up * h, 0.19f, 0.03f, h * 0.5f);
            for (int ring = 0; ring < 11; ring++)
            {
                float k = ring / 10f, y = Mathf.Lerp(1.5f, h - 0.5f, k), len = Mathf.Lerp(2.9f, 0.7f, k);
                int n = ring > 8 ? 5 : 7;
                for (int i = 0; i < n; i++)
                {
                    var q = Quaternion.Euler(0, (i + T(-0.25f, 0.25f)) * 360f / n + ring * 31f, 0);
                    var outv = q * new Vector3(0, Mathf.Lerp(-0.38f, 0.25f, k) + T(-0.08f, 0.08f), 1f).normalized;
                    Card(leaf, Vector3.up * (y + T(-0.15f, 0.15f)), q * Vector3.right * len * 0.85f, outv * len, (Vector3.up * 1.2f + q * Vector3.forward * 0.6f).normalized, Mathf.Lerp(0.72f, 1.05f, k), 0.05f, 0.5f);
                }
            }
        }
        else
        {
            bool bare = kind == "dead";
            var crown = new Vector3(0, 5.2f, 0);
            void Grow(Vector3 p, Vector3 d, float len, float rad, int depth)
            {
                const int segs = 3;
                for (int s = 0; s < segs; s++)
                {
                    var q = p + d * (len / segs);
                    float r1 = Mathf.Lerp(rad, rad * 0.62f, (s + 1f) / segs);
                    Tube(wood, p, q, Mathf.Lerp(rad, rad * 0.62f, s / (float)segs), r1, len * s / segs);
                    p = q;
                    d = (d + new Vector3(T(-1, 1), T(-0.3f, 0.6f), T(-1, 1)) * (bare ? 0.3f : 0.17f)).normalized;
                }
                if (!bare && depth >= 2)
                    for (int i = 0; i < (depth == 3 ? 4 : 2); i++)
                    {
                        var c = p + new Vector3(T(-1, 1), T(-0.7f, 0.8f), T(-1, 1)) * 0.6f;
                        var rot = Quaternion.Euler(T(0, 360), T(0, 360), T(0, 360));
                        float size = T(1.7f, 2.4f);
                        var outn = ((c - crown).normalized + Vector3.up * 0.35f).normalized;
                        float shade = Mathf.Lerp(0.6f, 1.08f, Mathf.Clamp01((c - crown).magnitude / 3.2f + (c.y - crown.y) * 0.08f));
                        Card(leaf, c - rot * Vector3.up * size * 0.5f, rot * Vector3.right * size, rot * Vector3.up * size, outn, shade, 0.5f, 0.5f);
                    }
                if (depth == 3) return;
                int kids = depth == 0 ? 5 : 3;
                float start = T(0, 360);
                for (int i = 0; i < kids; i++)
                {
                    var side = Quaternion.AngleAxis(start + i * 360f / kids + T(-20, 20), d) * Vector3.Cross(d, Mathf.Abs(d.x) < 0.8f ? Vector3.right : Vector3.forward).normalized;
                    Grow(p, (d * T(0.55f, 0.95f) + side * T(0.6f, 0.95f) + Vector3.up * 0.15f).normalized, len * T(0.58f, 0.74f), rad * 0.5f, depth + 1);
                }
            }
            // flared roots
            for (int i = 0; i < 5; i++)
            {
                var o = Quaternion.Euler(0, i * 72f + T(-15, 15), 0) * Vector3.forward;
                Tube(wood, o * 0.85f + Vector3.down * 0.25f, Vector3.up * 0.75f + o * 0.08f, 0.1f, 0.26f, 0f);
            }
            Grow(Vector3.down * 0.3f, new Vector3(T(-0.12f, 0.12f), 1f, T(-0.12f, 0.12f)).normalized, 3.2f, 0.4f, 0);
        }

        tm = new TreeMesh { wood = ToMesh(wood, "TreeWood") };
        tm.wood.RecalculateTangents();
        if (leaf.v.Count > 0) tm.leaf = ToMesh(leaf, "TreeLeaves");
        treeCache[key] = tm;
        return tm;
    }

    static void PlantTree(Vector3 pos, float scale, bool shadows = true)
    {
        var A = GameAssets.I;
        if (A.leaves == null) return;
        string kind = Chance(flora.dead) ? "dead" : Chance(flora.pine) ? "pine" : "broad";
        var tm = GetTree(kind, nrnd.Next(3));
        var go = new GameObject("Tree");
        go.transform.SetParent(root, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(N(-3f, 3f), N(0f, 360f), N(-3f, 3f)));
        go.transform.localScale = Vector3.one * scale;
        var wood = WeaponMesh.Add(null, go.transform, tm.wood, A.treeBark, Vector3.zero, default, false, "Wood");
        wood.GetComponent<Renderer>().shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        if (tm.leaf == null) return;
        var leaf = WeaponMesh.Add(null, go.transform, tm.leaf, kind == "pine" ? A.needles : A.leaves, Vector3.zero, default, false, "Leaves");
        leaf.GetComponent<Renderer>().shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
    }

    static Mesh bushMesh;
    static void Bush(Vector3 pos, float size)
    {
        var A = GameAssets.I;
        if (A.leaves == null) return;
        if (bushMesh == null)
        {
            var b = new Cards(); var rr = new System.Random(5);
            float T(float x, float y) => x + (float)rr.NextDouble() * (y - x);
            for (int i = 0; i < 26; i++)
            {
                var c = Quaternion.Euler(-T(5, 85), T(0, 360), 0) * Vector3.forward * T(0.35f, 0.75f);
                var rot = Quaternion.Euler(T(0, 360), T(0, 360), T(0, 360));
                float s = T(0.8f, 1.15f);
                Card(b, c - rot * Vector3.up * s * 0.5f, rot * Vector3.right * s, rot * Vector3.up * s, (c.normalized + Vector3.up * 0.4f).normalized, Mathf.Lerp(0.6f, 1.05f, c.y), 0.15f, 0.25f);
            }
            bushMesh = ToMesh(b, "Bush");
        }
        var t = WeaponMesh.Add(null, root, bushMesh, A.leaves, pos, new Vector3(0, N(0, 360), 0), false, "Bush");
        t.localScale = new Vector3(N(0.9f, 1.3f), N(0.8f, 1.1f), N(0.9f, 1.3f)) * size;
    }

    // ================================================================ terrain
    struct BridgeSpan { public Vector3 mid, along; public float len; public int index; }
    static readonly List<BridgeSpan> bridges = new List<BridgeSpan>();
    const float WaterY = -7.4f;

    static float Hills(float x, float z, float d)
    {
        float roll = Mathf.PerlinNoise(x * 0.021f + 40f, z * 0.021f + 70f);
        float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.011f + 11f, z * 0.011f + 23f) * 2f - 1f);
        float crag = Mathf.PerlinNoise(x * 0.07f + 5f, z * 0.07f + 9f);
        float near = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - 3f) / 34f)), far = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - 60f) / 120f));
        return -0.12f + near * (roll * 7f + crag * 1.6f - 1f) + far * (4f + ridge * ridge * 46f + crag * 11f + Mathf.PerlinNoise(x * 0.16f, z * 0.16f) * 3.5f);
    }

    static float SegDist(Vector3 p, Vector3 a, Vector3 b)
    {
        var ab = b - a; ab.y = 0; var ap = p - a; ap.y = 0;
        return (ap - ab * Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(0.01f, ab.sqrMagnitude))).magnitude;
    }

    static void TerrainMesh(string name, Bounds area, float step, System.Func<float, float, float> height)
    {
        int nx = Mathf.CeilToInt(area.size.x / step) + 1, nz = Mathf.CeilToInt(area.size.z / step) + 1;
        var v = new Vector3[nx * nz]; var t = new int[(nx - 1) * (nz - 1) * 6];
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                float x = area.min.x + i * step, z = area.min.z + j * step;
                v[j * nx + i] = new Vector3(x, height(x, z), z);
            }
        int k = 0;
        for (int j = 0; j < nz - 1; j++)
            for (int i = 0; i < nx - 1; i++)
            {
                int a = j * nx + i, b = a + 1, c = a + nx, d = c + 1;
                t[k++] = a; t[k++] = c; t[k++] = b; t[k++] = b; t[k++] = c; t[k++] = d;
            }
        var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32, vertices = v, triangles = t };
        m.RecalculateNormals(); m.RecalculateBounds();
        var holder = new GameObject(name);
        holder.transform.SetParent(root, false);
        var go = WeaponMesh.Add(null, holder.transform, m, GameAssets.I.terrain, Vector3.zero, default, false, name);
        go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    // Hills, river gorges and woodland around the whole journey path.
    static void JourneyLand(List<Vector3> centers, List<float> radii)
    {
        var bounds = new Bounds(centers[0], Vector3.zero);
        foreach (var c in centers) bounds.Encapsulate(c);
        bounds.Expand(new Vector3(340f, 0, 340f));

        float PathDist(Vector3 p, int skip = -1)
        {
            float d = float.MaxValue;
            for (int i = 0; i < centers.Count; i++)
            {
                d = Mathf.Min(d, Vector3.Distance(new Vector3(p.x, 0, p.z), centers[i]) - radii[i] - 5f);
                if (i < centers.Count - 1 && i != skip) d = Mathf.Min(d, SegDist(p, centers[i], centers[i + 1]) - 8f);
            }
            return d;
        }
        float Height(float x, float z)
        {
            var p = new Vector3(x, 0, z);
            float h = Hills(x, z, PathDist(p));
            foreach (var b in bridges)
            {
                var rel = p - b.mid;
                float u = Mathf.Abs(Vector3.Dot(rel, b.along)), w = (rel - b.along * Vector3.Dot(rel, b.along)).magnitude;
                float carve = (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u / b.len - 0.2f) / 0.3f)))
                            * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((w - 40f) / 35f)))
                            * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(PathDist(p, b.index) / 7f));
                h = Mathf.Lerp(h, -11.5f, carve);
            }
            return h;
        }

        foreach (var b in bridges)
        {
            var side = Vector3.Cross(Vector3.up, b.along);
            Vistas.Add((b.mid + side * 30f + Vector3.up * 5f - b.along * 8f, b.mid + Vector3.down * 2.5f));
            Vistas.Add((b.mid - b.along * (b.len * 0.5f - 4f) + side * 1.2f + Vector3.up * 2.6f, b.mid + Vector3.up * 0.6f));
        }
        Vistas.Add(((centers[2] + centers[3]) * 0.5f + Vector3.up * 2.4f, centers[3] + Vector3.up * 4f));
        Vistas.Add((centers[0] + new Vector3(-30f, 26f, -34f), centers[1]));
        Vistas.Add((new Vector3(0f, 3f, -22f), new Vector3(0f, 9f, 30f)));
        TerrainMesh("JourneyLand", bounds, 3f, Height);
        var water = Deco(PrimitiveType.Cube, root, new Vector3(bounds.center.x, WaterY - 0.5f, bounds.center.z), new Vector3(bounds.size.x, 1f, bounds.size.z), GameAssets.I.water);
        water.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        water.gameObject.AddComponent<RiverFlow>();

        int planted = 0;
        for (int tries = 0; tries < 3200 && planted < 320; tries++)
        {
            float x = N(bounds.min.x + 90f, bounds.max.x - 90f), z = N(bounds.min.z + 90f, bounds.max.z - 90f);
            float d = PathDist(new Vector3(x, 0, z));
            if (d < 2.5f || d > 62f || Mathf.PerlinNoise(x * 0.05f, z * 0.05f) < 0.36f) continue;
            float y = Height(x, z);
            if (y < -1f) continue;
            PlantTree(new Vector3(x, y, z), N(0.8f, 1.5f), d < 24f);
            planted++;
            if (d < 20f && Chance(0.5f)) { float bx = x + N(-2.5f, 2.5f), bz = z + N(-2.5f, 2.5f); Bush(new Vector3(bx, Height(bx, bz), bz), N(0.7f, 1.4f)); }
        }
        for (int i = 0; i < 90; i++)
        {
            float x = N(bounds.min.x + 100f, bounds.max.x - 100f), z = N(bounds.min.z + 100f, bounds.max.z - 100f);
            float d = PathDist(new Vector3(x, 0, z));
            if (d > 2f && d < 40f) Boulder(new Vector3(x, Height(x, z), z), N(0.6f, 2.4f), theme.wall2);
        }
    }

    // Growth inside a battleground: grass round the rim and between the flags, bushes and ivy by the walls.
    static void AreaGrowth(Vector3 center, float r, System.Func<Vector3, bool> inGap)
    {
        for (int i = 0; i < 190; i++)
        {
            float a = N(0f, 360f), k = Mathf.Sqrt(N(0f, 1f));
            if (k < 0.6f && Chance(0.75f)) continue;
            GrassTuft(center + Quaternion.Euler(0, a, 0) * Vector3.forward * (r - 0.4f) * k, N(0.3f, 0.75f));
        }
        for (int i = 0; i < 7; i++)
        {
            var dir = Quaternion.Euler(0, N(0f, 360f), 0) * Vector3.forward;
            if (!inGap(dir)) Bush(center + dir * (r - 0.7f), N(0.6f, 1.1f));
        }
    }

    // The land, forest and fortress around a boss arena at the origin.
    static void ArenaLand(int map)
    {
        var A = GameAssets.I;
        if (map == 2) // a mountain range far below the floating summit
            TerrainMesh("ArenaLand", new Bounds(Vector3.zero, new Vector3(640f, 0, 640f)), 6f, (x, z) =>
                -62f + Hills(x * 0.9f, z * 0.9f, Mathf.Sqrt(x * x + z * z) - 40f) * 1.5f);
        if (map == 2 || map == 4)
        {
            // floating summit / buried altar: only what clings to the edge
            float rim = map == 2 ? 26.5f : 26f;
            for (int i = 0; i < 9; i++) PlantTree(Polar((i + N(-0.2f, 0.2f)) / 9f * Mathf.PI * 2f, rim), N(0.55f, 0.85f));
            for (int i = 0; i < 260; i++) GrassTuft(Polar(N(0f, 6.283f), N(21f, 27f)), N(0.3f, 0.7f));
            for (int i = 0; i < 14; i++) Boulder(Polar(N(0f, 6.283f), N(26.5f, 28f)), N(0.5f, 1.2f), A.obsidian);
            return;
        }

        TerrainMesh("ArenaLand", new Bounds(Vector3.zero, new Vector3(440f, 0, 440f)), 4f, (x, z) =>
        {
            float d = Mathf.Sqrt(x * x + z * z) - 58f;
            return d < 0f ? -0.3f + Mathf.Clamp01((d + 14f) / 14f) * 0.35f : Hills(x, z, d + 3f) + 0.15f;
        });
        var m = map == 1 ? A.frostStone : map == 3 ? A.stone : A.darkStone;
        var trim = map == 1 ? A.stormStone : map == 3 ? A.darkStone : A.stone;
        FortressSkyline(m, trim, map == 3 ? 47f : 43f, new Vector3(map == 3 ? -34f : 0f, 0f, 78f));

        for (int i = 0; i < 80; i++)
        {
            float a = N(0f, 6.283f), r = N(49f, 100f);
            var p = Polar(a, r);
            if (p.z > 58f && Mathf.Abs(p.x) < 50f) continue; // keep the view of the keep
            p.y = r < 58f ? 0f : Hills(p.x, p.z, r - 55f);
            PlantTree(p, N(1f, 1.9f), false);
        }
        for (int i = 0; i < 420; i++)
        {
            var p = Polar(N(0f, 6.283f), N(16f, 28.8f));
            if (p.magnitude > 22f || Chance(0.2f)) GrassTuft(p, N(0.3f, 0.8f));
        }
        for (int i = 0; i < 22; i++) Bush(Polar(N(0f, 6.283f), N(26.5f, 28.6f)), N(0.6f, 1.2f));
        for (int i = 0; i < 8; i++) PlantTree(Polar((i + N(0.1f, 0.5f)) / 8f * Mathf.PI * 2f, N(27f, 28.3f)), N(0.6f, 0.9f));
        for (int i = 0; i < 12; i++) Boulder(Polar(N(0f, 6.283f), N(25.5f, 28f)), N(0.4f, 1f), trim);
        if (map != 3)
            for (int i = 0; i < 26; i++)
            {
                float a = (i + N(-0.3f, 0.3f)) / 26f * Mathf.PI * 2f;
                Ivy(Polar(a, map == 1 ? 30f : 29.6f), -Polar(a, 1f), 5f, N(3f, 7f), 10);
            }
    }
}

// Slowly scrolls the ripples on the river.
public class RiverFlow : MonoBehaviour
{
    Material m;
    void Start()
    {
        m = GetComponent<Renderer>().material;
        m.mainTextureScale = new Vector2(transform.localScale.x, transform.localScale.z) / 9f;
    }
    void Update() { m.mainTextureOffset = new Vector2(Time.time * 0.03f, Time.time * 0.05f); }
    void OnDestroy() { if (m != null) Destroy(m); }
}
