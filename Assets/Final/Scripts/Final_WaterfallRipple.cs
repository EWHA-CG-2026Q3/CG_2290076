using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshRenderer))]
public sealed class Final_WaterfallRipple : MonoBehaviour
{
    static readonly int RippleOrigin = Shader.PropertyToID("_RippleOrigin");
    static readonly int RippleParameters = Shader.PropertyToID("_RippleParameters");

    [SerializeField] Transform impact;
    [SerializeField, Min(0.1f)] float waveNumber = 18f;
    [SerializeField, Min(0)] float angularSpeed = 5f;
    [SerializeField, Min(0.01f)] float fadeDistance = 1.1f;
    [SerializeField, Range(0, 0.04f)] float bobAmplitude = 0.018f;
    [SerializeField, Range(0, 8)] float tiltAmplitude = 4f;

    [SerializeField, Min(0)] float pushDistance = 0.24f;
    [SerializeField, Min(0.01f)] float responseTime = 0.18f;

    MeshRenderer waterRenderer;
    MaterialPropertyBlock properties;

    public bool HasImpact => isActiveAndEnabled && impact;

    void OnEnable()
    {
        waterRenderer = GetComponent<MeshRenderer>();
        properties = new MaterialPropertyBlock();
        Update();
    }

    void Update() => SetSurfaceRipple(impact ? 1f : 0f);

    void OnDisable() => SetSurfaceRipple(0f);

    void SetSurfaceRipple(float enabled)
    {
        if (!waterRenderer || properties == null) return;
        waterRenderer.GetPropertyBlock(properties);
        properties.SetVector(RippleOrigin, impact ? impact.position : Vector3.zero);
        properties.SetVector(RippleParameters, new Vector4(waveNumber, angularSpeed, fadeDistance, enabled));
        waterRenderer.SetPropertyBlock(properties);
    }

    public void Sample(Vector3 worldPosition, float time, out Vector3 displacement, out Vector3 tilt)
    {
        displacement = Vector3.zero;
        tilt = Vector3.zero;
        if (!HasImpact) return;

        Vector3 outward = Vector3.ProjectOnPlane(worldPosition - impact.position, Vector3.up);
        float distance = outward.magnitude;
        float strength = 1f - Mathf.SmoothStep(0f, 1f, distance / fadeDistance);
        // The surface shader's crest is at sin(phase) = 1.
        float crestPhase = 0.5f * Mathf.PI - waveNumber * distance + angularSpeed * time;
        float damping = angularSpeed * responseTime;
        float cos = Mathf.Cos(crestPhase);
        float sin = Mathf.Sin(crestPhase);
        float response = (cos + damping * sin) / (1f + damping * damping);
        float slope = (sin - damping * cos) / (1f + damping * damping);

        // Filter the two harmonics of the crest pressure ((1 + cos) / 2)^2.
        float secondDamping = 2f * damping;
        float secondResponse = (Mathf.Cos(2f * crestPhase) + secondDamping * Mathf.Sin(2f * crestPhase))
            / (1f + secondDamping * secondDamping);
        float pressure = 0.375f + 0.5f * response + 0.125f * secondResponse;
        Vector3 direction = outward / Mathf.Sqrt(outward.sqrMagnitude + 0.0025f);
        displacement = strength * (direction * (pushDistance * pressure) + Vector3.up * (bobAmplitude * response));
        tilt = Vector3.Cross(direction, Vector3.up) * (tiltAmplitude * strength * (slope + 0.35f * pressure));
    }
}
