using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class Final_StepWaterfall : MonoBehaviour
{
    [SerializeField] Transform[] ledges;
    [SerializeField, Range(1, 20)] int widthSegments = 8;
    [SerializeField, Range(2, 20)] int lengthSegments = 10;
    [SerializeField, Min(0)] float lipOut = 0.09f;
    [SerializeField, Min(0)] float dropHandle = 0.12f;
    [SerializeField, Min(0.01f)] float uvLength = 0.55f;

    MeshFilter meshFilter;
    Mesh mesh;
    Matrix4x4[] ledgeMatrices;
    Matrix4x4 worldToLocal;
    bool dirty;

    void OnEnable()
    {
        meshFilter = GetComponent<MeshFilter>();
        mesh = new Mesh { name = "Cold Bath Waterfall", hideFlags = HideFlags.HideAndDontSave };
        meshFilter.sharedMesh = mesh;
        dirty = true;
        Update();
    }

    void OnValidate() => dirty = true;

    void OnDisable()
    {
        if (meshFilter && meshFilter.sharedMesh == mesh)
            meshFilter.sharedMesh = null;
        if (Application.isPlaying)
            Destroy(mesh);
        else
            DestroyImmediate(mesh);
        mesh = null;
    }

    void Update()
    {
        if (!mesh) return;
        if (ledges == null || ledges.Length < 2)
        {
            mesh.Clear();
            dirty = true;
            return;
        }
        if (ledgeMatrices == null || ledgeMatrices.Length != ledges.Length)
        {
            ledgeMatrices = new Matrix4x4[ledges.Length];
            dirty = true;
        }

        var inverse = transform.worldToLocalMatrix;
        dirty |= inverse != worldToLocal;
        worldToLocal = inverse;
        for (int i = 0; i < ledges.Length; i++)
        {
            if (!ledges[i])
            {
                mesh.Clear();
                dirty = true;
                return;
            }

            var matrix = ledges[i].localToWorldMatrix;
            dirty |= matrix != ledgeMatrices[i];
            ledgeMatrices[i] = matrix;
        }

        if (!dirty) return;
        BuildMesh();
        dirty = false;
    }

    Vector3 EdgePoint(int segment, float side, float t)
    {
        Transform start = ledges[segment];
        Transform end = ledges[segment + 1];
        Vector3 p0 = ledgeMatrices[segment].MultiplyPoint3x4(new Vector3(side, 0, 0));
        Vector3 p3 = ledgeMatrices[segment + 1].MultiplyPoint3x4(new Vector3(side, 0, 0));
        Vector3 travel = p3 - p0;
        float drop = Mathf.Max(0, -Vector3.Dot(travel, end.up));

        // Keep short shelf runs shallow, and let drops curl over the stone lip.
        Vector3 p1 = p0 + start.forward * Mathf.Min(lipOut, travel.magnitude / 3f);
        Vector3 p2 = p3 + end.up * Mathf.Min(dropHandle, drop * 0.65f);
        Vector3 a = Vector3.Lerp(p0, p1, t);
        Vector3 b = Vector3.Lerp(p1, p2, t);
        Vector3 c = Vector3.Lerp(p2, p3, t);
        return Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);
    }

    void BuildMesh()
    {
        int segments = ledges.Length - 1;
        int across = Mathf.Clamp(widthSegments, 1, 20);
        int along = Mathf.Clamp(lengthSegments, 2, 20);
        int stride = across + 1;
        int rows = segments * along + 1;
        var vertices = new Vector3[rows * stride];
        var uv = new Vector2[vertices.Length];
        var indices = new int[(rows - 1) * across * 6];
        float distance = 0;
        Vector3 previousCenter = Vector3.zero;

        for (int row = 0; row < rows; row++)
        {
            // One vertex row serves both patches at each join.
            int segment = Mathf.Min(row / along, segments - 1);
            float t = (row - segment * along) / (float)along;
            Vector3 left = EdgePoint(segment, -0.5f, t);
            Vector3 right = EdgePoint(segment, 0.5f, t);
            Vector3 center = (left + right) * 0.5f;
            if (row > 0) distance += Vector3.Distance(previousCenter, center);
            previousCenter = center;
            for (int column = 0; column < stride; column++)
            {
                int index = row * stride + column;
                float u = column / (float)across;
                vertices[index] = worldToLocal.MultiplyPoint3x4(Vector3.Lerp(left, right, u));
                uv[index] = new Vector2(u, distance / Mathf.Max(0.01f, uvLength));
            }
        }

        int next = 0;
        for (int row = 0; row < rows - 1; row++)
        {
            for (int column = 0; column < across; column++)
            {
                int a = row * stride + column;
                int b = a + 1;
                int c = a + stride;
                int d = c + 1;
                indices[next++] = a;
                indices[next++] = c;
                indices[next++] = b;
                indices[next++] = b;
                indices[next++] = c;
                indices[next++] = d;
            }
        }

        mesh.Clear();
        mesh.indexFormat = vertices.Length > 65535
            ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = indices;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
    }
}
