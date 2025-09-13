using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ExitGameOnButtonClick : MonoBehaviour
{
    [SerializeField] private Button exitButton;

    private void Start()
    {
        if (exitButton != null)
        {
            exitButton.onClick.AddListener(QuitGame);
        }
        else
        {
            Debug.LogError("Exit button is not assigned in the inspector!");
        }
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(); // Закрыть приложение в билде
#endif
    }
}