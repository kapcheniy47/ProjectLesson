using UnityEngine;
using UnityEngine.SceneManagement;

public class ButtonPanelWinLosae : MonoBehaviour
{
    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
