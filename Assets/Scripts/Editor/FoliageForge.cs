using System.IO;
using UnityEditor;
using UnityEngine;

// Paints the alpha-cut foliage cards (leaf cluster, pine branch, grass, ivy) procedurally.
// They are greyscale: the Foliage shader tints them per realm. Delete a PNG to repaint it.
public static class FoliageForge
{
    public enum Kind { Leaves, Pine, Grass, Ivy }
    const string Dir = "Assets/Materials/Textures";
    const int N = 512;
    static float[] shade, alpha;

    public static Texture2D Get(Kind kind)
    {
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Materials", "Textures");
        string path = $"{Dir}/Foliage_{kind}.png";
        if (!File.Exists(path)) Paint(kind, path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void Paint(Kind kind, string path)
    {
        shade = new float[N * N]; alpha = new float[N * N];
        var r = new System.Random(91 + (int)kind);
        float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
        switch (kind)
        {
            case Kind.Leaves:
                for (int t = 0; t < 7; t++) // twigs fanning out from the middle, each carrying leaves
                {
                    float ang = t / 7f * Mathf.PI * 2f + R(-0.25f, 0.25f), len = R(0.3f, 0.4f);
                    var tip = new Vector2(0.5f + Mathf.Cos(ang) * len, 0.5f + Mathf.Sin(ang) * len);
                    Line(new Vector2(0.5f, 0.5f), tip, 0.006f, 0.004f, 0.3f);
                    for (int k = 0; k < 9; k++)
                    {
                        var p = Vector2.Lerp(new Vector2(0.5f, 0.5f), tip, (k + 1) / 9f);
                        float la = ang + (k % 2 == 0 ? 1f : -1f) * R(0.5f, 1.1f);
                        Leaf(p, la, R(0.09f, 0.13f), R(0.4f, 0.52f), R(0.5f, 0.95f));
                    }
                }
                break;
            case Kind.Pine:
                Line(new Vector2(0.5f, 0f), new Vector2(0.5f, 0.97f), 0.014f, 0.005f, 0.35f);
                for (int b = 0; b < 11; b++)
                    foreach (int s in new[] { -1, 1 })
                    {
                        float y = 0.06f + b * 0.078f, l = Mathf.Lerp(0.42f, 0.08f, b / 11f);
                        var from = new Vector2(0.5f, y); var dir = new Vector2(s * 0.82f, 0.5f).normalized;
                        Line(from, from + dir * l, 0.007f, 0.003f, 0.4f);
                        for (float q = 0.02f; q < l; q += 0.011f)
                            foreach (int side in new[] { -1, 1 })
                            {
                                var nd = (dir + new Vector2(-dir.y, dir.x) * side * R(0.7f, 1.1f)).normalized;
                                Line(from + dir * q, from + dir * q + nd * R(0.04f, 0.065f), 0.0038f, 0.0015f, R(0.45f, 0.95f));
                            }
                    }
                break;
            case Kind.Grass:
                for (int b = 0; b < 46; b++)
                {
                    float x = R(0.12f, 0.88f), h = R(0.4f, 0.96f), lean = R(-0.16f, 0.16f) + (x - 0.5f) * 0.25f, w = R(0.007f, 0.013f), sh = R(0.5f, 0.95f);
                    var prev = new Vector2(x, 0f);
                    for (int k = 1; k <= 10; k++)
                    {
                        float q = k / 10f;
                        var p = new Vector2(x + lean * q * q, h * q);
                        Line(prev, p, w * (1.08f - q + 0.1f), w * (1f - q), sh * Mathf.Lerp(0.55f, 1f, q));
                        prev = p;
                    }
                }
                break;
            case Kind.Ivy:
                for (int v = 0; v < 5; v++)
                {
                    var p = new Vector2(R(0.2f, 0.8f), 0.03f);
                    for (int k = 0; k < 16; k++)
                    {
                        var q = new Vector2(Mathf.Clamp(p.x + R(-0.07f, 0.07f), 0.12f, 0.88f), p.y + 0.056f);
                        Line(p, q, 0.005f, 0.005f, 0.3f);
                        p = q;
                        if (p.y < 0.9f)
                        {
                            float a = R(0f, 6.28f), sh = R(0.45f, 0.95f), sz = R(0.05f, 0.075f);
                            for (int l = -1; l <= 1; l++) Leaf(p, a + l * 0.8f, sz * (l == 0 ? 1.15f : 0.85f), 0.6f, sh); // three-lobed
                        }
                    }
                }
                break;
        }

        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        var px = new Color32[N * N];
        for (int i = 0; i < px.Length; i++)
        {
            byte s = (byte)(Mathf.Clamp01(alpha[i] > 0f ? shade[i] : 0.55f) * 255f); // mid grey under the cutout: no dark halos
            px[i] = new Color32(s, s, s, (byte)(Mathf.Clamp01(alpha[i]) * 255f));
        }
        tex.SetPixels32(px);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.alphaIsTransparency = false; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true;
        ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.4f; ti.anisoLevel = 4;
        ti.SaveAndReimport();
    }

    static void Put(int x, int y, float a, float s)
    {
        if (x < 0 || y < 0 || x >= N || y >= N || a <= 0f) return;
        int i = y * N + x;
        shade[i] = alpha[i] > 0f ? Mathf.Lerp(shade[i], s, a) : s;
        alpha[i] = Mathf.Max(alpha[i], a);
    }

    static void Line(Vector2 a, Vector2 b, float wa, float wb, float s)
    {
        float w = Mathf.Max(wa, wb) + 0.004f;
        int x0 = (int)((Mathf.Min(a.x, b.x) - w) * N), x1 = (int)((Mathf.Max(a.x, b.x) + w) * N);
        int y0 = (int)((Mathf.Min(a.y, b.y) - w) * N), y1 = (int)((Mathf.Max(a.y, b.y) + w) * N);
        var d = b - a; float len2 = Mathf.Max(1e-6f, d.sqrMagnitude);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var p = new Vector2((x + 0.5f) / N, (y + 0.5f) / N);
                float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / len2);
                float dist = Vector2.Distance(p, a + d * t) - Mathf.Lerp(wa, wb, t);
                Put(x, y, Mathf.Clamp01(0.5f - dist * N), s);
            }
    }

    // Pointed leaf with a pale midrib, darker at the base.
    static void Leaf(Vector2 root, float ang, float len, float fat, float s)
    {
        var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)); var n = new Vector2(-d.y, d.x);
        int x0 = (int)((root.x - len) * N), x1 = (int)((root.x + len) * N), y0 = (int)((root.y - len) * N), y1 = (int)((root.y + len) * N);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var p = new Vector2((x + 0.5f) / N, (y + 0.5f) / N) - root;
                float u = Vector2.Dot(p, d) / len, v = Vector2.Dot(p, n) / len;
                if (u < 0f || u > 1f) continue;
                float half = Mathf.Sin(Mathf.Pow(u, 0.75f) * Mathf.PI) * fat * 0.5f;
                float rib = Mathf.Clamp01(1f - Mathf.Abs(v) / 0.03f) * 0.18f;
                Put(x, y, Mathf.Clamp01((half - Mathf.Abs(v)) * len * N + 0.5f), s * Mathf.Lerp(0.75f, 1.05f, u) * (v > 0 ? 1f : 0.88f) + rib);
            }
    }
}
