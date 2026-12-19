using UnityEngine;
using UnityEngine.UI;

public class PauseButton : MonoBehaviour
{
    [SerializeField] private GameObject _panelPause;
    private Button _button;

    void Start()
    {
        _button = GetComponent<Button>();
        if (_button != null)
            _button.onClick.AddListener(TogglePause);
        else
            Debug.LogWarning("На объекте нет компонента Button!");
    }

    // Публичный метод — можно вызывать и из Inspector, и из кода
    public void TogglePause()
    {
        if (_panelPause == null) return;

        bool isActive = !_panelPause.activeSelf;
        _panelPause.SetActive(isActive);

        // Останавливаем/возобновляем игру
        //Time.timeScale = isActive ? 0f : 1f;
    }
}
