using UnityEngine;

public sealed class Final_HourglassSand : MonoBehaviour
{
    const int Sides = 32;
    const int RowSize = Sides + 1;

    // Radius and height measured from the waist, ordered towards the glass end.
    static readonly Vector2[] Funnel =
    {
        new(0.003f, 0.007f), new(0.014f, 0.027f), new(0.035f, 0.071f),
        new(0.052f, 0.105f), new(0.088f, 0.167f), new(0.001f, 0.167f)
    };
    static readonly Vector2[] Heap =
    {
        new(0.001f, 0.142f), new(0.033f, 0.157f), new(0.086f, 0.205f),
        new(0.106f, 0.226f), new(0.095f, 0.253f), new(0.001f, 0.260f)
    };

    [SerializeField] MeshFilter upperSand;
    [SerializeField] MeshFilter lowerSand;
    [SerializeField] Transform stream;

    Mesh upperMesh;
    Mesh lowerMesh;
    Mesh originalUpper;
    Mesh originalLower;
    Vector3[] vertices;
    Vector3 streamPosition;
    Vector3 streamScale;
    float previousMix = -1f;

    void OnEnable()
    {
        if (!upperSand || !lowerSand || !stream) return;

        originalUpper = upperSand.sharedMesh;
        originalLower = lowerSand.sharedMesh;
        streamPosition = stream.localPosition;
        streamScale = stream.localScale;
        vertices = new Vector3[Funnel.Length * RowSize];
        upperMesh = CreateMesh(false);
        lowerMesh = CreateMesh(true);
        upperSand.sharedMesh = upperMesh;
        lowerSand.sharedMesh = lowerMesh;
        previousMix = -1f;
        SetFlip(0f, false);
    }

    void OnDisable()
    {
        if (!upperMesh) return;

        upperSand.sharedMesh = originalUpper;
        lowerSand.sharedMesh = originalLower;
        stream.localPosition = streamPosition;
        stream.localScale = streamScale;
        Destroy(upperMesh);
        Destroy(lowerMesh);
        upperMesh = null;
        lowerMesh = null;
    }

    public void SetFlip(float progress, bool startsInverted)
    {
        if (!upperMesh) return;

        float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.98f, progress));
        float mix = startsInverted ? 1f - settle : settle;
        if (mix != previousMix)
        {
            Deform(upperMesh, mix, 1f);
            Deform(lowerMesh, 1f - mix, -1f);
            previousMix = mix;
        }

        float shut = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, 0.24f, progress));
        float resume = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.77f, 0.99f, progress));
        float amount = 1f - shut + resume;
        bool inverted = progress < 0.5f ? startsInverted : !startsInverted;
        float direction = inverted ? -1f : 1f;
        stream.localScale = new Vector3(streamScale.x, streamScale.y * amount, streamScale.z);
        // Grow and contract from the narrow neck rather than from the middle.
        float neckY = streamPosition.y + streamScale.y;
        stream.localPosition = new Vector3(streamPosition.x, direction * (neckY - streamScale.y * amount), streamPosition.z);
    }

    Mesh CreateMesh(bool reverseWinding)
    {
        var mesh = new Mesh { name = "Settling Hourglass Sand", hideFlags = HideFlags.HideAndDontSave };
        mesh.MarkDynamic();
        var uv = new Vector2[vertices.Length];
        var indices = new int[(Funnel.Length - 1) * Sides * 6];
        for (int row = 0; row < Funnel.Length; row++)
            for (int i = 0; i <= Sides; i++)
                uv[row * RowSize + i] = new Vector2(i / (float)Sides, row / (float)(Funnel.Length - 1));

        int index = 0;
        for (int row = 0; row < Funnel.Length - 1; row++)
            for (int i = 0; i < Sides; i++)
            {
                int a = row * RowSize + i;
                int b = a + RowSize;
                indices[index++] = a;
                indices[index++] = reverseWinding ? b + 1 : b;
                indices[index++] = reverseWinding ? b : b + 1;
                indices[index++] = a;
                indices[index++] = reverseWinding ? a + 1 : b + 1;
                indices[index++] = reverseWinding ? b + 1 : a + 1;
            }

        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = indices;
        return mesh;
    }

    void Deform(Mesh mesh, float mix, float side)
    {
        for (int row = 0; row < Funnel.Length; row++)
        {
            Vector2 profile = Vector2.Lerp(Funnel[row], Heap[row], mix);
            for (int i = 0; i <= Sides; i++)
            {
                float angle = i * (2f * Mathf.PI / Sides);
                vertices[row * RowSize + i] = new Vector3(
                    profile.x * Mathf.Cos(angle), profile.y * side, profile.x * Mathf.Sin(angle));
            }
        }

        mesh.vertices = vertices;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
    }
}
