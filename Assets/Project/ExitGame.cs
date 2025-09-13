using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ExitGameOnButtonClick : MonoBehaviour
{
    [SerializeField] private Button exitButton;
    [SerializeField] private Button restartButton;

    private void Start()
    {
        if (exitButton != null & restartButton != null)
        {
            exitButton.onClick.AddListener(BackToMenu);
            restartButton.onClick.AddListener(RestartGame);
        }
    }

    private void BackToMenu()
    {
        SceneManager.LoadScene(0);
    }
    private void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}