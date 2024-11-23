using UnityEngine;

public class TerminalTrigger : MonoBehaviour
{
    [SerializeField] private GameObject _buttonPrompt;
    [SerializeField] private KeyCode _buttonInteractionOpen; // Клавиша для открытия терминала
    [SerializeField] private KeyCode _buttonInteractionClose; // Клавиша для закрытия терминала
    [SerializeField] private GameObject _terminalObj;
    [SerializeField] private PlayerMoveController _playerMoveController;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            _buttonPrompt.SetActive(true);
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            // Открытие терминала
            if (Input.GetKeyDown(_buttonInteractionOpen) && !_terminalObj.activeSelf)
            {
                _terminalObj.SetActive(true);
                _playerMoveController.enabled = false; // Отключаем управление игроком
            }

            // Закрытие терминала
            if (Input.GetKeyDown(_buttonInteractionClose) && _terminalObj.activeSelf)
            {
                _terminalObj.SetActive(false);
                _playerMoveController.enabled = true; // Включаем управление игроком
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            _buttonPrompt.SetActive(false);
            _terminalObj.SetActive(false);
            _playerMoveController.enabled = true; // Включаем управление игроком при выходе из зоны действия
        }
    }
}
