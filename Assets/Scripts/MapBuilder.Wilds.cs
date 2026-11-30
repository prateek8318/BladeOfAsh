using System.Collections.Generic;
using UnityEngine;

// The large open areas between battles (see Quests): a field to search for Ash Memories,
// a stepped tower to climb behind a four-stone riddle, the escape road and the campsite.
public class WildsArea
{
    public string name;
    public Vector3 center;
    public float radius;
    public Barrier exit;
}

// A wall the hero can climb. transform.position is the middle of its foot and
// transform.forward points out of the wall, toward the climber.
public class ClimbSurface : MonoBehaviour
{
    public static readonly List<ClimbSurface> All = new List<ClimbSurface>();
    public float width = 3f, height = 5f;
    public bool locked;
    public GameObject holds;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public Vector3 Foot => transform.position + transform.forward * 0.9f;
    public Vector3 Top => transform.position - transform.forward * 1f + Vector3.up * height;

    public void SetLocked(bool l)
    {
        locked = l;
        if (holds != null) holds.SetActive(!l);
    }
}

public static partial class MapBuilder
{
    public static readonly List<WildsArea> Wilds = new List<WildsArea>();   // 0 = search field, 1 = tower
    public static readonly List<Vector3> SeekSpots = new List<Vector3>();   // where the Ash Memories lie
    public static readonly List<Vector3> RuneSpots = new List<Vector3>();   // riddle stones, in Quests.RuneName order
    public static readonly List<Vector3> ClimbRoute = new List<Vector3>();  // ground to beacon (AutoTest follows it)
    public static readonly List<Vector3> EscapeRoute = new List<Vector3>(); // the gaps between the obstacles
    public static ClimbSurface TowerDoor;
    public static Vector3 BeaconPos, EscapeFrom, EscapeTo;
    public static readonly Vector3 CampPos = new Vector3(0f, 0f, 1300f);

    static void ClearWilds()
    {
        Wilds.Clear(); SeekSpots.Clear(); RuneSpots.Clear(); ClimbRoute.Clear(); EscapeRoute.Clear();
        TowerDoor = null;
    }

    // Wooden pegs and vines mark every wall that can be climbed.
    static ClimbSurface Climbable(Vector3 foot, Vector3 outward, float width, float height)
    {
        var go = new GameObject("ClimbSurface");
        go.transform.SetParent(root, false);
        go.transform.SetPositionAndRotation(foot, Quaternion.LookRotation(outward));
        var c = go.AddComponent<ClimbSurface>();
        c.width = width; c.height = height;
        c.holds = new GameObject("Holds");
        c.holds.transform.SetParent(go.transform, false);
        var rot = go.transform.rotation;
        int row = 0;
        for (float y = 0.5f; y < height; y += 0.55f, row++)
            for (int s = -1; s <= 1; s += 2)
                Deco(PrimitiveType.Cube, c.holds.transform, foot + rot * new Vector3(s * width * 0.22f + (row % 2 == 0 ? 0.2f : -0.2f), y, 0.12f),
                    new Vector3(0.6f, 0.13f, 0.3f), GameAssets.I.wood, rot.eulerAngles);
        for (int s = -1; s <= 1; s += 2)
            Deco(PrimitiveType.Cube, c.holds.transform, foot + rot * new Vector3(s * width * 0.5f, height * 0.5f, 0.06f), new Vector3(0.12f, height, 0.12f), theme.accent, rot.eulerAngles);
        PointLight(foot + outward * 1.5f + Vector3.up * 1.8f, theme.light, 7f, 1.3f, true, 0.2f);
        return c;
    }

    // Directions around a clearing that stay away from its two gateways.
    static List<Vector3> FreeDirections(List<Vector3> openings, int want)
    {
        for (float apart = 60f; apart > 15f; apart -= 6f)
        {
            var found = new List<Vector3>();
            for (int a = 0; a < 360; a += 6)
            {
                var d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                bool ok = true;
                foreach (var o in openings) if (Vector3.Angle(d, o) < 34f) ok = false;
                foreach (var f in found) if (Vector3.Angle(d, f) < apart) ok = false;
                if (ok) found.Add(d);
            }
            if (found.Count >= want) return found;
        }
        return new List<Vector3> { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, (Vector3.right + Vector3.back).normalized };
    }

    static void ScatterWild(Vector3 center, float r, float clear)
    {
        for (int i = 0; i < 1100; i++)
            GrassTuft(center + Quaternion.Euler(0, N(0f, 360f), 0) * Vector3.forward * Mathf.Lerp(clear, r - 0.5f, Mathf.Sqrt(N(0f, 1f))), N(0.3f, 0.85f));
        for (int i = 0; i < 24; i++)
        {
            var p = center + Quaternion.Euler(0, N(0f, 360f), 0) * Vector3.forward * N(r * 0.82f, r - 2f);
            if (Chance(0.6f)) PlantTree(p, N(0.8f, 1.3f)); else Boulder(p, N(0.8f, 1.8f), theme.wall2);
            Bush(p + new Vector3(N(-2f, 2f), 0, N(-2f, 2f)), N(0.6f, 1.1f));
        }
    }

    // ---------------------------------------------------------------- 1: the field of memories
    static void SearchField(Vector3 c, float r, List<Vector3> openings)
    {
        Material m = theme.wall, trim = theme.wall2;
        var dirs = FreeDirections(openings, Quests.SeekCount);
        for (int i = 0; i < Quests.SeekCount; i++)
        {
            var p = c + dirs[i] * r * (i % 2 == 0 ? 0.66f : 0.5f);
            var rot = Quaternion.LookRotation(-dirs[i]); // faces the middle of the field
            Vector3 At(float x, float y, float z) => p + rot * new Vector3(x, y, z);
            switch (i)
            {
                case 0: // a roofless house: open at the back, with a doorway in front so it is never a dead end
                    for (int s = -1; s <= 1; s += 2) CurtainWall(At(s * 3.1f, 0, 4f), rot, 2.8f, 4f, 0.9f, false, m, trim);
                    CurtainWall(At(-4.2f, 0, 0), rot * Quaternion.Euler(0, 90, 0), 8f, 4.4f, 0.9f, true, m, trim);
                    CurtainWall(At(4.2f, 0, 0), rot * Quaternion.Euler(0, 90, 0), 8f, 4.4f, 0.9f, true, m, trim);
                    SeekSpots.Add(At(0, 0, 1f));
                    break;
                case 1: // a watch platform: the first thing in the realm to climb
                {
                    const float h = 5.2f;
                    Stone(At(0, h * 0.5f, 0), new Vector3(5.5f, h, 5.5f), m, rot, true);
                    Stone(At(0, h - 0.2f, 0), new Vector3(5.9f, 0.3f, 5.9f), trim, rot);
                    Climbable(At(0, 0, 2.95f), rot * Vector3.forward, 2.6f, h);
                    SeekSpots.Add(At(0, h, -0.8f));
                    break;
                }
                case 2: // broken arches
                    for (int k = -1; k <= 1; k++) Arch(At(k * 4.6f, 0, 0), rot, 2f, 3f, 1f, k != 0, m, trim);
                    SeekSpots.Add(At(0, 0, -2.5f));
                    break;
                case 3: // standing stones
                    for (int k = 0; k < 7; k++)
                    {
                        var q = p + Quaternion.Euler(0, k * 51.4f, 0) * Vector3.forward * 4.2f;
                        float h = N(2.2f, 3.8f);
                        Stone(q + Vector3.up * h * 0.5f, new Vector3(1.1f, h, 0.7f), trim, Quaternion.Euler(N(-7f, 7f), k * 51.4f, N(-7f, 7f)), true);
                    }
                    SeekSpots.Add(p);
                    break;
                default: // a fallen tower in a thicket
                    RoundTower(At(0, 0, -5f), 2.4f, 8f, 2, m, trim);
                    for (int k = 0; k < 5; k++) Bush(At(N(-4f, 4f), 0, N(-2f, 3f)), N(0.9f, 1.4f));
                    SeekSpots.Add(At(0, 0, 0.5f));
                    break;
            }
        }
        ScatterWild(c, r, 5f);
    }

    // ---------------------------------------------------------------- 2: the riddle and the tower
    static void ClimbTower(Vector3 c, float r, List<Vector3> openings)
    {
        var face = Quaternion.LookRotation(openings[0]); // the first climb faces the way in
        Vector3 At(float x, float y, float z) => c + face * new Vector3(x, y, z);

        // three stacked blocks; each climb is on the next side, so you circle the tower on its ledges
        float[] half = { 7f, 4.5f, 2.2f }, top = { 5f, 10f, 15.5f };
        float y0 = 0f;
        for (int t = 0; t < 3; t++)
        {
            float h = top[t] - y0;
            Stone(At(0, y0 + h * 0.5f, 0), new Vector3(half[t] * 2f, h, half[t] * 2f), t == 1 ? theme.wall2 : theme.wall, face, true);
            Stone(At(0, top[t] - 0.25f, 0), new Vector3(half[t] * 2f + 0.3f, 0.3f, half[t] * 2f + 0.3f), theme.wall2, face);
            y0 = top[t];
        }
        TowerDoor = Climbable(At(0, 0, half[0] + 0.2f), face * Vector3.forward, 3f, top[0]);
        var second = Climbable(At(half[1] + 0.2f, top[0], 0), face * Vector3.right, 3f, top[1] - top[0]);
        var third = Climbable(At(0, top[1], -half[2] - 0.2f), face * Vector3.back, 2.4f, top[2] - top[1]);
        BeaconPos = At(0, top[2], 0);
        float l1 = (half[0] + half[1]) * 0.5f, l2 = (half[1] + half[2]) * 0.5f; // middle of each ledge
        ClimbRoute.AddRange(new[]
        {
            TowerDoor.Foot, TowerDoor.Top, At(l1, top[0], l1), second.Foot,
            second.Top, At(l2, top[1], -l2), third.Foot, third.Top, BeaconPos,
        });

        // the unlit beacon
        Deco(PrimitiveType.Cylinder, root, BeaconPos + Vector3.up * 0.35f, new Vector3(1.1f, 0.35f, 1.1f), GameAssets.I.iron);

        // four riddle stones around it
        var dirs = FreeDirections(openings, 4);
        for (int i = 0; i < 4; i++)
        {
            var p = c + dirs[i] * r * 0.66f;
            var rot = Quaternion.LookRotation(-dirs[i]);
            Stone(p + Vector3.up * 0.2f, new Vector3(2.6f, 0.4f, 2.6f), theme.wall2, rot);
            Stone(p + Vector3.up * 1.7f, new Vector3(1.2f, 3f, 0.7f), theme.wall, rot, true);
            Stone(p + rot * new Vector3(0, 2f, 0.38f), new Vector3(0.12f, 1.4f, 0.06f), theme.accent, rot);
            RuneSpots.Add(p);
        }
        ScatterWild(c, r, 13f);
    }

    // ---------------------------------------------------------------- 3: the escape road
    static void EscapeRoad(Vector3 pa, Vector3 pb, Quaternion rot)
    {
        EscapeFrom = pa; EscapeTo = pb;
        float len = Vector3.Distance(pa, pb);
        int side = 1;
        for (float z = 22f; z < len - 16f; z += 15f, side = -side)
        {
            // a fallen wall blocks one side of the road: swerve round it
            var mid = pa + rot * new Vector3(side * 1.9f, 0, z);
            CurtainWall(mid, rot, 4.8f, 2.6f, 1f, false, theme.wall, theme.wall2);
            EscapeRoute.Add(pa + rot * new Vector3(-side * 2.6f, 0, z - 2f));
            EscapeRoute.Add(pa + rot * new Vector3(-side * 2.6f, 0, z + 2f));
        }
        EscapeRoute.Add(pb);
    }

    // ---------------------------------------------------------------- the campsite between chapters
    static void BuildCamp()
    {
        var A = GameAssets.I;
        Solid(PrimitiveType.Cube, root, CampPos + Vector3.down * 0.5f, new Vector3(40f, 1f, 40f), theme.floor).GetComponent<Renderer>().enabled = false;
        Deco(PrimitiveType.Cylinder, root, CampPos + Vector3.down * 0.5f, new Vector3(30f, 0.5f, 30f), theme.floor);
        TerrainMesh("CampLand", new Bounds(CampPos, new Vector3(200f, 0, 200f)), 4f, (x, z) =>
        {
            float d = new Vector2(x - CampPos.x, z - CampPos.z).magnitude - 14f;
            return d < 0f ? -0.3f : Hills(x, z, d);
        });
        for (int k = 0; k < 4; k++) // crossed logs
            Deco(PrimitiveType.Cylinder, root, CampPos + Vector3.up * 0.18f, new Vector3(0.2f, 0.8f, 0.2f), A.treeBark, new Vector3(80f, k * 45f, 0));
        for (int k = 0; k < 11; k++)
            Boulder(CampPos + Quaternion.Euler(0, k * 32.7f, 0) * Vector3.forward * 1.15f, N(0.2f, 0.3f), theme.wall2);
        Flame(CampPos + Vector3.up * 0.3f, 1f, new Color(1f, 0.55f, 0.18f));
        PointLight(CampPos + Vector3.up * 1.8f, new Color(1f, 0.6f, 0.28f), 15f, 3.2f, true, 0.5f);
        foreach (float a in new[] { 60f, 180f, 300f })
            Deco(PrimitiveType.Cylinder, root, CampPos + Quaternion.Euler(0, a, 0) * Vector3.forward * 4.8f + Vector3.up * 0.3f, new Vector3(0.6f, 1.3f, 0.6f), A.treeBark, new Vector3(0, a, 90f));
        for (int k = 0; k < 22; k++)
        {
            var p = CampPos + Quaternion.Euler(0, k * 16.4f + N(-5f, 5f), 0) * Vector3.forward * N(10f, 14f);
            if (Chance(0.65f)) PlantTree(p, N(0.8f, 1.4f)); else Bush(p, N(0.8f, 1.4f));
        }
        for (int k = 0; k < 260; k++)
            GrassTuft(CampPos + Quaternion.Euler(0, N(0f, 360f), 0) * Vector3.forward * N(3f, 14f), N(0.25f, 0.7f));
    }
}
