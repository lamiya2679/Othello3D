// MeshKit.cs - small procedural meshes and primitive helpers shared by the arena and characters.
using System.Collections.Generic;
using UnityEngine;

namespace OthelloArena
{
    public static class MeshKit
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        /// <summary>Primitive child with no collider.</summary>
        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat,
                                      Vector3? euler = null, bool shadows = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static GameObject MeshObj(Mesh mesh, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat,
                                         Vector3? euler = null, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static GameObject Empty(string name, Transform parent, Vector3 localPos, Vector3? euler = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
            return go;
        }

        /// <summary>Closed frustum (cone when topRadius = 0) along +Y, height 1, base at y = 0.
        /// arc &lt; 360 gives an open shell (capes); flare bends the side outward.</summary>
        public static Mesh Frustum(float bottomRadius, float topRadius, int segments = 32, float arcDeg = 360f, float flare = 0f, int rings = 6)
        {
            string key = $"fr{bottomRadius}_{topRadius}_{segments}_{arcDeg}_{flare}_{rings}";
            if (cache.TryGetValue(key, out var m)) return m;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();
            bool closed = arcDeg >= 359.9f;
            int cols = closed ? segments + 1 : segments + 1;
            float arc = arcDeg * Mathf.Deg2Rad;
            float start = closed ? 0 : -arc / 2f + Mathf.PI;     // open shells face -Z (back)
            for (int r = 0; r <= rings; r++)
            {
                float t = (float)r / rings;
                float radius = Mathf.Lerp(bottomRadius, topRadius, t) + flare * Mathf.Pow(1 - t, 2f);
                for (int s = 0; s < cols; s++)
                {
                    float a = start + arc * s / segments;
                    verts.Add(new Vector3(Mathf.Sin(a) * radius, t, Mathf.Cos(a) * radius));
                    uvs.Add(new Vector2((float)s / segments, t));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segments; s++)
                {
                    int a = r * cols + s, b = a + 1, c = a + cols, d = c + 1;
                    tris.AddRange(new[] { a, b, c, b, d, c });   // outward facing
                    if (!closed) tris.AddRange(new[] { a, c, b, b, c, d });   // double sided shell
                }
            if (closed)
            {
                int cb = verts.Count; verts.Add(Vector3.zero); uvs.Add(new Vector2(0.5f, 0));
                for (int s = 0; s < segments; s++) tris.AddRange(new[] { cb, s, s + 1 });
                if (topRadius > 0.0001f)
                {
                    int ct = verts.Count; verts.Add(Vector3.up); uvs.Add(new Vector2(0.5f, 1));
                    int o = rings * cols;
                    for (int s = 0; s < segments; s++) tris.AddRange(new[] { ct, o + s + 1, o + s });
                }
            }
            m = new Mesh { name = key };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.SetUVs(0, uvs);
            m.RecalculateNormals();
            m.RecalculateBounds();
            cache[key] = m;
            return m;
        }

        /// <summary>Torus in the XZ plane, major radius 0.5, scaled by the transform.</summary>
        public static Mesh Torus(float minor = 0.08f, int seg = 32, int side = 10)
        {
            string key = $"torus{minor}_{seg}_{side}";
            if (cache.TryGetValue(key, out var m)) return m;
            var verts = new List<Vector3>(); var tris = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = 2 * Mathf.PI * i / seg;
                var c = new Vector3(Mathf.Cos(a) * 0.5f, 0, Mathf.Sin(a) * 0.5f);
                for (int j = 0; j <= side; j++)
                {
                    float b = 2 * Mathf.PI * j / side;
                    verts.Add(c + c.normalized * Mathf.Cos(b) * minor + Vector3.up * Mathf.Sin(b) * minor);
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < side; j++)
                {
                    int a = i * (side + 1) + j, b = a + side + 1;
                    tris.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                }
            m = new Mesh { name = key };
            m.SetVertices(verts); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            cache[key] = m;
            return m;
        }

        /// <summary>Flat half-disc (arch top) in the XY plane, radius 0.5, facing -Z.</summary>
        public static Mesh HalfDisc(int seg = 24)
        {
            string key = "halfdisc" + seg;
            if (cache.TryGetValue(key, out var m)) return m;
            var verts = new List<Vector3> { Vector3.zero }; var tris = new List<int>(); var uvs = new List<Vector2> { new Vector2(0.5f, 0) };
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.PI * i / seg;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, 0));
                uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, Mathf.Sin(a)));
            }
            for (int i = 1; i <= seg; i++) tris.AddRange(new[] { 0, i + 1, i });
            m = new Mesh { name = key };
            m.SetVertices(verts); m.SetTriangles(tris, 0); m.SetUVs(0, uvs);
            m.RecalculateNormals(); m.RecalculateBounds();
            cache[key] = m;
            return m;
        }
    }
}
