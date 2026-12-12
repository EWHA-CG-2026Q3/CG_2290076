using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class Final_HourglassMesh : MonoBehaviour
{
    [SerializeField, Range(3, 32)] int sides = 8;
    [SerializeField, Min(0.05f)] float endRadius = 0.13f;
    [SerializeField, Min(0.01f)] float neckRadius = 0.035f;
    [SerializeField, Min(0.1f)] float height = 0.46f;

    MeshFilter filter;
    Mesh mesh;
    bool dirty;

    void OnEnable()
    {
        filter = GetComponent<MeshFilter>();
        mesh = new Mesh { name = "Blown Glass Hourglass", hideFlags = HideFlags.HideAndDontSave };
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
        int count = Mathf.Clamp(sides, 3, 32);
        float radius = Mathf.Max(0.05f, endRadius);
        float neck = Mathf.Clamp(neckRadius, 0.01f, radius * 0.9f);
        float halfHeight = Mathf.Max(0.1f, height) * 0.5f;
        // Cross sections from the waist to the rounded, flattened end of each bulb.
        float[] levels = { 0f, 0.13f, 0.32f, 0.54f, 0.73f, 0.88f, 0.96f, 1f };
        float[] widths = { 0f, 0.10f, 0.35f, 0.70f, 0.94f, 1f, 0.86f, 0.62f };
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var indices = new List<int>();

        Vector3 Point(Vector3 direction, int ring, int side)
        {
            return direction * Mathf.Lerp(neck, radius, widths[ring]) + Vector3.up * (levels[ring] * halfHeight * side);
        }

        for (int i = 0; i < count; i++)
        {
            float u0 = i / (float)count;
            float u1 = (i + 1) / (float)count;
            float a0 = u0 * (2f * Mathf.PI);
            float a1 = u1 * (2f * Mathf.PI);
            Vector3 first = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
            Vector3 next = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
            int last = levels.Length - 1;
            for (int ring = 0; ring < last; ring++)
            {
                float low = 0.5f * levels[ring];
                float high = 0.5f * levels[ring + 1];
                Side(Point(first, ring + 1, -1), Point(first, ring, -1),
                    Point(next, ring, -1), Point(next, ring + 1, -1), u0, u1, 0.5f - high, 0.5f - low);
                Side(Point(first, ring, 1), Point(first, ring + 1, 1),
                    Point(next, ring + 1, 1), Point(next, ring, 1), u0, u1, 0.5f + low, 0.5f + high);
            }
            float capRadius = Mathf.Lerp(neck, radius, widths[last]);
            Cap(Vector3.down * halfHeight, Point(first, last, -1), Point(next, last, -1), capRadius);
            Cap(Vector3.up * halfHeight, Point(next, last, 1), Point(first, last, 1), capRadius);
        }

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();

        void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u0, float u1, float v0, float v1)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            uv.Add(new Vector2(u0, v0));
            uv.Add(new Vector2(u0, v1));
            uv.Add(new Vector2(u1, v1));
            uv.Add(new Vector2(u1, v0));
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }

        void Cap(Vector3 center, Vector3 a, Vector3 b, float r)
        {
            int i = vertices.Count;
            vertices.Add(center); vertices.Add(a); vertices.Add(b);
            uv.Add(new Vector2(0.5f, 0.5f));
            uv.Add(new Vector2(0.5f + a.x / (2 * r), 0.5f + a.z / (2 * r)));
            uv.Add(new Vector2(0.5f + b.x / (2 * r), 0.5f + b.z / (2 * r)));
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
        }
    }
}
