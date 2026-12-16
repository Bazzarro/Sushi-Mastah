using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class TopDownCameraFollow : MonoBehaviour
{
    public Transform target;

    // Kept for compatibility with the existing scene and bootstrap.
    public Vector3 offset = new Vector3(0f, 7.4f, -9.2f);
    public float smoothTime = 0.24f;

    [Header("kitchen overview")]
    [SerializeField] private float roomMinX = -5.10f;
    [SerializeField] private float roomMaxX = 4.30f;
    [SerializeField] private float roomMinZ = -3.05f;
    [SerializeField] private float roomMaxZ = 3.40f;
    [SerializeField] private float lookHeight = 0.45f;
    [SerializeField] private float gameplayFieldOfView = 52f;
    [SerializeField] private float referenceAspect = 1.7777778f;

    [Header("subtle player follow")]
    [SerializeField, Range(0f, 0.9f)] private float centerDeadZone = 0.42f;
    [SerializeField] private float maxHorizontalShift = 0.45f;
    [SerializeField] private float maxDepthShift = 0.28f;

    [Header("station emphasis")]
    [SerializeField] private float stationPanX = 0.7f;
    [SerializeField] private float stationPanZ = 0.45f;
    [SerializeField] private float stationFieldOfView = 50.5f;
    [SerializeField] private float stationSmoothTime = 0.15f;

    [Header("visibility")]
    [SerializeField] private float cutawayRadius = 0.22f;
    [SerializeField] private float fieldOfViewSpeed = 7f;

    [Header("level start camera move")]
    [SerializeField] private float introDuration = 0.9f;
    [SerializeField] private float introExtraHeight = 1.2f;
    [SerializeField] private float introExtraFieldOfView = 3f;

    [Header("Order camera shake")]
    [SerializeField] private float shakeDuration;
    [SerializeField] private float shakeMagnitude;
    private float shakeTimeRemaining;

    private Camera attachedCamera;
    private Vector3 velocity;
    private Transform focusStation;
    private float focusUntil;
    private float introUntil;
    private float floorY;
    private bool initialized;

    private readonly Dictionary<Renderer, bool> hiddenWallRenderers = new Dictionary<Renderer, bool>();

    private bool IsStationFocused => focusStation != null && Time.time < focusUntil;
    private bool IsIntroActive => Time.time < introUntil;

    private void Awake()
    {
        attachedCamera = GetComponent<Camera>();
    }

    private void Start()
    {
        if (target == null)
            return;

        ConfigureForKitchen();
        BeginIntro();
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        EnsureInitialized();

        if (focusStation != null && Time.time >= focusUntil)
            focusStation = null;

        Vector3 lookPoint = GetOverviewLookPoint();
        float wantedFov = gameplayFieldOfView;
        float currentSmoothTime = smoothTime;

        if (IsStationFocused)
        {
            lookPoint += GetStationPan(focusStation.position);
            wantedFov = stationFieldOfView;
            currentSmoothTime = stationSmoothTime;
        }

        Vector3 wantedOffset = offset;
        if (IsIntroActive)
            wantedOffset += Vector3.up * introExtraHeight;

        Vector3 wantedPosition = lookPoint + wantedOffset;
        transform.position = Vector3.SmoothDamp(
            transform.position,
            wantedPosition,
            ref velocity,
            Mathf.Max(0.01f, currentSmoothTime));

        Quaternion wantedRotation = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            wantedRotation,
            1f - Mathf.Exp(-10f * Time.deltaTime));

        if (attachedCamera != null)
        {
            float aspectSafeFov = GetAspectSafeFieldOfView(wantedFov);
            if (IsIntroActive)
                aspectSafeFov += introExtraFieldOfView;

            attachedCamera.fieldOfView = Mathf.Lerp(
                attachedCamera.fieldOfView,
                aspectSafeFov,
                1f - Mathf.Exp(-fieldOfViewSpeed * Time.deltaTime));
        }

        UpdateWallCutaways();

        // Smoothly move the camera toward the desired position.
        Vector3 smoothPosition = Vector3.SmoothDamp(
            transform.position,
            wantedPosition,
            ref velocity,
            Mathf.Max(0.01f, currentSmoothTime)
        );

        Vector3 shakeOffset = Vector3.zero;

        // If the camera is currently shaking...
        if (shakeTimeRemaining > 0f)
        {
            // Make the shake weaker as the remaining time decreases.
            float strength =
                shakeMagnitude * (shakeTimeRemaining / shakeDuration);

            // Create a random movement in every direction.
            shakeOffset = Random.insideUnitSphere * strength;

            // Count down the remaining shake time.
            shakeTimeRemaining -= Time.deltaTime;
        }

        // Apply the smooth movement plus the temporary shake.
        transform.position = smoothPosition + shakeOffset;
    }

    public void ConfigureForKitchen()
    {
        if (attachedCamera == null)
            attachedCamera = GetComponent<Camera>();

        if (target != null)
            floorY = target.position.y;

        // Force the stable overview values so old serialized camera attempts cannot override them.
        offset = new Vector3(0f, 7.4f, -9.2f);
        smoothTime = 0.24f;

        if (attachedCamera != null)
        {
            attachedCamera.orthographic = false;
            attachedCamera.fieldOfView = GetAspectSafeFieldOfView(gameplayFieldOfView);
        }

        initialized = target != null;
    }

    public void SnapToTarget()
    {
        if (target == null)
            return;

        ConfigureForKitchen();

        Vector3 lookPoint = GetOverviewLookPoint(false);
        transform.position = lookPoint + offset;
        transform.rotation = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
        velocity = Vector3.zero;

        if (attachedCamera != null)
            attachedCamera.fieldOfView = GetAspectSafeFieldOfView(gameplayFieldOfView);

        UpdateWallCutaways();
    }

    public void FocusOnStation(Transform station, float duration)
    {
        if (station == null || target == null)
            return;

        focusStation = station;
        focusUntil = Time.time + Mathf.Max(0.35f, duration);
    }

    // Starts a camera shake.
    // duration controls how long it lasts.
    // magnitude controls how strong the movement is.
    public void Shake(float duration, float magnitude)
    {
        shakeDuration = duration;
        shakeMagnitude = magnitude;
        shakeTimeRemaining = duration;
    }

    private void EnsureInitialized()
    {
        if (initialized)
            return;

        ConfigureForKitchen();
    }

    private void BeginIntro()
    {
        introUntil = Time.time + Mathf.Max(0f, introDuration);
        velocity = Vector3.zero;

        Vector3 lookPoint = GetOverviewLookPoint(false);
        transform.position = lookPoint + offset + Vector3.up * introExtraHeight;
        transform.rotation = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);

        if (attachedCamera != null)
            attachedCamera.fieldOfView = GetAspectSafeFieldOfView(gameplayFieldOfView) + introExtraFieldOfView;
    }

    private Vector3 GetOverviewLookPoint(bool includePlayerDrift = true)
    {
        float centerX = (roomMinX + roomMaxX) * 0.5f;
        float centerZ = (roomMinZ + roomMaxZ) * 0.5f;
        Vector3 roomCenter = new Vector3(centerX, floorY + lookHeight, centerZ);

        if (!includePlayerDrift || target == null)
            return roomCenter;

        float normalizedX = Mathf.InverseLerp(roomMinX, roomMaxX, target.position.x) * 2f - 1f;
        float normalizedZ = Mathf.InverseLerp(roomMinZ, roomMaxZ, target.position.z) * 2f - 1f;

        float xShift = ApplyDeadZone(normalizedX, centerDeadZone) * maxHorizontalShift;
        float zShift = ApplyDeadZone(normalizedZ, centerDeadZone) * maxDepthShift;

        return roomCenter + new Vector3(xShift, 0f, zShift);
    }

    private Vector3 GetStationPan(Vector3 stationPosition)
    {
        float centerX = (roomMinX + roomMaxX) * 0.5f;
        float centerZ = (roomMinZ + roomMaxZ) * 0.5f;

        float normalizedX = Mathf.Clamp((stationPosition.x - centerX) / Mathf.Max(0.01f, (roomMaxX - roomMinX) * 0.5f), -1f, 1f);
        float normalizedZ = Mathf.Clamp((stationPosition.z - centerZ) / Mathf.Max(0.01f, (roomMaxZ - roomMinZ) * 0.5f), -1f, 1f);

        return new Vector3(normalizedX * stationPanX, 0f, normalizedZ * stationPanZ);
    }

    private float GetAspectSafeFieldOfView(float baseVerticalFov)
    {
        if (attachedCamera == null || attachedCamera.aspect <= 0.01f || referenceAspect <= 0.01f)
            return baseVerticalFov;

        if (attachedCamera.aspect >= referenceAspect)
            return baseVerticalFov;

        float halfVerticalRadians = baseVerticalFov * Mathf.Deg2Rad * 0.5f;
        float horizontalTan = Mathf.Tan(halfVerticalRadians) * referenceAspect;
        float neededVerticalRadians = Mathf.Atan(horizontalTan / attachedCamera.aspect) * 2f;
        return neededVerticalRadians * Mathf.Rad2Deg;
    }

    private static float ApplyDeadZone(float value, float deadZone)
    {
        float magnitude = Mathf.Abs(value);
        if (magnitude <= deadZone)
            return 0f;

        float remapped = Mathf.InverseLerp(deadZone, 1f, magnitude);
        remapped = remapped * remapped * (3f - 2f * remapped);
        return Mathf.Sign(value) * remapped;
    }

    private void UpdateWallCutaways()
    {
        RestoreHiddenWalls();

        if (target == null)
            return;

        HideBlockingWalls(target.position + Vector3.up * 0.55f);

        if (IsStationFocused)
            HideBlockingWalls(focusStation.position + Vector3.up * 0.45f);
    }

    private void HideBlockingWalls(Vector3 destination)
    {
        Vector3 direction = destination - transform.position;
        float distance = direction.magnitude;
        if (distance <= 0.01f)
            return;

        RaycastHit[] hits = Physics.SphereCastAll(
            transform.position,
            cutawayRadius,
            direction / distance,
            distance,
            ~0,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hits.Length; i++)
        {
            Transform wallRoot = FindWallRoot(hits[i].collider.transform);
            if (wallRoot == null)
                continue;

            Renderer[] renderers = wallRoot.GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < renderers.Length; j++)
                HideRenderer(renderers[j]);
        }
    }

    private static Transform FindWallRoot(Transform start)
    {
        Transform current = start;
        while (current != null)
        {
            if (current.name.ToLowerInvariant().Contains("wall"))
                return current;

            current = current.parent;
        }

        return null;
    }

    private void HideRenderer(Renderer renderer)
    {
        if (renderer == null || hiddenWallRenderers.ContainsKey(renderer))
            return;

        hiddenWallRenderers.Add(renderer, renderer.enabled);
        renderer.enabled = false;
    }

    private void RestoreHiddenWalls()
    {
        foreach (KeyValuePair<Renderer, bool> pair in hiddenWallRenderers)
        {
            if (pair.Key != null)
                pair.Key.enabled = pair.Value;
        }

        hiddenWallRenderers.Clear();
    }

    private void OnDisable()
    {
        RestoreHiddenWalls();
    }
}
