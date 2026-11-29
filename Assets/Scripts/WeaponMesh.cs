using System.Collections.Generic;
using UnityEngine;

// Procedural weapon geometry. Every piece is a "loft": a list of cross-section rings placed along +Z.
// Hard-edged lofts duplicate vertices per face (crisp bevels that catch light like forged steel);
// smooth lofts share them (grips, pommels). UV.x runs along the length, UV.y around the section,
// so the brushed-steel texture streaks along the blade. Meshes are cached by key.
public static class WeaponMesh
{
    public struct Ring
    {
        public float z;
        public Vector2 offset;
        public Vector2[] pts;
        public Ring(float z, Vector2[] pts, Vector2 offset = default) { this.z = z; this.pts = pts; this.offset = offset; }
    }

    static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

    public static Mesh Loft(string key, List<Ring> rings, bool smooth, bool capStart = true, bool capEnd = true)
    {
        if (cache.TryGetValue(key, out var cached) && cached != null) return cached;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        int n = rings[0].pts.Length;
        float zMin = rings[0].z, zLen = Mathf.Max(0.001f, rings[rings.Count - 1].z - zMin);
        Vector3 P(int r, int k) { var R = rings[r]; var p = R.pts[k % n] + R.offset; return new Vector3(p.x, p.y, R.z); }

        if (smooth)
        {
            for (int r = 0; r < rings.Count; r++)
                for (int k = 0; k <= n; k++) { v.Add(P(r, k)); uv.Add(new Vector2((rings[r].z - zMin) / zLen, (float)k / n)); }
            for (int r = 0; r < rings.Count - 1; r++)
                for (int k = 0; k < n; k++)
                {
                    int a = r * (n + 1) + k, b = a + 1, c = a + (n + 1), d = c + 1;
                    tri.AddRange(new[] { a, b, c, b, d, c });
                }
        }
        else
        {
            for (int k = 0; k < n; k++)          // one strip per face so edges stay sharp
                for (int r = 0; r < rings.Count - 1; r++)
                {
                    int i = v.Count;
                    v.Add(P(r, k)); v.Add(P(r, k + 1)); v.Add(P(r + 1, k)); v.Add(P(r + 1, k + 1));
                    float u0 = (rings[r].z - zMin) / zLen, u1 = (rings[r + 1].z - zMin) / zLen;
                    uv.Add(new Vector2(u0, (float)k / n)); uv.Add(new Vector2(u0, (k + 1f) / n));
                    uv.Add(new Vector2(u1, (float)k / n)); uv.Add(new Vector2(u1, (k + 1f) / n));
                    tri.AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2 });
                }
        }
        if (capStart) Cap(rings[0], v, uv, tri, true);
        if (capEnd) Cap(rings[rings.Count - 1], v, uv, tri, false);

        var m = new Mesh { name = key };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        cache[key] = m;
        return m;
    }

    static void Cap(Ring R, List<Vector3> v, List<Vector2> uv, List<int> tri, bool start)
    {
        int c = v.Count, n = R.pts.Length;
        Vector2 centre = R.offset;
        foreach (var p in R.pts) centre += p / n;
        v.Add(new Vector3(centre.x, centre.y, R.z)); uv.Add(new Vector2(0.5f, 0.5f));
        for (int k = 0; k < n; k++) { var p = R.pts[k] + R.offset; v.Add(new Vector3(p.x, p.y, R.z)); uv.Add(new Vector2(0.5f + p.x, 0.5f + p.y)); }
        for (int k = 0; k < n; k++)
        {
            int a = c + 1 + k, b = c + 1 + (k + 1) % n;
            if (start) tri.AddRange(new[] { c, b, a }); else tri.AddRange(new[] { c, a, b });
        }
    }

    // ---------------- cross-sections (counter-clockwise seen from +Z)
    // Blade: flat faces with bevelled cutting edges (hexagonal "lenticular" section).
    public static Vector2[] BladeSection(float width, float thick, float bevel = 0.32f)
    {
        float w = width * 0.5f, t = thick * 0.5f, b = w * (1f - bevel);
        return new[] { new Vector2(w, 0), new Vector2(b, t), new Vector2(-b, t), new Vector2(-w, 0), new Vector2(-b, -t), new Vector2(b, -t) };
    }

    public static Vector2[] Circle(float r, int seg = 10)
    {
        var p = new Vector2[seg];
        for (int i = 0; i < seg; i++) { float a = i / (float)seg * Mathf.PI * 2f; p[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
        return p;
    }

    // Rectangle with chamfered corners.
    public static Vector2[] Chamfer(float w, float h, float c)
    {
        float x = w * 0.5f, y = h * 0.5f; c = Mathf.Min(c, Mathf.Min(x, y) * 0.9f);
        return new[] { new Vector2(x, y - c), new Vector2(x - c, y), new Vector2(-x + c, y), new Vector2(-x, y - c),
                       new Vector2(-x, -y + c), new Vector2(-x + c, -y), new Vector2(x - c, -y), new Vector2(x, -y + c) };
    }

    // ---------------- parts
    // Blade profile shared by the blade and its inlay so the inlay sits on the steel surface.
    static float BladeW(float t, float length, float width, float pointLen)
    {
        float z = t * length, w = Mathf.Lerp(width, width * 0.78f, t);      // distal taper
        if (z > length - pointLen) w *= Mathf.Clamp01((length - z) / pointLen) * 0.98f + 0.02f; // the point
        return Mathf.Max(w, 0.004f);
    }
    static float BladeT(float t, float length, float width, float thick, float pointLen)
        => Mathf.Max(Mathf.Lerp(thick, thick * 0.55f, t) * (BladeW(t, length, width, pointLen) / width * 0.5f + 0.5f), 0.003f);

    // Double-edged blade from z=0 to z=length (incl. point). Optional sideways curve (sabre).
    public static Mesh Blade(string key, float length, float width, float thick, float curve = 0f, float pointLen = 0.22f, int segs = 14)
    {
        var rings = new List<Ring>();
        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs;
            rings.Add(new Ring(t * length, BladeSection(BladeW(t, length, width, pointLen), BladeT(t, length, width, thick, pointLen)), new Vector2(curve * t * t, 0)));
        }
        return Loft(key, rings, false, true, false);
    }

    // Thin strip inlaid down one flat of the blade (the glowing fuller). Mirror with scale y=-1 for the other side.
    public static Mesh Fuller(string key, float length, float width, float thick, float stripW, float stripH, float curve = 0f, float pointLen = 0.22f, float startT = 0.03f, float endT = 0.7f)
    {
        var rings = new List<Ring>();
        for (int i = 0; i <= 10; i++)
        {
            float t = Mathf.Lerp(startT, endT, i / 10f);
            float taper = Mathf.Lerp(1f, 0.35f, i / 10f);
            float y = BladeT(t, length, width, thick, pointLen) * 0.5f * 0.82f + stripH * 0.5f; // sits just on the bevelled flat
            rings.Add(new Ring(t * length, Chamfer(stripW * taper, stripH, stripH * 0.4f), new Vector2(curve * t * t, y)));
        }
        return Loft(key, rings, false);
    }

    // Wrapped grip: radius ripples like leather cord bound around the handle.
    public static Mesh Grip(string key, float length, float radius, int wraps)
    {
        var rings = new List<Ring>();
        int steps = wraps * 4;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float r = radius * (1f + 0.1f * Mathf.Abs(Mathf.Sin(t * wraps * Mathf.PI)) + 0.08f * Mathf.Sin(t * Mathf.PI));
            rings.Add(new Ring(t * length, Circle(r, 10)));
        }
        return Loft(key, rings, true);
    }

    // Pommel / end cap: a faceted bulb.
    public static Mesh Pommel(string key, float radius, float length)
    {
        var rings = new List<Ring>();
        for (int i = 0; i <= 6; i++)
        {
            float t = i / 6f;
            float r = radius * Mathf.Sin(Mathf.Lerp(0.25f, 0.92f, t) * Mathf.PI);
            rings.Add(new Ring(t * length, Circle(Mathf.Max(r, 0.004f), 8)));
        }
        return Loft(key, rings, false);
    }

    // Cross-guard built along +Z (place it rotated so it spans sideways). Ends sweep forward.
    public static Mesh Guard(string key, float span, float thick, float depth, float sweep)
    {
        var rings = new List<Ring>();
        for (int i = 0; i <= 10; i++)
        {
            float t = i / 10f, s = t * 2f - 1f;
            float h = Mathf.Lerp(depth, depth * 0.55f, Mathf.Abs(s));
            if (Mathf.Abs(s) > 0.85f) h *= 1.25f;                            // flared quillon tips
            rings.Add(new Ring(s * span * 0.5f, Chamfer(thick, h, thick * 0.3f), new Vector2(-sweep * s * s, 0))); // ring x = weapon -Z once rotated
        }
        return Loft(key, rings, false);
    }

    // Hammer head: long chamfered block along +Z with tapered striking faces.
    public static Mesh Block(string key, float len, float w, float h, float chamfer, float faceTaper)
    {
        var rings = new List<Ring>
        {
            new Ring(-len * 0.5f, Chamfer(w * faceTaper, h * faceTaper, chamfer)),
            new Ring(-len * 0.42f, Chamfer(w, h, chamfer)),
            new Ring(len * 0.42f, Chamfer(w, h, chamfer)),
            new Ring(len * 0.5f, Chamfer(w * faceTaper, h * faceTaper, chamfer)),
        };
        return Loft(key, rings, false);
    }

    public static Mesh Rod(string key, float length, float r0, float r1, int seg = 8)
    {
        var rings = new List<Ring> { new Ring(0, Circle(r0, seg)), new Ring(length, Circle(r1, seg)) };
        return Loft(key, rings, true);
    }

    // ---------------- scene helper
    public static Transform Add(Rig rig, Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 euler = default, bool glow = false, string name = "Part")
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localEulerAngles = euler;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        if (rig != null) { if (glow) rig.glowRenderers.Add(r); else rig.renderers.Add(r); }
        return g.transform;
    }
}
