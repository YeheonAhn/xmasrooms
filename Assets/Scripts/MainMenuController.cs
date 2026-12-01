using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Loads the 3D Map scene when the MainScene Start button is pressed.
/// Attach this to the MainScene Canvas.
/// </summary>
public sealed class MainMenuController : MonoBehaviour
{
    private void Awake()
    {
        Button startButton = GetComponentInChildren<Button>(true);
        if (startButton != null)
            startButton.onClick.AddListener(LoadMapScene);
    }

    private void LoadMapScene()
    {
        SceneManager.LoadScene("Map");
    }
}
