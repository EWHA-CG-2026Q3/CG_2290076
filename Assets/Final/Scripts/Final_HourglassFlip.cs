using UnityEngine;

[RequireComponent(typeof(Final_HourglassMesh))]
public sealed class Final_HourglassFlip : MonoBehaviour
{
    [SerializeField, Min(0f)] float holdTime = 4f;
    [SerializeField, Min(0.01f)] float flipTime = 1.2f;
    [SerializeField, Min(0f)] float liftHeight = 0.08f;

    Final_HourglassSand sand;
    Final_HourglassBathEffects bathEffects;
    Vector3 restPosition;
    Quaternion restRotation;
    double startTime;

    void OnEnable()
    {
        sand = GetComponent<Final_HourglassSand>();
        bathEffects = GetComponent<Final_HourglassBathEffects>();
        restPosition = transform.localPosition;
        restRotation = transform.localRotation;
        startTime = Time.timeAsDouble;
        if (bathEffects) bathEffects.SetPhase(0f, false);
    }

    void Update()
    {
        Matrix4x4 pose = EvaluatePose(Time.timeAsDouble - startTime, out float progress, out bool startsInverted);
        transform.SetLocalPositionAndRotation(pose.MultiplyPoint3x4(Vector3.zero), pose.rotation);
        if (sand) sand.SetFlip(progress, startsInverted);
        if (bathEffects) bathEffects.SetPhase(progress, startsInverted);
    }

    void OnDisable()
    {
        transform.SetLocalPositionAndRotation(restPosition, restRotation);
        if (bathEffects) bathEffects.StopEffects();
    }

    Matrix4x4 EvaluatePose(double elapsed, out float progress, out bool startsInverted)
    {
        float duration = Mathf.Max(0.01f, flipTime);
        float hold = Mathf.Max(0f, holdTime);
        float cycle = hold + duration;
        // Two flips return to the same orientation, so angles stay small during long runs.
        float phase = (float)(elapsed % (2d * cycle));
        startsInverted = phase >= cycle;
        float priorRotation = startsInverted ? 180f : 0f;
        progress = Mathf.Clamp01((phase % cycle - hold) / duration);
        float angle = priorRotation + 180f * Mathf.SmoothStep(0f, 1f, progress);
        float arc = Mathf.Sin(Mathf.PI * progress);
        float lift = liftHeight * arc * arc;

        // The mesh origin is already at the waist. Moving the root also moves the sand.
        Matrix4x4 raised = Matrix4x4.Translate(restPosition + Vector3.up * lift);
        Matrix4x4 rest = Matrix4x4.Rotate(restRotation);
        Matrix4x4 flip = Matrix4x4.Rotate(Quaternion.AngleAxis(angle, Vector3.right));
        return raised * rest * flip;
    }
}
