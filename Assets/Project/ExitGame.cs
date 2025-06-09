using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ExitGameOnButtonClick : MonoBehaviour
{
    [SerializeField] private Button exitButton; // Кнопка, при нажатии на которую игра закроется

    private void Start()
    {
        // Проверяем, есть ли кнопка, и подписываемся на её нажатие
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
        UnityEditor.EditorApplication.isPlaying = false; // Остановить игру в редакторе
#else
            Application.Quit(); // Закрыть приложение в билде
#endif
    }
}