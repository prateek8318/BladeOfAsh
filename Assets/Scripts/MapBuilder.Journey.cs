using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The journey: instead of one round arena, each realm is a winding path of areas joined by ravines.
// Start -> five combat areas (missions 1-5, each locks its gates while you fight) with two large open
// wilds and an escape road between them (see MapBuilder.Wilds) -> the great gate,
// which leads into the realm's boss arena (the original arena at the world origin).
public class JourneyZone
{
    public string name;
    public Vector3 center, entryPoint;
    public float radius;
    public Barrier entry, exit;
}

public static partial class MapBuilder
{
    public static readonly List<JourneyZone> Zones = new List<JourneyZone>();
    public static Vector3 StartPos, GatePos;
    public static float StartYaw;
    public static string GateName;

    static readonly string[][] ZoneNames =
    {
        new[] { "THE BURNT GATE", "ASHEN MARKET", "BEACON HILL", "THE PIT BARRACKS", "THE FEEDING PIT" },
        new[] { "THE SILENT GROVE", "WARDSTONE CIRCLE", "SPIRE HOLLOW", "THE WHITE PASS", "WARDEN'S BRIDGE" },
        new[] { "THE CLOUD STAIR", "ROD FIELDS", "HERALD'S PERCH", "THE GROUNDING STONE", "EYE OF THE STORM" },
        new[] { "THE KING'S ROAD", "CENSER ROW", "THE BELL TOWER", "THE REGENT'S STAIR", "THE BURNING MARKET" },
        new[] { "THE DESCENT", "HALL OF PILLARS", "THE OATHSTONE", "THE GILDED DEEP", "THE KEEPER'S VIGIL" },
    };
    static readonly string[] GateNames = { "THE COLOSSEUM GATE", "THE MATRIARCH'S HOLLOW", "THE SUMMIT STAIR", "THE REGENT'S HALL", "THE THRONE OF THE GOD" };

    struct Theme { public Material floor, wall, wall2, accent; public Color light; public float wallMin, wallMax; }
    static Theme theme;
    static int jmap;

    // Corridors that cross a gorge on a broken bridge.
    static bool IsBridge(int corridor) => corridor == 1 || corridor == 3;
    const int EscapeCorridor = 6;                         // the long road between battles 4 and 5
    static readonly int[] Battles = { 1, 3, 4, 6, 7 };    // which areas along the path are battles

    static void BuildJourney(int map)
    {
        var A = GameAssets.I;
        jmap = map;
        Zones.Clear(); ClearWilds();
        theme = map switch
        {
            1 => new Theme { floor = A.snow, wall = A.frostStone, wall2 = A.stormStone, accent = A.frostGlow, light = new Color(0.45f, 0.8f, 1f), wallMin = 6f, wallMax = 8f },
            2 => new Theme { floor = A.stormStone, wall = A.stormStone, wall2 = A.obsidian, accent = A.stormRune, light = new Color(0.62f, 0.55f, 1f), wallMin = 5f, wallMax = 7f },
            3 => new Theme { floor = A.arenaFloor, wall = A.darkStone, wall2 = A.stone, accent = A.rune, light = new Color(1f, 0.55f, 0.25f), wallMin = 6f, wallMax = 8f },
            4 => new Theme { floor = A.arenaFloor, wall = A.stone, wall2 = A.darkStone, accent = A.gold, light = new Color(1f, 0.72f, 0.35f), wallMin = 6f, wallMax = 8f },
            _ => new Theme { floor = A.ashGround, wall = A.darkStone, wall2 = A.stone, accent = A.fire, light = new Color(1f, 0.5f, 0.15f), wallMin = 6f, wallMax = 8f },
        };

        // ---- layout: a meandering line of area centres, far from the boss arena
        var centers = new List<Vector3>(); var radii = new List<float>();
        var c = new Vector3(0, 0, -1900f) /* beyond the far clip, so the journey and arena landscapes never meet */;
        float heading = 0f;
        centers.Add(c); radii.Add(12f);
        // in order: start, battle 1, wilds, battles 2-3, wilds, battle 4, escape road, battle 5, great gate
        float[] size = { 12f, 21f, 56f, 21f, 21f, 50f, 23f, 21f, 14f };
        for (int i = 1; i < size.Length; i++)
        {
            heading = Mathf.Clamp(heading + R(-36f, 36f), -50f, 50f);
            float road = i == EscapeCorridor + 1 ? 135f : i == 1 || i == size.Length - 1 ? 26f : R(32f, 44f) + (IsBridge(i - 1) ? 34f : 0f);
            c += Quaternion.Euler(0, heading, 0) * Vector3.forward * (size[i - 1] + size[i] + road);
            centers.Add(c); radii.Add(size[i]);
        }

        var barriers = new Barrier[centers.Count, 2]; // [area, 0=entry 1=exit]
        for (int i = 0; i < centers.Count; i++)
        {
            var openings = new List<Vector3>();
            Vector3? toPrev = i > 0 ? (centers[i - 1] - centers[i]).normalized : (Vector3?)null;
            Vector3? toNext = i < centers.Count - 1 ? (centers[i + 1] - centers[i]).normalized : (Vector3?)null;
            if (toPrev.HasValue) openings.Add(toPrev.Value);
            if (toNext.HasValue) openings.Add(toNext.Value);
            bool wild = i == 2 || i == 5, combat = System.Array.IndexOf(Battles, i) >= 0;
            Area(centers[i], radii[i], openings, i, wild);
            if (toPrev.HasValue) Gatehouse(centers[i] + toPrev.Value * (radii[i] + 1.2f), toPrev.Value);
            if (toNext.HasValue) Gatehouse(centers[i] + toNext.Value * (radii[i] + 1.2f), toNext.Value);
            if (toPrev.HasValue) SealGate(centers[i] + toPrev.Value * (radii[i] + 1.4f), toPrev.Value, IsBridge(i - 1));
            if (toNext.HasValue) SealGate(centers[i] + toNext.Value * (radii[i] + 1.4f), toNext.Value, IsBridge(i));
            if (combat)
            {
                barriers[i, 0] = Gate(centers[i] + toPrev.Value * (radii[i] + 0.6f), toPrev.Value, false);
                barriers[i, 1] = Gate(centers[i] + toNext.Value * (radii[i] + 0.6f), toNext.Value, true);
            }
            if (wild)
            {
                Wilds.Add(new WildsArea
                {
                    name = Quests.WildsName[map][Wilds.Count], center = centers[i], radius = radii[i],
                    exit = Gate(centers[i] + toNext.Value * (radii[i] + 0.6f), toNext.Value, true),
                });
                if (i == 2) SearchField(centers[i], radii[i], openings); else ClimbTower(centers[i], radii[i], openings);
            }
            if (i < centers.Count - 1) Corridor(centers[i], radii[i], centers[i + 1], radii[i + 1], i);
        }

        for (int z = 0; z < Battles.Length; z++)
        {
            int i = Battles[z];
            var toPrev = (centers[i - 1] - centers[i]).normalized;
            Zones.Add(new JourneyZone
            {
                name = ZoneNames[map][z], center = centers[i], radius = radii[i],
                entryPoint = centers[i] + toPrev * (radii[i] + 7f),
                entry = barriers[i, 0], exit = barriers[i, 1],
            });
        }
        StartPos = centers[0] - (centers[1] - centers[0]).normalized * 4f;
        var fwd = (centers[1] - centers[0]).normalized;
        StartYaw = Quaternion.LookRotation(fwd).eulerAngles.y;
        GateName = GateNames[map];
        var last = centers[centers.Count - 1];
        var gdir = (last - centers[centers.Count - 2]).normalized;
        GatePos = last + gdir * 6f;
        GreatGate(GatePos + gdir * 2.5f, gdir);
        JourneyLand(centers, radii);
        BuildCamp();
    }

    // ---------------------------------------------------------------- pieces
    static void Area(Vector3 center, float r, List<Vector3> openings, int index, bool wild)
    {
        var A = GameAssets.I;
        // floor (collider) + a round decorative inlay
        Solid(PrimitiveType.Cube, root, center + Vector3.down * 0.5f, new Vector3(r * 2f + 7f, 1f, r * 2f + 7f), theme.floor).GetComponent<Renderer>().enabled = false;
        Deco(PrimitiveType.Cylinder, root, center + Vector3.down * 0.5f, new Vector3(r * 2f + 9f, 0.5f, r * 2f + 9f), theme.floor); // round to the eye, square to walk on
        if (!wild)
        {
            Deco(PrimitiveType.Cylinder, root, center + Vector3.up * 0.01f, new Vector3(r * 1.3f, 0.005f, r * 1.3f), theme.wall2);
            Deco(PrimitiveType.Cylinder, root, center + Vector3.up * 0.015f, new Vector3(r * 1.22f, 0.005f, r * 1.22f), theme.floor);
        }
        for (int k = 0; k < (wild ? 0 : 6); k++) // glowing seams radiating from the centre
        {
            float a = k / 6f * 360f + R(-10f, 10f);
            var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
            Deco(PrimitiveType.Cube, root, center + dir * r * 0.42f + Vector3.up * 0.02f, new Vector3(0.07f, 0.01f, r * 0.45f), jmap == 0 || jmap >= 3 ? GameAssets.I.rune : theme.accent, new Vector3(0, a, 0)); // molten seam, not neon
        }

        // wall ring with openings
        float half = Mathf.Asin(Mathf.Clamp01(5.2f / r)) * Mathf.Rad2Deg;
        int n = Mathf.CeilToInt(2f * Mathf.PI * r / 4.2f);
        for (int k = 0; k < n; k++)
        {
            float a = (k + 0.5f) / n * 360f;
            var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
            bool gap = false;
            foreach (var o in openings) if (Vector3.Angle(dir, o) < half) gap = true;
            if (gap) continue;
            float h = R(theme.wallMin, theme.wallMax);
            bool ruined = Chance(0.38f);
            var rot = Quaternion.Euler(0, a, 0);
            float seg = 2f * Mathf.PI * (r + 1.6f) / n * 1.12f;
            CurtainWall(center + dir * (r + 1.6f), rot, seg, ruined ? h : theme.wallMin + 0.6f, 2.4f, ruined, Chance(0.75f) ? theme.wall : theme.wall2, theme.wall2);
            if (ruined) Blocker(center + dir * (r + 1.6f) + Vector3.up * 5f, new Vector3(seg, 10f, 1f), rot);
            if (Chance(0.45f)) Ivy(center + dir * (r + 0.36f), -dir, seg * 0.8f, h * N(0.4f, 0.75f), 8);
            if (jmap == 2 && rnd.NextDouble() < 0.35) StormRod(center + dir * (r + 0.6f));
            if ((jmap == 0 || jmap >= 3) && rnd.NextDouble() < 0.18) Rubble(center + dir * (r - 0.8f));
        }

        AreaGrowth(center, r, dir =>
        {
            foreach (var o in openings) if (Vector3.Angle(dir, o) < half + 6f) return true;
            return false;
        });

        // lights: braziers / crystals / rods around the edge
        int lights = index == 0 ? 2 : wild ? 10 : 5;
        for (int k = 0; k < lights; k++)
        {
            float a = (k + 0.5f) / lights * 360f + R(-15f, 15f);
            var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
            bool gap = false;
            foreach (var o in openings) if (Vector3.Angle(dir, o) < half + 8f) gap = true;
            if (gap) continue;
            var pos = center + dir * (r - 1.6f);
            if (jmap == 1) CrystalCluster(pos); else Brazier(pos);
        }

        // reflection probe + light shafts for each area
        var probeGo = new GameObject("AreaProbe"); probeGo.transform.SetParent(root, false); probeGo.transform.position = center + Vector3.up * 3f;
        var probe = probeGo.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        probe.size = new Vector3(r * 2f + 12f, 30f, r * 2f + 12f); probe.resolution = 64; probe.intensity = 0.7f;
        probe.clearFlags = ReflectionProbeClearFlags.SolidColor; probe.backgroundColor = lastFog * 0.7f;
        probeGo.AddComponent<ProbeRefresher>();
        for (int k = 0; k < 2; k++) Shaft(center + Quaternion.Euler(0, R(0, 360), 0) * Vector3.forward * R(2f, r * 0.7f), R(26f, 36f), R(3f, 5f));

    }

    static void Corridor(Vector3 ca, float ra, Vector3 cb, float rb, int index)
    {
        var d = cb - ca; d.y = 0; d.Normalize();
        var right = Vector3.Cross(Vector3.up, d);
        var pa = ca + d * (ra - 1f); var pb = cb - d * (rb - 1f);
        float len = Vector3.Distance(pa, pb);
        var mid = (pa + pb) * 0.5f;
        var rot = Quaternion.LookRotation(d);
        const float width = 9f;
        bool bridge = IsBridge(index);
        if (bridge)
        {
            BrokenBridge(pa, pb, rot);
            bridges.Add(new BridgeSpan { mid = mid, along = d, len = len, index = index });
        }
        else
        {
            var f = Solid(PrimitiveType.Cube, root, mid + Vector3.down * 0.5f, new Vector3(width + 7f, 1f, len), theme.floor);
            f.rotation = rot;
            var path = Deco(PrimitiveType.Cube, root, mid + Vector3.up * 0.01f, new Vector3(width * 0.55f, 0.02f, len), theme.wall2);
            path.rotation = rot;
            RoadWalls(pa + d * 4f, pb - d * 4f, rot, width * 0.5f);
            if (index == EscapeCorridor) EscapeRoad(pa, pb, rot);
        }

        // something to find on the way: an Ember Chest against one wall, and a light to walk toward
        if (index >= 0 && index < EscapeCorridor)
        {
            int side = rnd.NextDouble() < 0.5 ? -1 : 1;
            var cpos = Vector3.Lerp(pa, pb, bridge ? 0.22f : R(0.35f, 0.65f)) + right * side * (bridge ? 2.5f : width * 0.5f - 1.1f);
            EmberChest.Create(root, cpos, Quaternion.LookRotation(-right * side), theme.accent, theme.light, $"chest_{jmap}_{index}");
        }
        if (bridge || index == EscapeCorridor) return;
        if (jmap == 1) CrystalCluster(Vector3.Lerp(pa, pb, 0.5f) - right * (width * 0.5f - 0.8f));
        else Brazier(Vector3.Lerp(pa, pb, 0.5f) - right * (width * 0.5f - 0.9f));
        Shaft(Vector3.Lerp(pa, pb, R(0.3f, 0.7f)), R(24f, 32f), R(2.5f, 4f));
    }

    // Invisible walls from the edge of the road (or the narrower bridge) across to the ring wall, so nobody can
    // slip between a gate tower and the parapet and fall into the gorge.
    public static bool sealGates = true; // AutoTest -noseal: leave them out, to prove that the world check finds the gaps
    static void SealGate(Vector3 pos, Vector3 outward, bool bridge)
    {
        if (!sealGates) return;
        var rot = Quaternion.LookRotation(outward);
        float inner = bridge ? 3.9f : 5f;
        for (int s = -1; s <= 1; s += 2) Blocker(pos + rot * new Vector3(s * (inner + 4f), 4f, 0), new Vector3(8f, 9f, 1.2f), rot);
    }

    static Barrier Gate(Vector3 pos, Vector3 outward, bool closed)
    {
        var go = new GameObject("CombatGate");
        go.transform.SetParent(root, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation(outward);
        var col = go.AddComponent<BoxCollider>();
        col.size = new Vector3(11f, 8f, 1f); col.center = new Vector3(0, 4f, 0);
        var vis = new GameObject("Bars").transform; vis.SetParent(go.transform, false);
        // forged iron portcullis: round bars with spiked feet, riveted cross-beams, a dull ember seam at the base
        var A = GameAssets.I;
        var spike = WeaponMesh.Rod("gateSpike", 0.45f, 0.07f, 0.004f, 6);
        for (int i = -6; i <= 6; i++)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(b.GetComponent<Collider>());
            b.transform.SetParent(vis, false);
            b.transform.localPosition = new Vector3(i * 0.85f, 3.2f, 0);
            b.transform.localScale = new Vector3(0.13f, 2.9f, 0.13f);
            b.GetComponent<Renderer>().sharedMaterial = A.iron;
            WeaponMesh.Add(null, vis, spike, A.iron, new Vector3(i * 0.85f, 0.4f, 0), new Vector3(90, 0, 0), false, "Spike");
        }
        foreach (float y in new[] { 1.4f, 4.4f })
        {
            var cb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(cb.GetComponent<Collider>());
            cb.transform.SetParent(vis, false);
            cb.transform.localPosition = new Vector3(0, y, 0.02f); cb.transform.localScale = new Vector3(10.8f, 0.22f, 0.1f);
            cb.GetComponent<Renderer>().sharedMaterial = A.iron;
        }
        var seam = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(seam.GetComponent<Collider>());
        seam.transform.SetParent(vis, false);
        seam.transform.localPosition = new Vector3(0, 1.4f, -0.04f); seam.transform.localScale = new Vector3(10.6f, 0.05f, 0.04f);
        seam.GetComponent<Renderer>().sharedMaterial = jmap == 0 || jmap >= 3 ? A.rune : theme.accent;
        var top = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(top.GetComponent<Collider>());
        top.transform.SetParent(vis, false);
        top.transform.localPosition = new Vector3(0, 6.1f, 0); top.transform.localScale = new Vector3(11.4f, 0.35f, 0.35f);
        top.GetComponent<Renderer>().sharedMaterial = theme.wall;
        var l = new GameObject("GateLight").AddComponent<Light>();
        l.transform.SetParent(vis, false); l.transform.localPosition = new Vector3(0, 2.5f, -1f);
        l.type = LightType.Point; l.color = theme.light; l.range = 8f; l.intensity = 1.6f;
        var bar = go.AddComponent<Barrier>();
        bar.bars = vis; bar.col = col;
        bar.SetImmediate(closed);
        return bar;
    }

    static void GreatGate(Vector3 pos, Vector3 dir)
    {
        var rot = Quaternion.LookRotation(dir);
        var right = rot * Vector3.right;
        foreach (int s in new[] { -1, 1 })
        {
            Solid(PrimitiveType.Cube, root, pos + right * s * 4.6f + Vector3.up * 7f, new Vector3(2.4f, 14f, 2.4f), theme.wall, rot.eulerAngles);
            Deco(PrimitiveType.Cylinder, root, pos + right * s * 4.6f + Vector3.up * 14.25f, new Vector3(2f, 0.25f, 2f), GameAssets.I.iron); // fire bowl
            Flame(pos + right * s * 4.6f + Vector3.up * 14.4f, 1.1f, theme.light);
            PointLight(pos + right * s * 4.6f + Vector3.up * 13f - dir * 1.5f, theme.light, 14f, 2.6f, true, 0.4f);
        }
        Deco(PrimitiveType.Cube, root, pos + Vector3.up * 13.6f, new Vector3(12f, 1.6f, 2.6f), theme.wall, rot.eulerAngles);
        // the portal itself: a soft wall of light
        var A = GameAssets.I;
        if (A.shaft != null)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "Portal"; q.transform.SetParent(root, false);
            q.transform.position = pos + Vector3.up * 6.3f;
            q.transform.rotation = rot;
            q.transform.localScale = new Vector3(7f, 12.6f, 1f);
            var rr = q.GetComponent<Renderer>(); rr.sharedMaterial = A.shaft; rr.shadowCastingMode = ShadowCastingMode.Off;
            var mpb = new MaterialPropertyBlock(); mpb.SetColor("_TintColor", new Color(theme.light.r, theme.light.g, theme.light.b, 0.55f)); rr.SetPropertyBlock(mpb);
        }
        Solid(PrimitiveType.Cube, root, pos + dir * 1.2f + Vector3.up * 6f, new Vector3(9f, 12f, 1f), theme.wall).gameObject.GetComponent<Renderer>().enabled = false; // nothing behind the portal
        PointLight(pos - dir * 3f + Vector3.up * 3f, theme.light, 16f, 3f, true, 0.6f);
    }

    // ---------------------------------------------------------------- decoration helpers
    static void Brazier(Vector3 pos)
    {
        var A = GameAssets.I;
        Solid(PrimitiveType.Cube, root, pos + Vector3.up * 0.6f, new Vector3(0.45f, 1.2f, 0.45f), A.iron);
        Deco(PrimitiveType.Cube, root, pos + Vector3.up * 1.3f, new Vector3(1.1f, 0.3f, 1.1f), A.iron, new Vector3(0, 45, 0));
        Flame(pos + Vector3.up * 1.45f, 0.6f, jmap == 2 ? new Color(0.6f, 0.45f, 1f) : jmap == 1 ? new Color(0.45f, 0.75f, 1f) : jmap == 4 ? new Color(1f, 0.72f, 0.3f) : new Color(1f, 0.55f, 0.18f));
        PointLight(pos + Vector3.up * 2.3f, theme.light, 11f, 2.2f, true, jmap == 2 ? 0.9f : 0.6f);
    }

    static void CrystalCluster(Vector3 pos)
    {
        var A = GameAssets.I;
        for (int i = 0; i < 4; i++)
            Deco(PrimitiveType.Cube, root, pos + new Vector3(R(-0.6f, 0.6f), R(0.5f, 1.2f), R(-0.6f, 0.6f)), new Vector3(R(0.3f, 0.55f), R(1.2f, 2.6f), R(0.3f, 0.55f)), A.crystal, new Vector3(R(-25, 25), R(0, 360), R(-25, 25)));
        PointLight(pos + Vector3.up * 1.8f, theme.light, 9f, 1.8f, true, 0.25f);
    }

    static void StormRod(Vector3 pos)
    {
        var A = GameAssets.I;
        float h = R(5f, 8f);
        // iron lightning rod on a stone footing, crackling with storm-fire at the tip
        Deco(PrimitiveType.Cube, root, pos + Vector3.up * 0.4f, new Vector3(0.9f, 0.8f, 0.9f), A.obsidian, new Vector3(0, R(0, 90), 0));
        Deco(PrimitiveType.Cylinder, root, pos + Vector3.up * h * 0.5f, new Vector3(0.12f, h * 0.5f, 0.12f), A.iron);
        WeaponMesh.Add(null, root, WeaponMesh.Rod("rodTip", 0.7f, 0.09f, 0.004f, 6), A.iron, pos + Vector3.up * h, new Vector3(-90, 0, 0), false, "RodTip");
        Flame(pos + Vector3.up * (h + 0.55f), 0.22f, new Color(0.62f, 0.5f, 1f));
    }

    static void Rubble(Vector3 pos)
    {
        var A = GameAssets.I;
        float h = R(1.5f, 4.5f);
        Solid(PrimitiveType.Cube, root, pos + Vector3.up * h * 0.5f, new Vector3(1.4f, h, 1.4f), A.stone, new Vector3(R(-8, 8), R(0, 90), R(-8, 8)));
        Deco(PrimitiveType.Cube, root, pos + new Vector3(R(-1.5f, 1.5f), 0.3f, R(-1.5f, 1.5f)), Vector3.one * R(0.5f, 1.1f), A.stone, new Vector3(R(0, 90), R(0, 90), R(0, 90)));
    }

    static void Shaft(Vector3 foot, float len, float width)
    {
        var A = GameAssets.I;
        if (A.shaft == null) return;
        var down = Quaternion.Euler(lastSunEuler) * Vector3.forward;
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = "LightShaft"; go.transform.SetParent(root, false);
        go.transform.position = foot - down * len * 0.5f;
        go.transform.localScale = new Vector3(width, len, 1f);
        var rr = go.GetComponent<Renderer>(); rr.sharedMaterial = A.shaft; rr.shadowCastingMode = ShadowCastingMode.Off;
        var sc = Color.Lerp(lastSunColor, Color.white, 0.2f);
        var mpb = new MaterialPropertyBlock(); mpb.SetColor("_TintColor", new Color(sc.r, sc.g, sc.b, 0.05f)); rr.SetPropertyBlock(mpb);
        go.AddComponent<AxisBillboard>().axis = -down;
    }
}

// Glowing gate that seals a combat area (rises from the ground) and opens when the fight is won.
public class Barrier : MonoBehaviour
{
    public Transform bars;
    public BoxCollider col;
    bool closed;
    float y;

    public bool Closed => closed;
    public void SetImmediate(bool c) { closed = c; y = c ? 0f : -7f; Apply(); }
    public void Set(bool c)
    {
        if (c == closed) return;
        closed = c;
        SFX.Play(c ? SFX.S.Boom : SFX.S.Spawn, 0.6f, c ? 0.8f : 1.2f);
        FX.Shards(transform.position + Vector3.up, GameAssets.I.shard, 8, 5f, 0.1f);
    }
    void Update()
    {
        float target = closed ? 0f : -7f;
        if (Mathf.Abs(y - target) < 0.001f) return;
        y = Mathf.MoveTowards(y, target, Time.deltaTime * (closed ? 16f : 6f));
        Apply();
    }
    void Apply()
    {
        if (bars != null) { bars.localPosition = new Vector3(0, y, 0); bars.gameObject.SetActive(y > -6.9f); }
        if (col != null) col.enabled = closed;
    }
}

// Loot chest along the path: walk up to it to open. Alternates +max health and +damage.
public class EmberChest : MonoBehaviour
{
    public static int opened;
    string id;
    Transform lid; Light glow; bool open; float t;

    public static void Create(Transform parent, Vector3 pos, Quaternion rot, Material accent, Color light, string id)
    {
        var A = GameAssets.I;
        var go = new GameObject("EmberChest"); go.transform.SetParent(parent, false);
        go.transform.position = pos; go.transform.rotation = rot;
        var c = go.AddComponent<EmberChest>();
        c.id = id; c.open = SaveGame.IsFound(id); // already looted in this story
        Transform P(Transform par, Vector3 lp, Vector3 sc, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(par, false); g.transform.localPosition = lp; g.transform.localScale = sc;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g.transform;
        }
        P(go.transform, new Vector3(0, 0.38f, 0), new Vector3(1.3f, 0.76f, 0.85f), A.leather);
        P(go.transform, new Vector3(0, 0.38f, 0), new Vector3(1.36f, 0.12f, 0.9f), A.gold);
        P(go.transform, new Vector3(0, 0.62f, 0.44f), new Vector3(0.22f, 0.26f, 0.05f), accent);
        c.lid = new GameObject("Lid").transform; c.lid.SetParent(go.transform, false); c.lid.localPosition = new Vector3(0, 0.76f, -0.42f);
        P(c.lid, new Vector3(0, 0.12f, 0.42f), new Vector3(1.34f, 0.24f, 0.88f), A.leather);
        P(c.lid, new Vector3(0, 0.12f, 0.42f), new Vector3(0.14f, 0.27f, 0.92f), A.gold);
        c.glow = new GameObject("ChestGlow").AddComponent<Light>();
        c.glow.transform.SetParent(go.transform, false); c.glow.transform.localPosition = new Vector3(0, 1.4f, 0.6f);
        c.glow.type = LightType.Point; c.glow.color = Color.Lerp(light, new Color(1f, 0.8f, 0.4f), 0.5f); c.glow.range = 5f; c.glow.intensity = 1.4f;
        var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.45f, 0); bc.size = new Vector3(1.3f, 0.9f, 0.85f);
    }

    void Update()
    {
        t += Time.deltaTime;
        if (!open)
        {
            if (glow != null) glow.intensity = 1.2f + Mathf.Sin(t * 3f) * 0.5f;
            var p = PlayerController.I;
            if (p != null && !p.health.IsDead && Vector3.Distance(p.transform.position, transform.position) < 2.4f) Open(p);
            return;
        }
        lid.localRotation = Quaternion.Slerp(lid.localRotation, Quaternion.Euler(-105f, 0, 0), Time.deltaTime * 8f);
        if (glow != null) glow.intensity = Mathf.MoveTowards(glow.intensity, 0f, Time.deltaTime * 1.5f);
    }

    void Open(PlayerController p)
    {
        open = true;
        var A = GameAssets.I;
        FX.Shards(transform.position + Vector3.up, A.gold, 18, 6f, 0.1f);
        FX.Ring(transform.position, A.shockwave, 2.5f, 0.4f);
        SFX.Play(SFX.S.Pickup, 1f, 0.8f);
        if (glow != null) glow.intensity = 6f;
        string reward;
        if (opened % 2 == 0)
        {
            PlayerController.bonusHealth += 20f;
            p.health.maxHealth += 20f; p.health.Heal(p.health.maxHealth);
            reward = "+20 MAX HEALTH";
        }
        else
        {
            PlayerController.bonusDamage += 0.08f;
            reward = "+8% DAMAGE";
        }
        opened++;
        Upgrades.shards += 40;
        reward += "   +40 SHARDS";
        SaveGame.MarkFound(id);
        GameManager.I?.ShowMessage("EMBER CHEST", 1.6f);
        GameManager.I?.ShowWeapon(reward);
    }
}

// Keeps a weather / mist emitter centred on the hero as they travel.
public class FollowPlayer : MonoBehaviour
{
    float y;
    void Start() { y = transform.position.y; }
    void LateUpdate()
    {
        var p = PlayerController.I; if (p == null) return;
        var pp = p.transform.position;
        transform.position = new Vector3(pp.x, y, pp.z);
    }
}
