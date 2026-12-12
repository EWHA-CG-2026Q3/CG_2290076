using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Splines;

[RequireComponent(typeof(Camera), typeof(SplineAnimate))]
public sealed class Final_CameraFocus : MonoBehaviour
{
    [SerializeField] Camera walkCamera;
    [SerializeField] Transform[] focusAtKnot;
    [SerializeField, Range(30f, 100f)] float detailFieldOfView = 57f;
    [SerializeField, Range(30f, 100f)] float entranceFieldOfView = 76f;
    [SerializeField, Range(0.01f, 0.49f)] float wideTransition = 0.20f;

    Camera shotCamera;
    SplineAnimate path;
    AudioListener shotListener;
    AudioListener walkListener;
    float[] keyTimes;

    void Awake()
    {
        shotCamera = GetComponent<Camera>();
        path = GetComponent<SplineAnimate>();
        shotListener = GetComponent<AudioListener>();
        walkListener = walkCamera ? walkCamera.GetComponent<AudioListener>() : null;
        CacheKeyTimes();
    }

    void Start() => SelectShot(true);

    void Update()
    {
        if (walkCamera && Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
            SelectShot(!shotCamera.enabled);
    }

    void LateUpdate()
    {
        if (shotCamera.enabled)
            Aim(path.NormalizedTime);
    }

    void SelectShot(bool showShot)
    {
        shotCamera.enabled = showShot;
        if (shotListener) shotListener.enabled = showShot;
        if (walkCamera) walkCamera.enabled = !showShot;
        if (walkListener) walkListener.enabled = !showShot;
        if (showShot)
        {
            path.Restart(true);
            Aim(0f);
        }
        else
        {
            path.Pause();
        }
    }

    void CacheKeyTimes()
    {
        var spline = GetComponent<SplineAnimate>().Container?.Spline;
        if (spline == null || focusAtKnot == null || focusAtKnot.Length != spline.Count) return;
        keyTimes = new float[spline.Count + 1];
        for (int i = 0; i < spline.Count; i++)
            keyTimes[i] = SplineUtility.GetNormalizedInterpolation(spline, i, PathIndexUnit.Knot);
        keyTimes[spline.Count] = 1f;
    }

    void Aim(float normalizedTime)
    {
        if (keyTimes == null || focusAtKnot.Length < 2) return;

        float t = Mathf.Repeat(normalizedTime, 1f);
        float distanceFromEntrance = Mathf.Min(t, 1f - t);
        float zoom = Mathf.SmoothStep(0f, 1f, distanceFromEntrance / wideTransition);
        shotCamera.fieldOfView = Mathf.Lerp(entranceFieldOfView, detailFieldOfView, zoom);
        int start = 0;
        while (start + 1 < focusAtKnot.Length && t >= keyTimes[start + 1])
            start++;
        var from = focusAtKnot[start];
        var to = focusAtKnot[(start + 1) % focusAtKnot.Length];
        if (!from || !to) return;

        float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(keyTimes[start], keyTimes[start + 1], t));
        Vector3 direction = Vector3.Lerp(from.position, to.position, blend) - transform.position;
        if (direction.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }
}
