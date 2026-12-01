using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Attach this to the exit object's trigger collider.
/// The player must collect all three keys before the game can be cleared.
/// </summary>
public sealed class ExitDoor : MonoBehaviour
{
    [SerializeField] private Camera uiCamera;
    [SerializeField, Min(1)] private int requiredKeyCount = 3;

    private TextMeshProUGUI interactionPrompt;
    private bool playerInside;
    private bool resultShown;

    private void Awake()
    {
        if (uiCamera == null)
            uiCamera = Camera.main;

        CreateInteractionPrompt();
    }

    private void Update()
    {
        if (!playerInside || resultShown)
            return;

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            TryEscape();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = true;
            interactionPrompt.enabled = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = false;
            interactionPrompt.enabled = false;
        }
    }

    private void TryEscape()
    {
        resultShown = true;
        if (KeyInteractor.CollectedKeyCount < requiredKeyCount)
        {
            GameObject warning = ShowMessage("You have not collected all the keys.", false);
            Destroy(warning, 2f);
            resultShown = false;
            return;
        }

        interactionPrompt.enabled = false;
        ShowMessage("GAME CLEAR", true);
        Invoke(nameof(ReturnToMainScene), 3f);
    }

    private void ReturnToMainScene()
    {
        SceneManager.LoadScene("MainScene");
    }

    private void CreateInteractionPrompt()
    {
        GameObject canvasObject = new GameObject("Exit Interaction UI");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = uiCamera;
        canvas.planeDistance = 1f;
        canvas.sortingOrder = 150;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GameObject textObject = new GameObject("Exit Interaction Prompt");
        textObject.transform.SetParent(canvasObject.transform, false);
        interactionPrompt = textObject.AddComponent<TextMeshProUGUI>();
        interactionPrompt.font = TMP_Settings.defaultFontAsset;
        interactionPrompt.fontSize = 28f;
        interactionPrompt.fontStyle = FontStyles.Bold;
        interactionPrompt.alignment = TextAlignmentOptions.Center;
        interactionPrompt.color = Color.white;
        interactionPrompt.text = "Press E to escape";
        interactionPrompt.raycastTarget = false;

        RectTransform promptRect = interactionPrompt.rectTransform;
        promptRect.anchorMin = new Vector2(0.5f, 0.5f);
        promptRect.anchorMax = new Vector2(0.5f, 0.5f);
        promptRect.pivot = new Vector2(0.5f, 0.5f);
        promptRect.anchoredPosition = new Vector2(0f, -70f);
        promptRect.sizeDelta = new Vector2(500f, 60f);
        interactionPrompt.enabled = false;
    }

    private GameObject ShowMessage(string message, bool clearScreen)
    {
        GameObject canvasObject = new GameObject("Exit Result UI");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = uiCamera;
        canvas.planeDistance = 0.5f;
        canvas.sortingOrder = 200;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (clearScreen)
        {
            GameObject backgroundObject = new GameObject("Black Screen");
            backgroundObject.transform.SetParent(canvasObject.transform, false);
            Image background = backgroundObject.AddComponent<Image>();
            background.color = Color.black;
            RectTransform backgroundRect = background.rectTransform;
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;
        }

        GameObject textObject = new GameObject("Exit Message");
        textObject.transform.SetParent(canvasObject.transform, false);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = clearScreen ? 64f : 42f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.text = message;
        text.raycastTarget = false;

        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = new Vector2(1600f, 180f);
        return canvasObject;
    }
}
