using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The ruined-fortress kit: curtain walls with battlements, collapsed stretches, round towers,
// voussoir arches and the broken stone bridge. Everything here is static and gets merged per
// material by MergeStatic, so small stones are cheap.
public static partial class MapBuilder
{
    // Own random stream, so decorating never changes the journey's layout.
    static System.Random nrnd = new System.Random(1);
    static float N(float a, float b) => a + (float)nrnd.NextDouble() * (b - a);
    static bool Chance(float p) => nrnd.NextDouble() < p;

    static Transform Stone(Vector3 pos, Vector3 scale, Material m, Quaternion rot, bool solid = false)
    {
        var t = solid ? Solid(PrimitiveType.Cube, root, pos, scale, m) : Deco(PrimitiveType.Cube, root, pos, scale, m);
        t.rotation = rot;
        return t;
    }

    // Invisible wall on layer 2, which the camera ignores: keeps the hero on the path without boxing in the view.
    static void Blocker(Vector3 pos, Vector3 size, Quaternion rot)
    {
        var go = new GameObject("Blocker") { layer = 2 };
        go.transform.SetParent(root, false);
        go.transform.SetPositionAndRotation(pos, rot);
        go.AddComponent<BoxCollider>().size = size;
    }

    // A stretch of wall facing rot*forward; `ground` is the middle of its foot.
    static void CurtainWall(Vector3 ground, Quaternion rot, float width, float h, float depth, bool ruined, Material m, Material trim)
    {
        Vector3 At(float x, float y, float z) => ground + rot * new Vector3(x, y, z);
        float body = ruined ? h * N(0.4f, 0.55f) : h;
        Stone(At(0, body * 0.5f - 0.3f, 0), new Vector3(width, body + 0.6f, depth), m, rot, true);
        Stone(At(0, 0.35f, 0), new Vector3(width, 1.3f, depth + 0.5f), trim, rot); // plinth

        if (!ruined)
        {
            Stone(At(0, body - 0.55f, 0), new Vector3(width, 0.35f, depth + 0.3f), trim, rot); // string course
            int n = Mathf.Max(2, Mathf.RoundToInt(width / 1.7f));
            for (int i = 0; i < n; i++) // battlements on the inner and outer edge
                foreach (int s in new[] { -1, 1 })
                {
                    if (Chance(0.12f)) continue;
                    float mh = N(0.95f, 1.1f);
                    Stone(At((i + 0.5f) / n * width - width * 0.5f, body + mh * 0.5f, s * (depth * 0.5f - 0.25f)), new Vector3(width / n * 0.58f, mh, 0.5f), m, rot);
                }
            foreach (int s in new[] { -1, 1 }) // arrow slit, framed
            {
                Stone(At(0, body * 0.58f, s * depth * 0.5f), new Vector3(0.62f, 1.75f, 0.14f), trim, rot);
                Stone(At(0, body * 0.58f, s * (depth * 0.5f + 0.05f)), new Vector3(0.17f, 1.3f, 0.1f), GameAssets.I.obsidian, rot);
            }
            return;
        }

        // collapsed: ragged courses stepping down from one side, then fallen stones at the foot
        int cols = Mathf.Max(3, Mathf.RoundToInt(width / 1.1f));
        int dirn = Chance(0.5f) ? 1 : -1;
        for (int i = 0; i < cols; i++)
        {
            float k = (i + 0.5f) / cols;
            float left = (h - body) * Mathf.Clamp01((dirn > 0 ? 1f - k : k) * 1.15f + N(-0.25f, 0.15f));
            float x = k * width - width * 0.5f;
            for (float y = 0; y < left; y += 0.7f)
                Stone(At(x + N(-0.1f, 0.1f), body + y + 0.35f, N(-0.12f, 0.12f)), new Vector3(width / cols * 1.02f, 0.72f, depth * N(0.8f, 1f)), m,
                    rot * Quaternion.Euler(0, N(-3f, 3f), left - y < 0.8f ? N(-7f, 7f) : 0f));
        }
        for (int i = 0; i < 4; i++)
            Boulder(At(N(-width * 0.5f, width * 0.5f), 0.1f, -(depth * 0.5f + N(0.3f, 1.1f))), N(0.35f, 0.85f), m);
    }

    // style: 0 = battlements, 1 = conical slate roof, 2 = collapsed top
    static void RoundTower(Vector3 ground, float radius, float h, int style, Material m, Material trim)
    {
        float d = radius * 2f;
        Solid(PrimitiveType.Cylinder, root, ground + Vector3.up * (h * 0.5f - 0.5f), new Vector3(d, h * 0.5f + 0.5f, d), m);
        Deco(PrimitiveType.Cylinder, root, ground + Vector3.up * 0.5f, new Vector3(d * 1.14f, 0.75f, d * 1.14f), trim);
        Deco(PrimitiveType.Cylinder, root, ground + Vector3.up * h * 0.52f, new Vector3(d * 1.04f, 0.16f, d * 1.04f), trim);
        for (int i = 0; i < 4; i++) // slit windows
        {
            var rot = Quaternion.Euler(0, i * 90f + 45f, 0);
            Stone(ground + rot * Vector3.forward * radius * 0.99f + Vector3.up * h * (0.36f + 0.1f * i), new Vector3(0.7f, 1.8f, 0.45f), trim, rot);
            Stone(ground + rot * Vector3.forward * (radius * 0.99f + 0.2f) + Vector3.up * h * (0.36f + 0.1f * i), new Vector3(0.2f, 1.3f, 0.14f), GameAssets.I.obsidian, rot);
        }
        int n = Mathf.Max(8, Mathf.RoundToInt(radius * 5f));
        if (style == 2)
        {
            float open = N(0f, 360f);
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n;
                float left = h * 0.28f * Mathf.Clamp01(Mathf.Abs(Mathf.DeltaAngle(a, open)) / 130f + N(-0.2f, 0.1f));
                var rot = Quaternion.Euler(0, a, 0);
                for (float y = 0; y < left; y += 0.8f)
                    Stone(ground + rot * Vector3.forward * (radius - 0.35f) + Vector3.up * (h + y + 0.4f), new Vector3(d * Mathf.PI / n, 0.82f, 0.75f), m, rot * Quaternion.Euler(0, 0, N(-4f, 4f)));
            }
            return;
        }
        Deco(PrimitiveType.Cylinder, root, ground + Vector3.up * (h - 0.1f), new Vector3(d * 1.2f, 0.5f, d * 1.2f), trim); // corbelled gallery
        for (int i = 0; i < n; i++)
        {
            var rot = Quaternion.Euler(0, (i + 0.5f) * 360f / n, 0);
            Stone(ground + rot * Vector3.forward * radius * 1.08f + Vector3.up * (h + 0.95f), new Vector3(d * Mathf.PI / n * 0.62f, 1.15f, 0.45f), m, rot);
        }
        if (style == 1)
        {
            Deco(PrimitiveType.Cylinder, root, ground + Vector3.up * (h + 1.4f), new Vector3(d * 0.94f, 1.2f, d * 0.94f), m);
            var cone = WeaponMesh.Loft("towerRoof", new List<WeaponMesh.Ring>
            {
                new WeaponMesh.Ring(0f, WeaponMesh.Circle(1.22f, 16)), new WeaponMesh.Ring(0.35f, WeaponMesh.Circle(0.92f, 16)), new WeaponMesh.Ring(2.3f, WeaponMesh.Circle(0.02f, 16)),
            }, false);
            WeaponMesh.Add(null, root, cone, GameAssets.I.roof, ground + Vector3.up * (h + 2.4f), new Vector3(-90, 0, 0), false, "TowerRoof").localScale = Vector3.one * radius;
        }
    }

    // Semicircular arch of wedge stones on two piers, spanning rot*right. `broken` drops part of the ring.
    static void Arch(Vector3 ground, Quaternion rot, float half, float spring, float thick, bool broken, Material m, Material trim)
    {
        foreach (int s in new[] { -1, 1 })
        {
            Stone(ground + rot * new Vector3(s * half, spring * 0.5f, 0), new Vector3(1.1f, spring, thick), m, rot);
            Stone(ground + rot * new Vector3(s * half, spring, 0), new Vector3(1.45f, 0.4f, thick + 0.3f), trim, rot);
        }
        const int n = 15;
        for (int i = 0; i < n; i++)
        {
            if (broken && i >= 8 && i <= 11) continue;
            float a = (i + 0.5f) / n * Mathf.PI;
            Stone(ground + rot * new Vector3(Mathf.Cos(a) * half, spring + 0.2f + Mathf.Sin(a) * half * 0.8f, 0),
                new Vector3(1.15f, half * Mathf.PI / n * 0.98f, thick * (i == n / 2 ? 1.2f : 1f)), i == n / 2 ? trim : m,
                rot * Quaternion.Euler(0, 0, a * Mathf.Rad2Deg));
        }
    }

    // Two towers and an arch framing the way in and out of every battleground.
    static void Gatehouse(Vector3 pos, Vector3 outward)
    {
        var rot = Quaternion.LookRotation(outward);
        bool broken = Chance(0.5f);
        for (int s = -1; s <= 1; s += 2)
            RoundTower(pos + rot * new Vector3(s * 8f, 0, 1.4f), 2.3f, N(10f, 13.5f), broken && s > 0 ? 2 : Chance(0.5f) ? 1 : 0, theme.wall, theme.wall2);
        Arch(pos + rot * new Vector3(0, 0, 0.9f), rot, 5.5f, 5.6f, 1.6f, broken, theme.wall, theme.wall2);
        for (int s = -1; s <= 1; s += 2)
            Ivy(pos + rot * new Vector3(s * 5.5f, 0, 0.05f), -(rot * Vector3.forward), 1.2f, 5.2f, 5);
    }

    // The road between two battlegrounds, lined with low tumbled walls so the land beyond is visible.
    static void RoadWalls(Vector3 pa, Vector3 pb, Quaternion rot, float lateral)
    {
        var right = rot * Vector3.right;
        float len = Vector3.Distance(pa, pb);
        int segs = Mathf.Max(2, Mathf.CeilToInt(len / 5f));
        for (int side = -1; side <= 1; side += 2)
        {
            Blocker((pa + pb) * 0.5f + right * side * (lateral + 0.8f) + Vector3.up * 3f, new Vector3(1f, 8f, len + 2f), rot);
            for (int k = 0; k < segs; k++)
            {
                var pos = Vector3.Lerp(pa, pb, (k + 0.5f) / segs) + right * side * (lateral + 1.5f);
                var face = Quaternion.LookRotation(right * side);
                if (Chance(0.2f)) { Bush(pos, N(0.9f, 1.4f)); Boulder(pos + right * N(-0.5f, 0.5f), N(0.6f, 1.1f), theme.wall); continue; }
                float h = N(2.4f, 4.2f);
                CurtainWall(pos, face, len / segs * 1.02f, h, 1.5f, Chance(0.65f), Chance(0.7f) ? theme.wall : theme.wall2, theme.wall2);
                if (Chance(0.5f)) Ivy(pos - face * Vector3.forward * 0.82f, -(face * Vector3.forward), 2.2f, h * 0.5f, 5);
            }
            for (int k = 0; k < 40; k++)
                GrassTuft(Vector3.Lerp(pa, pb, N(0f, 1f)) + right * side * (lateral + 0.4f - N(0f, 1.7f)), N(0.35f, 0.75f));
        }
    }

    // A long arched bridge with its middle span collapsed and patched with planks.
    // The hero always walks on one unbroken collider, so the gaps are only frightening to look at.
    static void BrokenBridge(Vector3 pa, Vector3 pb, Quaternion rot)
    {
        var A = GameAssets.I;
        float len = Vector3.Distance(pa, pb);
        var mid = (pa + pb) * 0.5f;
        Vector3 At(float x, float y, float z) => mid + rot * new Vector3(x, y, z); // z runs along the bridge
        Material stone = theme.wall, trim = theme.wall2;

        var floor = new GameObject("BridgeFloor").AddComponent<BoxCollider>();
        floor.transform.SetParent(root, false);
        floor.transform.SetPositionAndRotation(At(0, -0.5f, 0), rot);
        floor.size = new Vector3(9f, 1f, len);
        for (int s = -1; s <= 1; s += 2) Blocker(At(s * 3.9f, 3f, 0), new Vector3(1f, 8f, len), rot);

        float gap = Mathf.Min(4.2f, len * 0.16f); // half-length of the collapse
        const int cols = 6; const float w = 1.45f, row = 1.35f;
        int rows = Mathf.CeilToInt(len / row);
        for (int r = 0; r < rows; r++)
        {
            float z = (r + 0.5f) * len / rows - len * 0.5f;
            float edge = Mathf.Abs(z) - gap;
            if (edge < N(-0.6f, 0.4f)) continue;
            for (int c = 0; c < cols; c++)
            {
                bool outer = c == 0 || c == cols - 1;
                if (outer && Chance(edge < 4f ? 0.55f : 0.12f)) continue; // crumbled edges
                Stone(At((c - (cols - 1) * 0.5f) * w, -0.36f + N(-0.025f, 0.005f), z), new Vector3(w * 0.98f, 0.7f, len / rows * 0.98f), Chance(0.75f) ? A.arenaFloor : trim,
                    rot * Quaternion.Euler(outer ? N(-1.5f, 1.5f) : 0f, N(-1f, 1f), 0));
            }
        }
        // timber patch: two beams, loose planks
        for (int s = -1; s <= 1; s += 2)
            Stone(At(s * 1.9f, -0.38f, 0), new Vector3(0.35f, 0.4f, gap * 2f + 3.2f), A.wood, rot);
        for (float z = -gap - 0.8f; z < gap + 0.8f; z += 0.52f)
            if (!Chance(0.08f))
                Stone(At(N(-0.15f, 0.15f), -0.1f, z), new Vector3(N(5.6f, 6.6f), 0.11f, 0.45f), A.wood, rot * Quaternion.Euler(N(-1.5f, 1.5f), N(-3f, 3f), N(-0.8f, 0.8f)));

        // parapets, broken through near the collapse
        for (int s = -1; s <= 1; s += 2)
            for (float z = -len * 0.5f + 0.8f; z < len * 0.5f; z += 1.6f)
            {
                float edge = Mathf.Abs(z) - gap;
                if (edge < 0.5f || Chance(edge < 4f ? 0.5f : 0.1f)) continue;
                float h = N(0.85f, 1.15f);
                Stone(At(s * 4.15f, h * 0.5f, z), new Vector3(0.5f, h, 1.56f), stone, rot * Quaternion.Euler(0, 0, edge < 4f ? N(-5f, 5f) : 0f));
                if (h > 0.92f) Stone(At(s * 4.15f, h + 0.08f, z), new Vector3(0.72f, 0.18f, 1.6f), trim, rot);
            }

        // piers down into the gorge, with an arch ring between the ones that still stand
        float[] piers = { -0.5f, -0.21f, 0.21f, 0.5f };
        foreach (float p in piers)
        {
            float z = p * len;
            Stone(At(0, -7.3f, z), new Vector3(7.6f, 13.4f, 2.1f), stone, rot);
            Stone(At(0, -9.5f, z), new Vector3(9.2f, 8f, 2.9f), trim, rot);
        }
        for (int span = 0; span < 3; span++)
        {
            float z0 = piers[span] * len + 1f, z1 = piers[span + 1] * len - 1f, half = (z1 - z0) * 0.5f;
            const int n = 13;
            for (int i = 0; i < n; i++)
            {
                if (span == 1 && i > 2 && i < n - 3) continue; // the fallen span leaves only stubs
                float a = (i + 0.5f) / n * Mathf.PI;
                for (int s = -1; s <= 1; s += 2)
                    Stone(At(s * 3.4f, -5.2f + Mathf.Sin(a) * 4.1f, (z0 + z1) * 0.5f + Mathf.Cos(a) * half), new Vector3(1.5f, 0.95f, half * Mathf.PI / n * 1.06f), stone,
                        rot * Quaternion.Euler(90f - a * Mathf.Rad2Deg + 0f, 0, 0));
            }
        }
        for (int i = 0; i < 12; i++) // the fallen span, lying in the water
            Boulder(At(N(-5f, 5f), -7.3f, N(-gap, gap)), N(0.8f, 1.9f), stone);
        for (int s = -1; s <= 1; s += 2)
            for (int k = 0; k < 4; k++)
                Ivy(At(s * 4.45f, -3.2f, piers[k] * 0.92f * len), rot * Vector3.right * s, 1.6f, 3.4f, 4); // on the standing masonry only

        // lantern pillars at both ends
        foreach (int e in new[] { -1, 1 })
            foreach (int s in new[] { -1, 1 })
            {
                var lp = At(s * 4.2f, 0, e * (len * 0.5f - 1f));
                Stone(lp + Vector3.up * 1.3f, new Vector3(0.95f, 2.6f, 0.95f), stone, rot);
                Stone(lp + Vector3.up * 2.7f, new Vector3(1.25f, 0.25f, 1.25f), trim, rot);
                if (s == e) Flame(lp + Vector3.up * 2.85f, 0.42f, theme.light);
            }
    }

    // The fortress around a boss arena: a ring of towers joined by high walls, and a great keep behind.
    static void FortressSkyline(Material m, Material trim, float ring, Vector3 keep)
    {
        const int n = 12;
        for (int i = 0; i < n; i++)
        {
            float a = (i + 0.5f) / n * Mathf.PI * 2f, b = (i + 1.5f) / n * Mathf.PI * 2f;
            var p = Polar(a, ring);
            RoundTower(p, N(2.8f, 3.8f), N(17f, 25f), i % 4 == 1 ? 2 : i % 2, m, trim);
            var q = Polar(b, ring);
            var dir = (q - p).normalized;
            CurtainWall((p + q) * 0.5f, Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up)), Vector3.Distance(p, q) - 4f, N(13f, 15f), 2.4f, i % 4 == 2, m, trim);
        }
        // the keep
        Stone(keep + Vector3.up * 15f, new Vector3(24f, 34f, 20f), m, Quaternion.identity);
        Stone(keep + Vector3.up * 32.2f, new Vector3(25.2f, 1.2f, 21.2f), trim, Quaternion.identity);
        for (int i = 0; i < 11; i++)
            foreach (int s in new[] { -1, 1 })
                Stone(keep + new Vector3(-11.6f + i * 2.32f, 33.8f, s * 10f), new Vector3(1.4f, 2f, 0.9f), m, Quaternion.identity);
        for (int f = 0; f < 3; f++)
            for (int k = -2; k <= 2; k++)
            {
                Stone(keep + new Vector3(k * 4.2f, 12f + f * 7f, -10.05f), new Vector3(1.9f, 3.6f, 0.3f), trim, Quaternion.identity);
                Stone(keep + new Vector3(k * 4.2f, 12f + f * 7f, -10.2f), new Vector3(1.2f, 2.9f, 0.2f), GameAssets.I.obsidian, Quaternion.identity);
            }
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                RoundTower(keep + new Vector3(sx * 12f, -2f, sz * 10f), 3.6f, sx == sz ? 46f : 40f, sx > 0 && sz < 0 ? 2 : 1, m, trim);
    }

    // ---------------------------------------------------------------- irregular rock
    static Mesh[] rockMeshes;
    static Mesh RockMesh(int i)
    {
        if (rockMeshes == null || rockMeshes[0] == null)
        {
            rockMeshes = new Mesh[4];
            var probe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var src = probe.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(probe);
            for (int k = 0; k < rockMeshes.Length; k++)
            {
                // a lumpy sphere, sliced by random planes into flat broken faces
                var m = Object.Instantiate(src); m.name = "Rock" + k;
                var v = m.vertices; var rr = new System.Random(50 + k);
                var planes = new Vector4[14];
                for (int j = 0; j < planes.Length; j++)
                {
                    var nrm = new Vector3((float)rr.NextDouble() - 0.5f, (float)rr.NextDouble() - 0.5f, (float)rr.NextDouble() - 0.5f).normalized;
                    planes[j] = new Vector4(nrm.x, nrm.y, nrm.z, 0.3f + 0.13f * (float)rr.NextDouble());
                }
                for (int j = 0; j < v.Length; j++)
                    foreach (var pl in planes)
                    {
                        var nrm = new Vector3(pl.x, pl.y, pl.z);
                        float over = Vector3.Dot(v[j], nrm) - pl.w;
                        if (over > 0f) v[j] -= nrm * over;
                    }
                m.vertices = v; m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents();
                rockMeshes[k] = m;
            }
        }
        return rockMeshes[i % rockMeshes.Length];
    }

    static void Boulder(Vector3 pos, float size, Material m)
    {
        WeaponMesh.Add(null, root, RockMesh(nrnd.Next(4)), m, pos, new Vector3(N(0, 360), N(0, 360), N(0, 360)), false, "Boulder")
            .localScale = new Vector3(N(0.9f, 1.3f), N(0.7f, 1f), N(0.9f, 1.3f)) * size * 1.4f;
    }

    // Floating and tumbled dark cubes become real broken rock.
    static void RockPass(Transform r)
    {
        foreach (var f in r.GetComponentsInChildren<Floater>(true))
        {
            var mr = f.GetComponent<MeshRenderer>(); var mf = f.GetComponent<MeshFilter>();
            if (mr == null || mf == null || mr.sharedMaterial != GameAssets.I.obsidian || !mf.sharedMesh.name.StartsWith("Cube")) continue;
            mf.sharedMesh = RockMesh(nrnd.Next(4));
            f.transform.localScale *= 1.35f;
        }
    }

    // ---------------------------------------------------------------- draw-call diet
    // Merge every static, script-free mesh directly under the world root by material and 16m cell.
    // Colliders stay where they are; purely visual objects are removed once merged.
    public static float MergeCell = 16f;
    static void MergeStatic(Transform r)
    {
        float cell = MergeCell;
        var groups = new Dictionary<(Material, int, int, int, bool), List<MeshFilter>>();
        foreach (Transform t in r)
        {
            var mr = t.GetComponent<MeshRenderer>(); var mf = t.GetComponent<MeshFilter>();
            if (mr == null || mf == null || !mr.enabled || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            if (mr.sharedMaterials.Length != 1 || mr.sharedMaterial == null || mr.sharedMaterial.renderQueue > 2400) continue;
            if (t.childCount > 0 || t.GetComponent<MonoBehaviour>() != null) continue;
            var c = mr.bounds.center;
            var key = (mr.sharedMaterial, Mathf.FloorToInt(c.x / cell), Mathf.FloorToInt(c.y / (cell * 2f)), Mathf.FloorToInt(c.z / cell), mr.shadowCastingMode != ShadowCastingMode.Off);
            if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<MeshFilter>();
            list.Add(mf);
        }
        int before = 0, after = 0;
        foreach (var kv in groups)
        {
            before += kv.Value.Count; after++;
            if (kv.Value.Count < 2) continue;
            var parts = new CombineInstance[kv.Value.Count];
            for (int i = 0; i < parts.Length; i++) parts[i] = new CombineInstance { mesh = kv.Value[i].sharedMesh, transform = kv.Value[i].transform.localToWorldMatrix };
            var mesh = new Mesh { name = "Merged", indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(parts, true, true, false);
            var go = new GameObject("Merged_" + kv.Key.Item1.name);
            go.transform.SetParent(r, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var nr = go.AddComponent<MeshRenderer>();
            nr.sharedMaterial = kv.Key.Item1;
            nr.shadowCastingMode = kv.Key.Item5 ? ShadowCastingMode.On : ShadowCastingMode.Off;
            foreach (var mf in kv.Value)
            {
                if (mf.sharedMesh.name.EndsWith("_world")) Object.Destroy(mf.sharedMesh);
                if (mf.GetComponent<Collider>() != null) { mf.GetComponent<MeshRenderer>().enabled = false; mf.sharedMesh = null; }
                else Object.Destroy(mf.gameObject);
            }
        }
        Debug.Log($"[MapBuilder] merged {before} static meshes into {after}");
    }
}
