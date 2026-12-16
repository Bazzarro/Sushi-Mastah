using System.Collections;
using UnityEngine;

public class StationFeedback : MonoBehaviour
{
    private Transform station;
    private TextMesh statusText;
    private Camera mainCamera;
    private Coroutine hideRoutine;
    private float heightOffset;

    public static StationFeedback Create(Transform station, float heightOffset = 0.35f)
    {
        StationFeedback existing = station.GetComponentInChildren<StationFeedback>(true);
        if (existing != null)
        {
            existing.station = station;
            existing.heightOffset = heightOffset;
            existing.UpdatePosition();
            return existing;
        }

        GameObject root = new GameObject("Station Feedback");
        root.transform.SetParent(station, true);

        StationFeedback feedback = root.AddComponent<StationFeedback>();
        feedback.station = station;
        feedback.heightOffset = heightOffset;
        feedback.Build();
        feedback.UpdatePosition();
        return feedback;
    }

    private void Build()
    {
        mainCamera = Camera.main;

        statusText = gameObject.AddComponent<TextMesh>();
        statusText.text = string.Empty;
        statusText.anchor = TextAnchor.MiddleCenter;
        statusText.alignment = TextAlignment.Center;
        statusText.fontSize = 48;
        statusText.characterSize = 0.03f;
        statusText.fontStyle = FontStyle.Bold;
        statusText.color = new Color(0.55f, 1f, 0.58f);

        MeshRenderer renderer = GetComponent<MeshRenderer>();
        if (renderer != null)
            renderer.sortingOrder = 300;

        gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        UpdatePosition();

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera != null)
            transform.rotation = mainCamera.transform.rotation;
    }

    public void ShowTemporary(string message, float duration)
    {
        if (hideRoutine != null)
            StopCoroutine(hideRoutine);

        statusText.text = message;
        gameObject.SetActive(true);
        FaceCameraImmediately();
        hideRoutine = StartCoroutine(HideAfter(duration));
    }

    public void ShowPersistent(string message)
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        statusText.text = message;
        gameObject.SetActive(true);
        FaceCameraImmediately();
    }

    public void Hide()
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        gameObject.SetActive(false);
    }

    private IEnumerator HideAfter(float duration)
    {
        yield return new WaitForSeconds(duration);
        gameObject.SetActive(false);
        hideRoutine = null;
    }

    private void FaceCameraImmediately()
    {
        UpdatePosition();

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera != null)
            transform.rotation = mainCamera.transform.rotation;
    }

    private void UpdatePosition()
    {
        if (station == null)
            return;

        if (TryGetStationBounds(out Bounds bounds))
        {
            transform.position = new Vector3(
                bounds.center.x,
                bounds.max.y + heightOffset,
                bounds.center.z);
            return;
        }

        transform.position = station.position + Vector3.up * heightOffset;
    }

    private bool TryGetStationBounds(out Bounds bounds)
    {
        Renderer[] renderers = station.GetComponentsInChildren<Renderer>(true);
        bool found = false;
        bounds = new Bounds(station.position, Vector3.zero);

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || renderer.transform.IsChildOf(transform))
                continue;

            if (!found)
            {
                bounds = renderer.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        if (found)
            return true;

        Collider stationCollider = station.GetComponent<Collider>();
        if (stationCollider != null && stationCollider.enabled)
        {
            bounds = stationCollider.bounds;
            return true;
        }

        return false;
    }
}