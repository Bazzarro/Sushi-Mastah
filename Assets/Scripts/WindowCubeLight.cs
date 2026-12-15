using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WindowCubeLight : MonoBehaviour
{
    [Header("Day vs. Night Window Colors")]
    [SerializeField] private Color dayColor = new Color(0.36f, 0.22f, 0.52f); // Purple
    [SerializeField] private Color nightColor = new Color(1.0f, 0.85f, 0.42f); // Warm Yellow
    [ColorUsage(true, true)]
    [SerializeField] private Color nightEmissionColor = new Color(1.0f, 0.78f, 0.32f) * 2.5f;

    [Header("Timing")]
    [SerializeField] private float fadeDuration = 1.5f;
    [SerializeField] private float turnOnDelay = 0f;

    private readonly List<Material> cubeMaterials = new List<Material>();
    private Light[] childLights;
    private float[] maxLightIntensities;
    private Coroutine fadeRoutine;
    private bool isSubscribed;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        // Collects all child window cubes under this Empty GameObject
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer rend in renderers)
        {
            Material mat = rend.material;
            mat.EnableKeyword("_EMISSION");
            cubeMaterials.Add(mat);
        }

        // Collects any Point/Spot Lights under this Empty GameObject
        childLights = GetComponentsInChildren<Light>(true);
        maxLightIntensities = new float[childLights.Length];
        for (int i = 0; i < childLights.Length; i++)
        {
            maxLightIntensities[i] = childLights[i].intensity;
        }

        ApplyState(0f, false);
    }

    private void OnEnable() => TrySubscribe();
    private void Start() => TrySubscribe();

    private void TrySubscribe()
    {
        if (isSubscribed || DayNightCycle.Instance == null)
            return;

        DayNightCycle.Instance.OnNightStateChanged += HandleNightChanged;
        HandleNightChanged(DayNightCycle.Instance.IsNight);
        isSubscribed = true;
    }

    private void OnDisable()
    {
        if (isSubscribed && DayNightCycle.Instance != null)
        {
            DayNightCycle.Instance.OnNightStateChanged -= HandleNightChanged;
            isSubscribed = false;
        }
    }

    private void HandleNightChanged(bool isNight)
    {
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        fadeRoutine = StartCoroutine(FadeRoutine(isNight));
    }

    private IEnumerator FadeRoutine(bool toNight)
    {
        if (toNight && turnOnDelay > 0f)
            yield return new WaitForSeconds(turnOnDelay);

        if (toNight)
        {
            for (int i = 0; i < childLights.Length; i++)
                childLights[i].enabled = true;
        }

        float elapsed = 0f;
        float startBlend = toNight ? 0f : 1f;
        float endBlend = toNight ? 1f : 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = fadeDuration > 0f ? Mathf.Clamp01(elapsed / fadeDuration) : 1f;
            ApplyState(Mathf.Lerp(startBlend, endBlend, t), true);
            yield return null;
        }

        ApplyState(endBlend, toNight);
    }

    private void ApplyState(float nightBlend, bool keepLightEnabled)
    {
        Color albedo = Color.Lerp(dayColor, nightColor, nightBlend);
        Color emission = Color.Lerp(Color.black, nightEmissionColor, nightBlend);

        for (int i = 0; i < cubeMaterials.Count; i++)
        {
            Material mat = cubeMaterials[i];
            if (mat.HasProperty(BaseColorId))
                mat.SetColor(BaseColorId, albedo);
            else if (mat.HasProperty(ColorId))
                mat.SetColor(ColorId, albedo);

            mat.SetColor(EmissionColorId, emission);
        }

        for (int i = 0; i < childLights.Length; i++)
        {
            childLights[i].intensity = maxLightIntensities[i] * nightBlend;
            childLights[i].enabled = keepLightEnabled && nightBlend > 0.001f;
        }
    }
}
