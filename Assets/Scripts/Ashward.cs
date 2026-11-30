using UnityEngine;

// The Ashward: a kite shield of dark steel with an ember seam. It unfolds on the left arm while blocking.
public class Ashward : MonoBehaviour
{
    float open, recoil;
    Transform owner;
    float size;

    public bool Open => open > 0.1f;
    public void Bump(float amount) { recoil = Mathf.Max(recoil, amount); }

    public static Ashward Create(Transform owner, float size, Material glow)
    {
        var go = new GameObject("Ashward");
        go.transform.SetParent(owner, false);
        var s = go.AddComponent<Ashward>();
        s.owner = owner; s.size = size;
        var A = GameAssets.I;
        Add(go.transform, Plate("ashward_rim", 0.43f, 0.66f, 0.028f), A.gold, Vector3.zero);
        Add(go.transform, Plate("ashward_face", 0.39f, 0.61f, 0.05f), A.darkSteel, new Vector3(0, 0, 0.012f));
        Add(go.transform, Plate("ashward_inner", 0.21f, 0.37f, 0.05f), A.steel, new Vector3(0, 0.02f, 0.034f));
        Add(go.transform, Plate("ashward_seam", 0.022f, 0.34f, 0.05f), glow, new Vector3(0, 0.02f, 0.05f));
        Add(go.transform, WeaponMesh.Pommel("ashward_boss", 0.075f, 0.09f), A.gold, new Vector3(0, 0.1f, 0.07f));
        go.transform.localScale = Vector3.zero;
        return s;
    }

    static void Add(Transform parent, Mesh m, Material mat, Vector3 pos) => WeaponMesh.Add(null, parent, m, mat, pos);

    // Kite outline (flat shoulders tapering to a point), curved round the arm, with a front, a back and an edge.
    static readonly System.Collections.Generic.Dictionary<string, Mesh> cache = new System.Collections.Generic.Dictionary<string, Mesh>();
    static Mesh Plate(string key, float halfW, float halfH, float thick)
    {
        if (cache.TryGetValue(key, out var m) && m != null) return m;
        const int rows = 14, cols = 8;
        var v = new System.Collections.Generic.List<Vector3>(); var uv = new System.Collections.Generic.List<Vector2>();
        var t = new System.Collections.Generic.List<int>();
        for (int side = 0; side < 2; side++)
        {
            int start = v.Count;
            for (int r = 0; r <= rows; r++)
            {
                float k = r / (float)rows; // 0 = the point at the bottom, 1 = the top edge
                float w = halfW * (k < 0.6f ? Mathf.Sin(k / 0.6f * Mathf.PI * 0.5f) : 1f - 0.14f * Mathf.Pow((k - 0.6f) / 0.4f, 2f));
                for (int c = 0; c <= cols; c++)
                {
                    float x = Mathf.Lerp(-w, w, c / (float)cols);
                    float y = Mathf.Lerp(-halfH, halfH, k);
                    v.Add(new Vector3(x, y, -x * x * 0.65f - y * y * 0.08f - (side == 0 ? 0f : thick)));
                    uv.Add(new Vector2(x, y));
                }
            }
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int a = start + r * (cols + 1) + c, b = a + 1, d = a + cols + 1, e = d + 1;
                    if (side == 0) t.AddRange(new[] { a, b, d, b, e, d }); else t.AddRange(new[] { a, d, b, b, d, e });
                }
        }
        // edge strips between the two faces
        int n = (rows + 1) * (cols + 1);
        void Strip(int a, int b)
        {
            int i = v.Count;
            foreach (int k in new[] { a, b, a + n, b + n }) { v.Add(v[k]); uv.Add(uv[k]); }
            t.AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2, i, i + 2, i + 1, i + 1, i + 2, i + 3 }); // seen from both sides
        }
        for (int r = 0; r < rows; r++)
        {
            Strip(r * (cols + 1), (r + 1) * (cols + 1));
            Strip(r * (cols + 1) + cols, (r + 1) * (cols + 1) + cols);
        }
        for (int c = 0; c < cols; c++) Strip(rows * (cols + 1) + c, rows * (cols + 1) + c + 1);
        m = new Mesh { name = key };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        return cache[key] = m;
    }

    // Called after the animation has posed the arm.
    public void Follow(Vector3 hand, bool raised)
    {
        open = Mathf.MoveTowards(open, raised ? 1f : 0f, Time.deltaTime * 9f);
        recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 2.2f);
        float k = open * open * (3f - 2f * open);
        transform.localScale = Vector3.one * k * size * 0.88f;
        if (k <= 0f) return;
        // in front of the hand, but always somewhere that covers the chest
        var local = owner.InverseTransformPoint(hand);
        local = new Vector3(Mathf.Clamp(local.x, -0.32f, 0.05f), Mathf.Clamp(local.y, 0.95f, 1.2f) * size, Mathf.Clamp(local.z, 0.3f, 0.5f) + 0.16f - recoil * 0.3f);
        transform.localPosition = local;
        transform.localRotation = Quaternion.Euler(-recoil * 25f - (1f - k) * 50f, -8f, 4f);
    }
}
