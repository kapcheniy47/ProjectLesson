using System;
using UnityEngine;

public class ColliderToggle : MonoBehaviour
{
    [SerializeField] private HTMLTerminal _terminal;  // Ссылка на HTMLTerminal
    [SerializeField] private string _targetCommand; // Команда, на которую будет реагировать
    [SerializeField] private BoxCollider2D _collider2D;  // Ссылка на BoxCollider2D
    [SerializeField] private bool _toggleState = true; // Переменная для состояния коллайдера

    private void OnEnable()
    {
        if (_terminal != null)
        {
            _terminal.OnCommandExecuted += HandleCommandExecuted;
        }
    }

    private void OnDisable()
    {
        if (_terminal != null)
        {
            _terminal.OnCommandExecuted -= HandleCommandExecuted;
        }
    }

    void HandleCommandExecuted(string command)
    {
        // Выводим команду в консоль
        Debug.Log($"Received command: {command.Trim()}");

        // Выводим _targetCommand в консоль для понимания, что мы ищем
        Debug.Log($"Target command: {_targetCommand.Trim()}");

        // Используем регулярное выражение, чтобы извлечь команду без параметров
        string pattern = @"^<(\w+)";
        var match = System.Text.RegularExpressions.Regex.Match(command.Trim(), pattern);

        if (match.Success)
        {
            string baseCommand = match.Groups[1].Value;

            // Сравниваем только базовую команду с _targetCommand
            if (baseCommand.Equals(_targetCommand.Trim('<', '>'), StringComparison.OrdinalIgnoreCase))
            {
                Debug.Log("Command matched! Toggling Collider.");
                ToggleCollider(); // Переключаем коллайдер
            }
            else
            {
                Debug.Log("Command did not match.");
            }
        }
        else
        {
            Debug.Log("Invalid command format.");
        }
    }


    private void ToggleCollider()
    {
        _collider2D.enabled = _toggleState;
        Debug.Log("кайф");
    }
}
