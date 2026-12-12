using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_CustomTub : MonoBehaviour
{
    [SerializeField, Min(0.3f)] float width = 1.8f;
    [SerializeField, Min(0.3f)] float depth = 1.4f;
    [SerializeField, Min(0.2f)] float height = 0.6f;
    [SerializeField, Min(0.035f)] float wallThickness = 0.11f;
    [SerializeField, Min(0.02f)] float cornerCut = 0.09f;

    Mesh mesh;
    MeshFilter filter;
    bool dirty;

    void OnEnable()
    {
        filter = GetComponent<MeshFilter>();
        mesh = new Mesh { name = "Stone Bath Shell", hideFlags = HideFlags.HideAndDontSave };
        filter.sharedMesh = mesh;
        Rebuild();
    }

    void OnValidate() => dirty = true;

    void Update()
    {
        if (mesh && dirty) Rebuild();
    }

    void OnDisable()
    {
        if (!mesh) return;
        if (filter && filter.sharedMesh == mesh) filter.sharedMesh = null;
        if (Application.isPlaying) Destroy(mesh);
        else DestroyImmediate(mesh);
        mesh = null;
    }

    void Rebuild()
    {
        dirty = false;
        float w = Mathf.Max(0.15f, width * 0.5f);
        float d = Mathf.Max(0.15f, depth * 0.5f);
        float h = Mathf.Max(0.2f, height);
        float thickness = Mathf.Clamp(wallThickness, 0.035f, Mathf.Min(w, d) * 0.4f);
        float bevel = thickness * 0.23f;
        float cut = Mathf.Clamp(cornerCut, 0.02f, Mathf.Min(w, d) * 0.45f);

        var profiles = new[]
        {
            Ring(w - bevel, d - bevel, cut, 0),
            Ring(w, d, cut, bevel),
            Ring(w, d, cut, h - bevel),
            Ring(w - bevel, d - bevel, cut, h),
            Ring(w - thickness + bevel, d - thickness + bevel, cut, h),
            Ring(w - thickness, d - thickness, cut, h - bevel),
            Ring(w - thickness, d - thickness, cut, bevel * 2)
        };
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();

        void AddFace(Vector3 a, Vector3 b, Vector3 c, Vector3 e, Vector2[] coordinates)
        {
            int start = vertices.Count;
            vertices.AddRange(new[] { a, b, c, e });
            uv.AddRange(coordinates);
            triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }

        for (int ring = 0; ring < profiles.Length - 1; ring++)
        {
            var from = profiles[ring];
            var to = profiles[ring + 1];
            float distance = 0;
            for (int i = 0; i < from.Length; i++)
            {
                int next = (i + 1) % from.Length;
                float length = Vector3.Distance(from[i], from[next]);
                float span = Vector3.Distance(from[i], to[i]);
                AddFace(from[i], to[i], to[next], from[next], new[]
                {
                    new Vector2(distance, 0), new Vector2(distance, span),
                    new Vector2(distance + length, span), new Vector2(distance + length, 0)
                });
                distance += length;
            }
        }

        void Cap(Vector3[] ring, bool up)
        {
            int center = vertices.Count;
            vertices.Add(Vector3.up * ring[0].y);
            uv.Add(Vector2.zero);
            foreach (Vector3 point in ring)
            {
                vertices.Add(point);
                uv.Add(new Vector2(point.x, point.z));
            }
            for (int i = 0; i < ring.Length; i++)
            {
                int a = center + i + 1;
                int b = center + (i + 1) % ring.Length + 1;
                triangles.AddRange(up ? new[] { center, b, a } : new[] { center, a, b });
            }
        }

        Cap(profiles[0], false);
        Cap(profiles[profiles.Length - 1], true);
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
    }

    static Vector3[] Ring(float x, float z, float cut, float y)
    {
        return new[]
        {
            new Vector3(-x + cut, y, -z), new Vector3(x - cut, y, -z),
            new Vector3(x, y, -z + cut), new Vector3(x, y, z - cut),
            new Vector3(x - cut, y, z), new Vector3(-x + cut, y, z),
            new Vector3(-x, y, z - cut), new Vector3(-x, y, -z + cut)
        };
    }
}
