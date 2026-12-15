using System.Collections;
using UnityEngine;

public class BuildingNightLight : MonoBehaviour
{
    [Header("Light Settings")]
    [Tooltip("Leave empty to auto-collect all Light components in children.")]
    [SerializeField] private Light[] buildingLights;
    [SerializeField] private float fadeDuration = 1.5f;
    [SerializeField] private float turnOnDelay = 0f; // Stagger multiple buildings slightly (e.g., 0.2s, 0.6s)

    [Header("Optional Window Glow (Emission)")]
    [SerializeField] private Renderer[] windowRenderers;
    [SerializeField] private Color emissionColor = new Color(1f, 0.82f, 0.45f) * 2f;

    private float[] targetIntensities;
    private Coroutine fadeRoutine;

    private void Awake()
    {
        if (buildingLights == null || buildingLights.Length == 0)
            buildingLights = GetComponentsInChildren<Light>(true);

        targetIntensities = new float[buildingLights.Length];
        for (int i = 0; i < buildingLights.Length; i++)
        {
            targetIntensities[i] = buildingLights[i].intensity;
            buildingLights[i].intensity = 0f;
            buildingLights[i].enabled = false;
        }

        SetWindowEmission(false);
    }

    private void OnEnable()
    {
        if (DayNightCycle.Instance != null)
        {
            DayNightCycle.Instance.OnNightStateChanged += HandleNightChanged;
            HandleNightChanged(DayNightCycle.Instance.IsNight);
        }
    }

    private void OnDisable()
    {
        if (DayNightCycle.Instance != null)
            DayNightCycle.Instance.OnNightStateChanged -= HandleNightChanged;
    }

    private void HandleNightChanged(bool isNight)
    {
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        fadeRoutine = StartCoroutine(FadeLightsRoutine(isNight));
    }

    private IEnumerator FadeLightsRoutine(bool turnOn)
    {
        if (turnOn && turnOnDelay > 0f)
            yield return new WaitForSeconds(turnOnDelay);

        if (turnOn)
        {
            for (int i = 0; i < buildingLights.Length; i++)
                buildingLights[i].enabled = true;

            SetWindowEmission(true);
        }

        float elapsed = 0f;
        float[] startIntensities = new float[buildingLights.Length];
        for (int i = 0; i < buildingLights.Length; i++)
            startIntensities[i] = buildingLights[i].intensity;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = fadeDuration > 0f ? Mathf.Clamp01(elapsed / fadeDuration) : 1f;

            for (int i = 0; i < buildingLights.Length; i++)
            {
                float goal = turnOn ? targetIntensities[i] : 0f;
                buildingLights[i].intensity = Mathf.Lerp(startIntensities[i], goal, t);
            }

            yield return null;
        }

        for (int i = 0; i < buildingLights.Length; i++)
        {
            buildingLights[i].intensity = turnOn ? targetIntensities[i] : 0f;
            if (!turnOn)
                buildingLights[i].enabled = false;
        }

        if (!turnOn)
            SetWindowEmission(false);
    }

    private void SetWindowEmission(bool enabled)
    {
        if (windowRenderers == null) return;

        foreach (Renderer rend in windowRenderers)
        {
            if (rend == null) continue;
            Material mat = rend.material;
            if (enabled)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor);
            }
            else
            {
                mat.SetColor("_EmissionColor", Color.black);
            }
        }
    }
}
