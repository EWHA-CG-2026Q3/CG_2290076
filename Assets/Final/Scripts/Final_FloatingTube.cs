using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
public class Final_FloatingTube : MonoBehaviour
{
    const float bobHeight = 0.03f;
    const float bobSpeed = 1.5f;
    const float driftRadius = 0.15f;
    const float driftSpeed = 0.3f;
    const float spinSpeed = 30f;
    const float tiltAngle = 5f;

    [SerializeField, HideInInspector] Mesh sourceMesh;
    [SerializeField] Final_WaterfallRipple waterfallRipple;

    MeshFilter meshFilter;
    Mesh mesh;
    Vector3[] baseVertices;
    Vector3[] baseNormals;
    Vector3[] vertices;
    Vector3[] normals;

    void OnEnable()
    {
        meshFilter = GetComponent<MeshFilter>();
        if (!sourceMesh) sourceMesh = meshFilter.sharedMesh;
        if (!sourceMesh) return;

        mesh = Instantiate(sourceMesh);
        mesh.name = sourceMesh.name + "_Float";
        mesh.hideFlags = HideFlags.HideAndDontSave;
        mesh.MarkDynamic();
        meshFilter.sharedMesh = mesh;

        baseVertices = sourceMesh.vertices;
        baseNormals = sourceMesh.normals;
        vertices = new Vector3[baseVertices.Length];
        normals = new Vector3[baseNormals.Length];
        ApplyPose(Time.time);
    }

    void OnDisable()
    {
        if (!mesh) return;
        if (meshFilter && meshFilter.sharedMesh == mesh)
            meshFilter.sharedMesh = sourceMesh;
        if (Application.isPlaying)
            Destroy(mesh);
        else
            DestroyImmediate(mesh);
        mesh = null;
    }

    void Update() => ApplyPose(Time.time);

    void ApplyPose(float time)
    {
        if (!mesh) return;

        Vector3 scale = transform.localScale;
        if (scale.x == 0f || scale.y == 0f || scale.z == 0f) return;
        Matrix4x4 size = Matrix4x4.Scale(scale);
        Matrix4x4 inverseSize = Matrix4x4.Scale(new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z));

        bool followsWater = waterfallRipple && waterfallRipple.HasImpact;
        float idleWeight = followsWater ? 0.35f : 1f;
        float orbitRadius = followsWater ? 0.10f : driftRadius;
        float orbitPhase = time * driftSpeed;
        Vector3 offset = new Vector3(
            Mathf.Cos(orbitPhase) * orbitRadius,
            Mathf.Sin(time * bobSpeed) * bobHeight * idleWeight,
            Mathf.Sin(orbitPhase) * orbitRadius);
        float idleTilt = Mathf.Sin(time * bobSpeed * 0.7f) * tiltAngle * idleWeight;
        Matrix4x4 waterRotation = Matrix4x4.identity;

        if (followsWater)
        {
            Vector3 center = transform.TransformPoint(inverseSize.MultiplyVector(offset));
            waterfallRipple.Sample(center, time, out Vector3 displacement, out Vector3 worldTilt);
            offset += size.MultiplyVector(transform.InverseTransformVector(displacement));

            float angle = worldTilt.magnitude;
            if (angle > 0.00001f)
            {
                Vector3 axis = transform.InverseTransformDirection(worldTilt / angle);
                waterRotation = Matrix4x4.Rotate(Quaternion.AngleAxis(angle, axis));
            }
        }

        // Rotate the flattened tube at its real size, then return to mesh space.
        Matrix4x4 spin = Matrix4x4.Rotate(Quaternion.AngleAxis(time * spinSpeed, Vector3.up));
        Matrix4x4 rocking = Matrix4x4.Rotate(Quaternion.AngleAxis(idleTilt, Vector3.forward));
        Matrix4x4 rotation = waterRotation * spin * rocking;
        Matrix4x4 pose = inverseSize * Matrix4x4.Translate(offset) * rotation * size;
        Matrix4x4 normalTransform = size * rotation * inverseSize;
        for (int i = 0; i < vertices.Length; i++)
            vertices[i] = pose.MultiplyPoint3x4(baseVertices[i]);
        for (int i = 0; i < normals.Length; i++)
            normals[i] = normalTransform.MultiplyVector(baseNormals[i]).normalized;

        mesh.vertices = vertices;
        if (normals.Length == 0)
            mesh.RecalculateNormals();
        else
            mesh.normals = normals;
        mesh.RecalculateBounds();
    }
}
