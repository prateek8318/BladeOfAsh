using System.IO;
using UnityEditor;
using UnityEngine;

// Generates tileable PBR texture sets (albedo + normal) procedurally, so the realms get real
// surface detail without any third-party art. Saved as PNGs under Assets/Materials/Textures and
// only regenerated when missing (delete the folder to force a rebuild).
public static class TextureForge
{
    public enum Kind { Flagstone, Rock, Ground, Metal, Brushed, Ashlar, Macro, Bark, RoofTile, Water, Cloud }
    const string Dir = "Assets/Materials/Textures";
    const int N = 512;

    public static (Texture2D albedo, Texture2D normal) Get(Kind kind)
    {
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Materials", "Textures");
        string a = $"{Dir}/{kind}_Albedo.png", n = $"{Dir}/{kind}_Normal.png";
        if (!File.Exists(a) || !File.Exists(n)) Generate(kind, a, n);
        return (AssetDatabase.LoadAssetAtPath<Texture2D>(a), AssetDatabase.LoadAssetAtPath<Texture2D>(n));
    }

    static void Generate(Kind kind, string albedoPath, string normalPath)
    {
        var h = new float[N * N];   // height 0..1
        var col = new float[N * N]; // grey albedo 0..1
        var sm = new float[N * N];  // smoothness mask 0..1
        int seed = (int)kind * 101 + 7;

        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (float)x / N, v = (float)y / N;
                int i = y * N + x;
                switch (kind)
                {
                    case Kind.Flagstone:
                    {
                        // irregular cut stones: cellular F2-F1 gives mortar lines between cells
                        Worley(u, v, 7, seed, out float f1, out float f2, out float cell);
                        float edge = f2 - f1;
                        float mortar = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edge / 0.09f));
                        float detail = Fbm(u, v, 16, 5, seed + 3);
                        float chips = Mathf.Clamp01((Fbm(u, v, 32, 3, seed + 9) - 0.62f) * 4f);
                        h[i] = mortar * 0.34f + detail * 0.28f - chips * 0.12f + (cell - 0.5f) * 0.06f;
                        col[i] = Mathf.Lerp(0.4f, 0.58f + (cell - 0.5f) * 0.2f, mortar) * (0.72f + 0.5f * detail) - chips * 0.12f;
                        sm[i] = mortar * (0.45f + 0.55f * Fbm(u, v, 8, 3, seed + 5));
                        break;
                    }
                    case Kind.Ashlar:
                    {
                        // dressed stone blocks in staggered courses, edges wobbled + chipped so it isn't a clean grid
                        float wu = u + (Fbm(u, v, 8, 3, seed + 20) - 0.5f) * 0.012f;
                        float wv = v + (Fbm(u, v, 8, 3, seed + 21) - 0.5f) * 0.012f;
                        const int rows = 6, cols = 3;
                        float ry = wv * rows; int row = Mathf.FloorToInt(ry);
                        float rx = wu * cols + ((row & 1) == 1 ? 0.5f : 0f); int colI = Mathf.FloorToInt(rx);
                        float fx = rx - colI, fy = ry - row;
                        float ex = Mathf.Min(fx, 1f - fx) / cols, ey = Mathf.Min(fy, 1f - fy) / rows; // distance to joint in UV
                        float edge = Mathf.Min(ex, ey);
                        float chip = Fbm(u, v, 24, 3, seed + 22);
                        float joint = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((edge - 0.004f - chip * 0.006f) / 0.01f));
                        float blockTone = Hash(((colI % cols) + cols) % cols, ((row % rows) + rows) % rows, seed + 23);
                        float detail = Fbm(u, v, 16, 5, seed + 24);
                        float pits = Mathf.Clamp01((Fbm(u, v, 64, 2, seed + 25) - 0.66f) * 4f);
                        float bevel = Mathf.Clamp01(edge / 0.03f);
                        h[i] = joint * (0.3f + 0.2f * bevel) + detail * 0.3f - pits * 0.12f;
                        col[i] = Mathf.Lerp(0.34f, 0.52f + (blockTone - 0.5f) * 0.26f, joint) * (0.75f + 0.45f * detail) - pits * 0.1f;
                        sm[i] = joint * (0.4f + 0.5f * detail);
                        break;
                    }
                    case Kind.Bark:
                    {
                        // deep furrows running along U (the length of a trunk or plank)
                        float warp = Fbm(u, v, 4, 3, seed) * 0.08f;
                        float ridge = ValueXY(u, Mathf.Repeat(v + warp, 1f), 3, 22, seed + 1) * 0.6f + ValueXY(u, Mathf.Repeat(v + warp, 1f), 8, 60, seed + 2) * 0.4f;
                        h[i] = ridge * 0.8f + Fbm(u, v, 32, 2, seed + 3) * 0.2f;
                        col[i] = 0.25f + ridge * 0.55f;
                        sm[i] = 0.4f;
                        break;
                    }
                    case Kind.RoofTile:
                    {
                        // overlapping slates in staggered rows
                        const int rows = 10, cols = 8;
                        float ry = v * rows; int row = Mathf.FloorToInt(ry);
                        float rx = u * cols + (row & 1) * 0.5f; int c = Mathf.FloorToInt(rx);
                        float fx = rx - c, fy = ry - row;
                        float tone = Hash(((c % cols) + cols) % cols, row, seed);
                        float gap = Mathf.Clamp01(Mathf.Min(fx, 1f - fx) / 0.05f) * Mathf.Clamp01(fy / 0.08f);
                        h[i] = gap * (0.9f - fy * 0.5f);
                        col[i] = Mathf.Lerp(0.12f, 0.42f + tone * 0.3f, gap) * (0.75f + 0.4f * Fbm(u, v, 24, 3, seed + 2));
                        sm[i] = 0.5f * gap;
                        break;
                    }
                    case Kind.Water:
                    {
                        float f = Fbm(u, v, 5, 4, seed);
                        h[i] = f * 0.5f; col[i] = 0.75f + f * 0.2f; sm[i] = 1f;
                        break;
                    }
                    case Kind.Cloud:
                    {
                        float f = Fbm(u, v, 4, 7, seed);
                        h[i] = f; col[i] = Mathf.Clamp01((f - 0.25f) * 2f); sm[i] = 1f;
                        break;
                    }
                    case Kind.Macro:
                    {
                        // near-neutral (0.5 = no change under Standard's detail x2) broad blotches
                        float f = Fbm(u, v, 3, 5, seed);
                        h[i] = f; col[i] = 0.5f + (f - 0.5f) * 0.5f; sm[i] = 1f;
                        break;
                    }
                    case Kind.Rock:
                    {
                        float big = Fbm(u, v, 4, 6, seed);
                        float ridged = 1f - Mathf.Abs(Fbm(u, v, 8, 4, seed + 1) * 2f - 1f);
                        Worley(u, v, 9, seed + 4, out float f1, out float f2, out _);
                        float cracks = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((f2 - f1) / 0.05f));
                        float strata = 0.5f + 0.5f * Mathf.Sin((v * 14f + big * 3f) * Mathf.PI * 2f);
                        h[i] = big * 0.55f + ridged * 0.3f + strata * 0.08f - (1f - cracks) * 0.06f;
                        col[i] = (0.32f + big * 0.42f + strata * 0.06f) * Mathf.Lerp(0.84f, 1f, cracks);
                        sm[i] = 0.35f + 0.65f * ridged * cracks;
                        break;
                    }
                    case Kind.Ground:
                    {
                        float f = Fbm(u, v, 6, 6, seed);
                        Worley(u, v, 24, seed + 2, out float f1, out _, out float cell);
                        float pebble = Mathf.Clamp01(1f - f1 / 0.28f) * (cell > 0.55f ? 1f : 0f);
                        float grain = Fbm(u, v, 64, 2, seed + 6);
                        h[i] = f * 0.6f + pebble * 0.45f + grain * 0.12f;
                        col[i] = (0.35f + f * 0.4f + grain * 0.12f) * (1f + pebble * 0.35f);
                        sm[i] = 0.25f + pebble * 0.6f;
                        break;
                    }
                    case Kind.Metal:
                    {
                        // hammered, pitted iron
                        float f = Fbm(u, v, 8, 5, seed);
                        Worley(u, v, 14, seed + 1, out float f1, out _, out _);
                        float dent = Mathf.SmoothStep(0f, 1f, f1 / 0.5f);
                        float pits = Mathf.Clamp01((Fbm(u, v, 48, 2, seed + 8) - 0.68f) * 5f);
                        h[i] = dent * 0.5f + f * 0.25f - pits * 0.2f;
                        col[i] = 0.55f + f * 0.35f - pits * 0.3f;
                        sm[i] = 0.55f + 0.45f * f - pits * 0.5f;
                        break;
                    }
                    case Kind.Brushed:
                    {
                        // fine lengthwise streaks + a few scratches (sword steel)
                        float streak = Streaks(u, v, seed);
                        float f = Fbm(u, v, 4, 4, seed + 3);
                        float scratch = Scratches(u, v, seed + 11);
                        h[i] = streak * 0.25f - scratch * 0.3f;
                        col[i] = 0.78f + streak * 0.14f + f * 0.08f - scratch * 0.15f;
                        sm[i] = 0.75f + 0.25f * f - scratch * 0.35f;
                        break;
                    }
                }
            }

        var alb = new Texture2D(N, N, TextureFormat.RGBA32, true);
        var nrm = new Texture2D(N, N, TextureFormat.RGBA32, true);
        float strength = kind == Kind.Brushed ? 2f : kind == Kind.Metal ? 3f : 6f;
        var ap = new Color32[N * N]; var np = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int i = y * N + x;
                byte g = (byte)(Mathf.Clamp01(col[i]) * 255f);
                ap[i] = new Color32(g, g, g, (byte)(Mathf.Clamp01(sm[i]) * 255f));
                float dx = (H(h, x + 1, y) - H(h, x - 1, y)) * strength;
                float dy = (H(h, x, y + 1) - H(h, x, y - 1)) * strength;
                var nv = new Vector3(-dx, -dy, 1f).normalized;
                np[i] = new Color32((byte)((nv.x * 0.5f + 0.5f) * 255f), (byte)((nv.y * 0.5f + 0.5f) * 255f), (byte)((nv.z * 0.5f + 0.5f) * 255f), 255);
            }
        alb.SetPixels32(ap); nrm.SetPixels32(np);
        File.WriteAllBytes(albedoPath, alb.EncodeToPNG());
        File.WriteAllBytes(normalPath, nrm.EncodeToPNG());
        Object.DestroyImmediate(alb); Object.DestroyImmediate(nrm);

        AssetDatabase.ImportAsset(albedoPath);
        AssetDatabase.ImportAsset(normalPath);
        var ai = (TextureImporter)AssetImporter.GetAtPath(albedoPath);
        ai.sRGBTexture = true; ai.alphaIsTransparency = false; ai.wrapMode = TextureWrapMode.Repeat;
        ai.anisoLevel = 8; ai.mipmapEnabled = true; ai.SaveAndReimport();
        var ni = (TextureImporter)AssetImporter.GetAtPath(normalPath);
        ni.textureType = TextureImporterType.NormalMap; ni.wrapMode = TextureWrapMode.Repeat;
        ni.anisoLevel = 8; ni.SaveAndReimport();
    }

    static float H(float[] h, int x, int y) => h[((y + N) % N) * N + ((x + N) % N)];

    // ---------------- tileable noise (all lattices wrap at the given period)
    static float Hash(int x, int y, int s)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + s * 2147483647);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffffff) / 16777215f;
        }
    }

    static float Value(float u, float v, int period, int s)
    {
        float x = u * period, y = v * period;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        int a0 = ((x0 % period) + period) % period, a1 = (a0 + 1) % period;
        int b0 = ((y0 % period) + period) % period, b1 = (b0 + 1) % period;
        float h00 = Hash(a0, b0, s), h10 = Hash(a1, b0, s), h01 = Hash(a0, b1, s), h11 = Hash(a1, b1, s);
        return Mathf.Lerp(Mathf.Lerp(h00, h10, fx), Mathf.Lerp(h01, h11, fx), fy);
    }

    static float Fbm(float u, float v, int period, int octaves, int s)
    {
        float sum = 0, amp = 0.5f, norm = 0;
        for (int o = 0; o < octaves; o++)
        {
            sum += Value(u, v, period << o, s + o * 17) * amp;
            norm += amp; amp *= 0.5f;
        }
        return sum / norm;
    }

    static void Worley(float u, float v, int period, int s, out float f1, out float f2, out float cellValue)
    {
        float x = u * period, y = v * period;
        int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
        f1 = f2 = 9f; cellValue = 0f;
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int gx = cx + i, gy = cy + j;
                int wx = ((gx % period) + period) % period, wy = ((gy % period) + period) % period;
                float px = gx + 0.15f + 0.7f * Hash(wx, wy, s), py = gy + 0.15f + 0.7f * Hash(wx, wy, s + 1);
                float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                if (d < f1) { f2 = f1; f1 = d; cellValue = Hash(wx, wy, s + 2); }
                else if (d < f2) f2 = d;
            }
    }

    // anisotropic value noise: px cells across U, py cells across V (both wrap)
    static float ValueXY(float u, float v, int px, int py, int s)
    {
        float x = u * px, y = v * py;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        int a0 = ((x0 % px) + px) % px, a1 = (a0 + 1) % px;
        int b0 = ((y0 % py) + py) % py, b1 = (b0 + 1) % py;
        return Mathf.Lerp(Mathf.Lerp(Hash(a0, b0, s), Hash(a1, b0, s), fx), Mathf.Lerp(Hash(a0, b1, s), Hash(a1, b1, s), fx), fy);
    }

    static float Streaks(float u, float v, int s)
    {
        // long brush lines running along U
        return ValueXY(u, v, 2, 160, s) * 0.45f + ValueXY(u, v, 4, 320, s + 1) * 0.35f + Value(u, v, 4, s + 2) * 0.2f;
    }

    static float Scratches(float u, float v, int s)
    {
        float best = 0f;
        for (int k = 0; k < 14; k++)
        {
            float cx = Hash(k, 0, s), cy = Hash(k, 1, s), ang = Hash(k, 2, s) * Mathf.PI, len = 0.05f + 0.15f * Hash(k, 3, s);
            float dx = Mathf.Repeat(u - cx + 0.5f, 1f) - 0.5f, dy = Mathf.Repeat(v - cy + 0.5f, 1f) - 0.5f;
            float along = dx * Mathf.Cos(ang) + dy * Mathf.Sin(ang);
            float across = -dx * Mathf.Sin(ang) + dy * Mathf.Cos(ang);
            if (Mathf.Abs(along) < len) best = Mathf.Max(best, Mathf.Clamp01(1f - Mathf.Abs(across) / 0.0018f));
        }
        return best;
    }
}
