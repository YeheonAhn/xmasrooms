using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Finds a key directly in the first-person camera's line of sight and handles E interaction.
/// The prompt and the top-left collection counter are created at runtime for the Map scene.
/// </summary>
public sealed class KeyInteractor : MonoBehaviour
{
    private const float InteractionScreenSize = 0.2f;
    private const int HorizontalRayCount = 9;
    private const int VerticalRayCount = 9;

    public static int CollectedKeyCount { get; private set; }
    public static int TotalKeyCount { get; private set; }

    [SerializeField, Min(0.1f)] private float interactionDistance = 3.5f;
    [SerializeField] private Camera firstPersonCamera;

    private readonly List<KeyItem> keys = new List<KeyItem>();
    private TextMeshProUGUI promptText;
    private TextMeshProUGUI counterText;
    private KeyItem currentKey;

    private void Awake()
    {
        if (firstPersonCamera == null)
            firstPersonCamera = Camera.main;

        DiscoverKeys();
        TotalKeyCount = keys.Count;
        CreateUI();
        RefreshCounter();
    }

    private void DiscoverKeys()
    {
        keys.AddRange(FindObjectsByType<KeyItem>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        if (keys.Count > 0)
            return;

        int keyLayer = LayerMask.NameToLayer("Key");
        MeshCollider[] meshColliders = FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < meshColliders.Length; i++)
        {
            MeshCollider meshCollider = meshColliders[i];
            bool isKeyLayer = keyLayer >= 0 && meshCollider.gameObject.layer == keyLayer;
            bool isKeyAsset = meshCollider.gameObject.name.IndexOf("Key", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (!isKeyLayer && !isKeyAsset)
                continue;

            KeyItem key = meshCollider.GetComponent<KeyItem>();
            if (key == null)
                key = meshCollider.gameObject.AddComponent<KeyItem>();
            if (!keys.Contains(key))
                keys.Add(key);
        }
    }

    private void Update()
    {
        currentKey = FindKeyInView();
        promptText.enabled = currentKey != null;

        if (currentKey != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            currentKey.Collect();
            RefreshCounter();
            currentKey = null;
            promptText.enabled = false;
        }
    }

    private KeyItem FindKeyInView()
    {
        if (firstPersonCamera == null)
            return null;

        float left = 0.5f - InteractionScreenSize * 0.4f;
        float right = 0.5f + InteractionScreenSize * 0.4f;
        float bottom = 0f;
        float top = 0.8f;
        KeyItem closestKey = null;
        float closestDistance = float.MaxValue;

        for (int x = 0; x < HorizontalRayCount; x++)
        {
            float viewportX = Mathf.Lerp(left, right, x / (HorizontalRayCount - 1f));
            for (int y = 0; y < VerticalRayCount; y++)
            {
                float viewportY = Mathf.Lerp(bottom, top, y / (VerticalRayCount - 1f));
                Ray ray = firstPersonCamera.ViewportPointToRay(new Vector3(viewportX, viewportY, 0f));

                if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    continue;

                KeyItem key = hit.collider.GetComponentInParent<KeyItem>();
                if (key != null && !key.IsCollected && hit.distance < closestDistance)
                {
                    closestKey = key;
                    closestDistance = hit.distance;
                }
            }
        }

        return closestKey;
    }

    private void RefreshCounter()
    {
        int collected = 0;
        for (int i = 0; i < keys.Count; i++)
        {
            if (keys[i] != null && keys[i].IsCollected)
                collected++;
        }

        counterText.text = $"Key {collected}/{keys.Count}";
        CollectedKeyCount = collected;
        TotalKeyCount = keys.Count;
    }

    private void CreateUI()
    {
        GameObject canvasObject = new GameObject("Key UI");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = firstPersonCamera;
        canvas.planeDistance = 1f;
        canvas.sortingOrder = 100;
        CanvasScaler canvasScaler = canvasObject.AddComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        canvasScaler.matchWidthOrHeight = 0.5f;

        counterText = CreateText(canvasObject.transform, "Key Counter", 26, TextAlignmentOptions.TopLeft);
        RectTransform counterRect = counterText.rectTransform;
        counterRect.anchorMin = new Vector2(0f, 1f);
        counterRect.anchorMax = new Vector2(0f, 1f);
        counterRect.pivot = new Vector2(0f, 1f);
        counterRect.anchoredPosition = new Vector2(24f, -24f);
        counterRect.sizeDelta = new Vector2(260f, 45f);

        promptText = CreateText(canvasObject.transform, "Key Prompt", 28, TextAlignmentOptions.Center);
        promptText.text = "Pressed [E]";
        RectTransform promptRect = promptText.rectTransform;
        promptRect.anchorMin = new Vector2(0.5f, 0.5f);
        promptRect.anchorMax = new Vector2(0.5f, 0.5f);
        promptRect.pivot = new Vector2(0.5f, 0.5f);
        promptRect.anchoredPosition = new Vector2(0f, -70f);
        promptRect.sizeDelta = new Vector2(420f, 55f);
        promptText.enabled = false;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string objectName, int fontSize, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.fontStyle = FontStyles.Bold;
        text.raycastTarget = false;
        return text;
    }
}
