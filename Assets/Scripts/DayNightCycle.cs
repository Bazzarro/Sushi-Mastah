using System;
using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    public static DayNightCycle Instance { get; private set; }

    [Header("Cycle Timing")]
    [Tooltip("Total real-time seconds for one full day + night cycle.")]
    [SerializeField] private float fullCycleDuration = 60f;
    [Range(0f, 1f)]
    [SerializeField] private float startTimeOfDay = 0.25f; // 0.25 = Morning, 0.5 = Noon, 0.75 = Dusk
    [SerializeField] private bool pauseCycle = false;

    [Header("Sun & Moon Light")]
    [SerializeField] private Light directionalLight;
    [SerializeField] private Gradient lightColorOverDay;
    [SerializeField] private AnimationCurve lightIntensityOverDay;
    [SerializeField] private float maxSunIntensity = 1.35f;
    [SerializeField] private float maxMoonIntensity = 0.45f;

    [Header("Overhead Shadow Angle")]
    [Tooltip("Min/Max downward pitch (X rotation) so shadows always cast downward.")]
    [SerializeField] private Vector2 pitchRange = new Vector2(28f, 75f);
    [Tooltip("Horizontal sweep (Y rotation) from sunrise to sunset.")]
    [SerializeField] private Vector2 yawRange = new Vector2(-65f, 65f);

    [Header("Ambient Environment")]
    [SerializeField] private Gradient ambientColorOverDay;

    [Header("Night Thresholds")]
    [Range(0f, 1f)] [SerializeField] private float duskStart = 0.68f;
    [Range(0f, 1f)] [SerializeField] private float dawnEnd = 0.18f;

    public float TimeOfDay { get; private set; }
    public bool IsNight { get; private set; }
    public event Action<bool> OnNightStateChanged;

    private void Awake()
    {
        Instance = this;
        if (directionalLight == null)
            directionalLight = GetComponent<Light>();

        SetupDefaultGradientsIfEmpty();
    }

    private void Start()
    {
        TimeOfDay = startTimeOfDay;
        IsNight = EvaluateIsNight(TimeOfDay);
        ApplyLighting(TimeOfDay);
        OnNightStateChanged?.Invoke(IsNight);
    }

    private void Update()
    {
        if (pauseCycle || fullCycleDuration <= 0.01f)
            return;

        TimeOfDay = (TimeOfDay + Time.deltaTime / fullCycleDuration) % 1f;
        ApplyLighting(TimeOfDay);

        bool shouldBeNight = EvaluateIsNight(TimeOfDay);
        if (shouldBeNight != IsNight)
        {
            IsNight = shouldBeNight;
            OnNightStateChanged?.Invoke(IsNight);
        }
    }

    private bool EvaluateIsNight(float t)
    {
        // Handles wrap-around midnight (e.g., dusk at 0.68 through 1.0/0.0 to dawn at 0.18)
        if (duskStart > dawnEnd)
            return t >= duskStart || t <= dawnEnd;

        return t >= duskStart && t <= dawnEnd;
    }

    private void ApplyLighting(float t)
    {
        if (directionalLight == null)
            return;

        // Evaluate color & normalized intensity curve
        directionalLight.color = lightColorOverDay.Evaluate(t);
        float curveValue = Mathf.Clamp01(lightIntensityOverDay.Evaluate(t));
        float peakIntensity = EvaluateIsNight(t) ? maxMoonIntensity : maxSunIntensity;
        directionalLight.intensity = curveValue * peakIntensity;

        // Sweep across sky during day (dawnEnd -> duskStart), then sweep back during night
        float arcProgress = EvaluateIsNight(t)
            ? GetWrappedProgress(t, duskStart, dawnEnd)
            : GetWrappedProgress(t, dawnEnd, duskStart);

        // Pitch peaks at midday/midnight and lowers near horizon at dawn/dusk
        float elevation = Mathf.Sin(arcProgress * Mathf.PI);
        float pitch = Mathf.Lerp(pitchRange.x, pitchRange.y, elevation);
        float yaw = Mathf.Lerp(yawRange.x, yawRange.y, arcProgress);

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

        // Keep ambient scene fill matched to time of day
        RenderSettings.ambientLight = ambientColorOverDay.Evaluate(t);
    }

    private float GetWrappedProgress(float t, float start, float end)
    {
        float span = (end - start + 1f) % 1f;
        if (span <= 0.0001f) return 0f;
        float elapsed = (t - start + 1f) % 1f;
        return Mathf.Clamp01(elapsed / span);
    }

    private void SetupDefaultGradientsIfEmpty()
    {
        // Populates sensible Sunlight -> Sunset -> Blue Moonlight -> Dawn defaults on first run
        if (lightColorOverDay == null || lightColorOverDay.colorKeys.Length <= 2)
        {
            lightColorOverDay = new Gradient();
            lightColorOverDay.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.32f, 0.45f, 0.85f), 0.00f), // Midnight moon
                    new GradientColorKey(new Color(1.00f, 0.62f, 0.35f), 0.20f), // Sunrise warm
                    new GradientColorKey(new Color(1.00f, 0.96f, 0.88f), 0.45f), // Midday sun
                    new GradientColorKey(new Color(1.00f, 0.48f, 0.28f), 0.68f), // Sunset orange
                    new GradientColorKey(new Color(0.32f, 0.45f, 0.85f), 0.80f), // Night moon
                    new GradientColorKey(new Color(0.32f, 0.45f, 0.85f), 1.00f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
            );
        }

        if (lightIntensityOverDay == null || lightIntensityOverDay.length == 0)
        {
            lightIntensityOverDay = new AnimationCurve(
                new Keyframe(0.00f, 0.85f), // Midnight moon peak
                new Keyframe(0.18f, 0.05f), // Dawn dip
                new Keyframe(0.45f, 1.00f), // Noon sun peak
                new Keyframe(0.68f, 0.05f), // Dusk dip
                new Keyframe(0.85f, 0.85f), // Night moon
                new Keyframe(1.00f, 0.85f)
            );
        }

        if (ambientColorOverDay == null || ambientColorOverDay.colorKeys.Length <= 2)
        {
            ambientColorOverDay = new Gradient();
            ambientColorOverDay.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.12f, 0.16f, 0.28f), 0.00f),
                    new GradientColorKey(new Color(0.55f, 0.55f, 0.58f), 0.45f),
                    new GradientColorKey(new Color(0.12f, 0.16f, 0.28f), 0.78f),
                    new GradientColorKey(new Color(0.12f, 0.16f, 0.28f), 1.00f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
            );
        }
    }
}
