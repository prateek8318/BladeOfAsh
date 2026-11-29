using System.Collections.Generic;
using UnityEngine;

// Realm geometry is built from hugely scaled primitives, whose stock UVs stretch one texture tile
// across a whole 10m wall. Instead of an expensive triplanar shader we bake world-scaled UVs into a
// copy of each mesh once, at build time, so the cheap Standard shader shows stone at real size:
//  - boxes/planes: box projection by the world-space face normal
//  - cylinders/spheres: their own wrap-around UVs scaled by the real circumference/height
// UV0 = surface texture (metres / tile), UV1 = large-scale macro variation (Standard's detail map).
public static class WorldUV
{
    const float MacroScale = 7.3f;

    public static void ApplyAll(Transform root)
    {
        var A = GameAssets.I;
        if (A == null || A.worldMats == null || A.worldMats.Length == 0) return;
        var tiling = new Dictionary<Material, float>();
        for (int i = 0; i < A.worldMats.Length; i++)
            if (A.worldMats[i] != null) tiling[A.worldMats[i]] = i < A.worldTiling.Length ? A.worldTiling[i] : 3f;

        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var m = r.sharedMaterial;
            if (m == null || !tiling.TryGetValue(m, out float tile)) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            mf.sharedMesh = Bake(mf.sharedMesh, r.transform, tile);
        }
    }

    static Mesh Bake(Mesh src, Transform t, float tile)
    {
        var verts = src.vertices; var normals = src.normals; var uvs = src.uv;
        var L = t.localToWorldMatrix;
        var N = L.inverse.transpose;
        var s = t.lossyScale;
        string n = src.name;
        bool cyl = n.StartsWith("Cylinder"), sph = n.StartsWith("Sphere") || n.StartsWith("Capsule");
        float diam = (Mathf.Abs(s.x) + Mathf.Abs(s.z)) * 0.5f;
        // offset each object so neighbouring copies don't line up texture-for-texture
        var o = t.position; var shift = new Vector2(o.x * 0.37f + o.z * 0.11f, o.y * 0.23f + o.z * 0.29f);

        var uv0 = new Vector2[verts.Length]; var uv1 = new Vector2[verts.Length];
        for (int i = 0; i < verts.Length; i++)
        {
            Vector2 w;
            if (cyl && Mathf.Abs(normals[i].y) < 0.5f)
                w = new Vector2(uvs[i].x * Mathf.PI * diam, verts[i].y * Mathf.Abs(s.y)) + shift;
            else if (sph)
                w = new Vector2(uvs[i].x * Mathf.PI * diam, uvs[i].y * Mathf.PI * 0.5f * Mathf.Abs(s.y)) + shift;
            else
            {
                var wp = L.MultiplyPoint3x4(verts[i]);
                var wn = N.MultiplyVector(normals[i]);
                float ax = Mathf.Abs(wn.x), ay = Mathf.Abs(wn.y), az = Mathf.Abs(wn.z);
                w = ay >= ax && ay >= az ? new Vector2(wp.x, wp.z) : ax >= az ? new Vector2(wp.z, wp.y) : new Vector2(wp.x, wp.y);
            }
            uv0[i] = w / tile;
            uv1[i] = w / (tile * MacroScale) + new Vector2(0.31f, 0.17f);
        }
        var m = Object.Instantiate(src);
        m.name = src.name + "_world";
        m.uv = uv0; m.uv2 = uv1;
        m.RecalculateTangents();
        return m;
    }
}
