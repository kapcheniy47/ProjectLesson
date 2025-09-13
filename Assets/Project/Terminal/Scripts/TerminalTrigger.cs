using UnityEngine;
using UnityEngine.Rendering;

public class TerminalTrigger : MonoBehaviour
{
    [SerializeField] private GameObject _buttonPrompt;
    [SerializeField] private KeyCode _buttonInteractionOpen = KeyCode.Q;
    [SerializeField] private KeyCode _buttonInteractionClose = KeyCode.Escape;
    [SerializeField] private GameObject _terminalObj;
    [SerializeField] private PlayerMoveController _playerMoveController;
    [SerializeField] private Volume _terminalVolume;

    private bool _isPlayerInside = false;

    private void Start()
    {
        CloseTerminal();
        _buttonPrompt.SetActive(false);
    }

    private void Update()
    {
        if (!_isPlayerInside) return;

        if (Input.GetKeyDown(_buttonInteractionOpen))
        {
            // Если терминал закрыт - открываем, если открыт - закрываем
            if (!_terminalObj.activeSelf)
            {
                OpenTerminal();
            }
            else
            {
                CloseTerminal();
            }
        }
        else if (Input.GetKeyDown(_buttonInteractionClose) && _terminalObj.activeSelf)
        {
            CloseTerminal();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            _isPlayerInside = true;
            _buttonPrompt.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            _isPlayerInside = false;
            _buttonPrompt.SetActive(false);
            CloseTerminal();
        }
    }

    private void OpenTerminal()
    {
        _terminalObj.SetActive(true);
        _terminalVolume.weight = 1.0f;
        _playerMoveController.enabled = false;
    }

    public void CloseTerminal()
    {
        _terminalObj.SetActive(false);
        _terminalVolume.weight = 0.0f;
        _playerMoveController.enabled = true;
    }
}