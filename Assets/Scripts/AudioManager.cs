using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources (Auto-created if left empty)")]
    [SerializeField] private AudioSource timedSfxSource;
    [SerializeField] private AudioSource footstepSource;
    [SerializeField] private AudioSource kitchenAmbienceSource;
    [SerializeField] private AudioSource cityDayAmbienceSource;
    [SerializeField] private AudioSource cityNightAmbienceSource;
    [SerializeField] private int sfxChannelCount = 6;

    [Header("Interaction SFX & Max Durations (0 = full clip)")]
    public AudioClip getIngredientClip;
    [SerializeField] private float getIngredientDuration = 0.6f;

    public AudioClip cookRiceClip;
    [SerializeField] private float cookRiceDuration = 3.0f;

    public AudioClip chopClip;
    [SerializeField] private float chopDuration = 0.8f;

    public AudioClip cashierClip;
    [SerializeField] private float cashierDuration = 1.2f;

    [Header("Customer & Movement SFX")]
    public AudioClip happyCustomerClip;
    [SerializeField] private float happyCustomerDuration = 1.5f;

    public AudioClip angryCustomerClip;
    [SerializeField] private float angryCustomerDuration = 1.5f;

    public AudioClip footstepClip;
    [Tooltip("Skips leading silence at the beginning of the footstep audio file.")]
    [SerializeField] private float footstepStartTime = 2.6f;

    [Header("Cutoff Polish")]
    [Tooltip("Short fade-out (seconds) at cutoff to prevent speaker click/pop (0 = instant hard cut).")]
    [SerializeField] private float cutoffFadeOut = 0.03f;

    [Header("Background Ambience Loops")]
    public AudioClip busyKitchenLoop;
    public AudioClip busyCityDayLoop;
    public AudioClip busyCityNightLoop;

    [Header("Volume Controls")]
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.85f;
    [Range(0f, 1f)] [SerializeField] private float footstepVolume = 1.0f;
    [Range(0f, 1f)] [SerializeField] private float kitchenAmbienceVolume = 0.25f;
    [Range(0f, 1f)] [SerializeField] private float cityAmbienceVolume = 0.20f;
    [SerializeField] private float ambienceFadeDuration = 2.0f;

    private readonly List<AudioSource> sfxPool = new List<AudioSource>();
    private readonly Dictionary<AudioSource, Coroutine> activeChannelRoutines = new Dictionary<AudioSource, Coroutine>();

    private Coroutine timedSfxRoutine;
    private Coroutine cityFadeRoutine;
    private bool isSubscribedToCycle;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        timedSfxSource = EnsureAudioSource(timedSfxSource, "TimedSFX_Source", false);
        footstepSource = EnsureAudioSource(footstepSource, "Footstep_Source", true);
        kitchenAmbienceSource = EnsureAudioSource(kitchenAmbienceSource, "Kitchen_Ambience", true);
        cityDayAmbienceSource = EnsureAudioSource(cityDayAmbienceSource, "CityDay_Ambience", true);
        cityNightAmbienceSource = EnsureAudioSource(cityNightAmbienceSource, "CityNight_Ambience", true);

        for (int i = 0; i < Mathf.Max(2, sfxChannelCount); i++)
        {
            sfxPool.Add(EnsureAudioSource(null, $"SFX_Channel_{i}", false));
        }
    }

    private void OnEnable() => TrySubscribeToDayNight();

    private void Start()
    {
        TrySubscribeToDayNight();
        StartKitchenAmbience();
    }

    private void OnDisable()
    {
        if (isSubscribedToCycle && DayNightCycle.Instance != null)
        {
            DayNightCycle.Instance.OnNightStateChanged -= HandleNightChanged;
            isSubscribedToCycle = false;
        }
    }

    private AudioSource EnsureAudioSource(AudioSource existing, string childName, bool loop)
    {
        if (existing == null)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform);
            existing = child.AddComponent<AudioSource>();
        }
        existing.playOnAwake = false;
        existing.loop = loop;
        existing.spatialBlend = 0f;
        return existing;
    }

    // --- Interaction & Customer Triggers ---

    public void PlayGetIngredient() => PlaySFX(getIngredientClip, getIngredientDuration, 0.94f, 1.06f);
    public void PlayChop() => PlaySFX(chopClip, chopDuration, 0.90f, 1.10f);
    public void PlayCashier() => PlaySFX(cashierClip, cashierDuration, 0.98f, 1.03f);
    public void PlayHappyCustomer() => PlaySFX(happyCustomerClip, happyCustomerDuration, 0.97f, 1.05f);
    public void PlayAngryCustomer() => PlaySFX(angryCustomerClip, angryCustomerDuration, 0.95f, 1.02f);

    public void PlayCookRice()
    {
        if (cookRiceDuration > 0f)
            PlayTimedSFX(cookRiceClip, cookRiceDuration, 0.96f, 1.04f);
        else
            PlaySFX(cookRiceClip, 0f, 0.96f, 1.04f);
    }

    public void PlaySFX(AudioClip clip, float maxDuration = 0f, float minPitch = 1f, float maxPitch = 1f)
    {
        if (clip == null || sfxPool.Count == 0)
            return;

        AudioSource channel = GetAvailableChannel();
        if (activeChannelRoutines.TryGetValue(channel, out Coroutine running) && running != null)
            StopCoroutine(running);

        channel.Stop();
        channel.clip = clip;
        channel.pitch = Random.Range(minPitch, maxPitch);
        channel.volume = sfxVolume;
        channel.Play();

        if (maxDuration > 0f && maxDuration < clip.length)
        {
            activeChannelRoutines[channel] = StartCoroutine(StopChannelAfterDuration(channel, maxDuration));
        }
    }

    private AudioSource GetAvailableChannel()
    {
        for (int i = 0; i < sfxPool.Count; i++)
        {
            if (!sfxPool[i].isPlaying)
                return sfxPool[i];
        }
        return sfxPool[0];
    }

    private IEnumerator StopChannelAfterDuration(AudioSource channel, float duration)
    {
        float fadeTime = Mathf.Clamp(cutoffFadeOut, 0f, duration * 0.4f);
        float playTime = Mathf.Max(0f, duration - fadeTime);

        if (playTime > 0f)
            yield return new WaitForSeconds(playTime);

        if (fadeTime > 0f && channel.isPlaying)
        {
            float startVol = channel.volume;
            float elapsed = 0f;
            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                channel.volume = Mathf.Lerp(startVol, 0f, elapsed / fadeTime);
                yield return null;
            }
        }

        channel.Stop();
        channel.volume = sfxVolume;
        activeChannelRoutines[channel] = null;
    }

    // --- Dedicated Timed SFX (Rice Cooker) ---

    public void PlayTimedSFX(AudioClip clip, float maxDuration, float minPitch = 1f, float maxPitch = 1f)
    {
        if (clip == null || timedSfxSource == null)
            return;

        if (timedSfxRoutine != null)
            StopCoroutine(timedSfxRoutine);

        timedSfxSource.Stop();
        timedSfxSource.clip = clip;
        timedSfxSource.pitch = Random.Range(minPitch, maxPitch);
        timedSfxSource.volume = sfxVolume;
        timedSfxSource.Play();

        timedSfxRoutine = StartCoroutine(StopTimedAfterDuration(maxDuration));
    }

    public void StopTimedSFX()
    {
        if (timedSfxRoutine != null)
        {
            StopCoroutine(timedSfxRoutine);
            timedSfxRoutine = null;
        }

        if (timedSfxSource != null)
            timedSfxSource.Stop();
    }

    private IEnumerator StopTimedAfterDuration(float duration)
    {
        float fadeTime = Mathf.Clamp(cutoffFadeOut, 0f, duration * 0.4f);
        float playTime = Mathf.Max(0f, duration - fadeTime);

        if (playTime > 0f)
            yield return new WaitForSeconds(playTime);

        if (fadeTime > 0f && timedSfxSource.isPlaying)
        {
            float startVol = timedSfxSource.volume;
            float elapsed = 0f;
            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                timedSfxSource.volume = Mathf.Lerp(startVol, 0f, elapsed / fadeTime);
                yield return null;
            }
        }

        timedSfxSource.Stop();
        timedSfxSource.volume = sfxVolume;
        timedSfxRoutine = null;
    }

    // --- Movement Footsteps (Skips Leading Silence & Stops Immediately When Idle) ---

    public void UpdateFootsteps(bool isMoving)
    {
        if (!isMoving || footstepClip == null || Time.timeScale == 0f)
        {
            if (footstepSource != null && footstepSource.isPlaying)
                footstepSource.Stop();
            return;
        }

        if (!footstepSource.isPlaying)
        {
            footstepSource.clip = footstepClip;
            footstepSource.loop = true;
            footstepSource.pitch = 1f;
            footstepSource.volume = footstepVolume;
            footstepSource.time = Mathf.Clamp(footstepStartTime, 0f, Mathf.Max(0f, footstepClip.length - 0.1f));
            footstepSource.Play();
        }
        else
        {
            footstepSource.volume = footstepVolume;
        }
    }

    // --- Background Ambience & Day/Night Crossfade ---

    private void StartKitchenAmbience()
    {
        if (busyKitchenLoop == null)
            return;

        kitchenAmbienceSource.clip = busyKitchenLoop;
        kitchenAmbienceSource.volume = kitchenAmbienceVolume;
        kitchenAmbienceSource.Play();
    }

    private void TrySubscribeToDayNight()
    {
        if (isSubscribedToCycle || DayNightCycle.Instance == null)
            return;

        DayNightCycle.Instance.OnNightStateChanged += HandleNightChanged;
        isSubscribedToCycle = true;

        bool isNight = DayNightCycle.Instance.IsNight;
        SetupLoop(cityDayAmbienceSource, busyCityDayLoop, isNight ? 0f : cityAmbienceVolume);
        SetupLoop(cityNightAmbienceSource, busyCityNightLoop, isNight ? cityAmbienceVolume : 0f);
    }

    private void SetupLoop(AudioSource source, AudioClip clip, float initialVolume)
    {
        if (clip == null) return;
        source.clip = clip;
        source.volume = initialVolume;
        source.Play();
    }

    private void HandleNightChanged(bool isNight)
    {
        if (cityFadeRoutine != null)
            StopCoroutine(cityFadeRoutine);

        cityFadeRoutine = StartCoroutine(CrossfadeCityAmbience(isNight));
    }

    private IEnumerator CrossfadeCityAmbience(bool toNight)
    {
        float elapsed = 0f;
        float startDay = cityDayAmbienceSource.volume;
        float startNight = cityNightAmbienceSource.volume;
        float targetDay = toNight ? 0f : cityAmbienceVolume;
        float targetNight = toNight ? cityAmbienceVolume : 0f;

        while (elapsed < ambienceFadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = ambienceFadeDuration > 0f ? Mathf.Clamp01(elapsed / ambienceFadeDuration) : 1f;
            cityDayAmbienceSource.volume = Mathf.Lerp(startDay, targetDay, t);
            cityNightAmbienceSource.volume = Mathf.Lerp(startNight, targetNight, t);
            yield return null;
        }

        cityDayAmbienceSource.volume = targetDay;
        cityNightAmbienceSource.volume = targetNight;
    }
}
