using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class HTMLTerminal : MonoBehaviour
{
    [SerializeField] private GameObject _terminalUI;
    [SerializeField] private TMP_InputField _inputField;
    [SerializeField] private TMP_Text _outputText;
    [SerializeField] private TMP_Text _consoleText;
    [SerializeField] private Button _submitButton;
    [SerializeField] private Button _clearButton; // Кнопка для очистки
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private AudioSource _audioSource; // Для проигрывания звука
    [SerializeField] private AudioClip[] _soundClips;

    [SerializeField] private Sprite[] _availableSprites; // Массив доступных спрайтов

    public event System.Action<string> OnCommandExecuted; // Событие для других скриптов

    private void OnEnable()
    {
        _consoleText.text = "";
        _submitButton.onClick.AddListener(HandleCommand);
        _clearButton.onClick.AddListener(ClearConsole);
    }

    private void OnDisable()
    {
        _consoleText.text = "";
        _submitButton.onClick.RemoveListener(HandleCommand);
        _clearButton.onClick.RemoveListener(ClearConsole);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ToggleTerminal(false);
        }
    }

    public void ToggleTerminal(bool state)
    {
        _terminalUI.SetActive(state);
        if (state)
        {
            _outputText.text = "Добро пожаловать в терминал HTML.\nВведите команду:";
            _inputField.text = "";
            _inputField.Select();
            _inputField.ActivateInputField();
        }
    }

    public void HandleCommand()
    {
        string input = _inputField.text.Trim();

        if (string.IsNullOrEmpty(input))
        {
            DisplayToConsole("Команда не введена.");
            return;
        }

        string result = ParseHTML(input);

        _outputText.text += $"\n> {input}";
        _outputText.text += $"\n{result}";

        DisplayToConsole(result);

        _inputField.text = "";
        _inputField.ActivateInputField();

        OnCommandExecuted?.Invoke(input); // Вызов события при выполнении команды
    }

    private string ParseHTML(string input)
    {
        if (input.StartsWith("<b>") && input.EndsWith("</b>"))
        {
            string content = input.Substring(3, input.Length - 7);
            return $"<b>{content}</b>";
        }
        else if (input.StartsWith("<i>") && input.EndsWith("</i>"))
        {
            string content = input.Substring(3, input.Length - 7);
            return $"<i>{content}</i>";
        }
        else if (input.StartsWith("<color=") && input.Contains("</color>"))
        {
            int endIndex = input.IndexOf(">");
            string color = input.Substring(7, endIndex - 7);
            string content = input.Substring(endIndex + 1, input.Length - endIndex - 9);

            if (ColorUtility.TryParseHtmlString(color, out Color newColor))
            {
                _spriteRenderer.color = newColor;
                return $"Цвет изменён на {color}.";
            }
            return $"Неверное значение цвета: {color}.";
        }
        else if (input.StartsWith("<sprite=") && input.EndsWith(">"))
        {
            string spriteName = input.Substring(8, input.Length - 9);
            Sprite newSprite = FindSpriteByName(spriteName);
            if (newSprite != null)
            {
                _spriteRenderer.sprite = newSprite;
                return $"Спрайт изменён на {spriteName}.";
            }
            return $"Спрайт '{spriteName}' не найден.";
        }
        else if (input.StartsWith("<scale=") && input.EndsWith(">"))
        {
            string scaleValue = input.Substring(7, input.Length - 8);
            if (float.TryParse(scaleValue, out float newScale))
            {
                _spriteRenderer.transform.localScale = new Vector3(newScale, newScale, 1);
                return $"Масштаб изменён на {newScale}.";
            }
            return $"Неверное значение масштаба: {scaleValue}.";
        }
        else if (input.StartsWith("<opacity=") && input.EndsWith(">"))
        {
            string opacityValue = input.Substring(9, input.Length - 10);
            if (int.TryParse(opacityValue, out int opacity) && opacity >= 0 && opacity <= 255)
            {
                float normalizedOpacity = opacity / 255f;
                Color currentColor = _spriteRenderer.color;
                _spriteRenderer.color = new Color(currentColor.r, currentColor.g, currentColor.b, normalizedOpacity);

                return $"Прозрачность установлена на {opacity}.";
            }
            return $"Неверное значение прозрачности. Укажите значение от 0 до 255.";
        }
        else if (input.StartsWith("<rotate=") && input.EndsWith(">"))
        {
            string rotationValue = input.Substring(8, input.Length - 9);
            if (float.TryParse(rotationValue, out float rotation))
            {
                _spriteRenderer.transform.Rotate(0, 0, rotation);
                return $"Поворот изменён на дополнительные {rotation} градусов.";
            }
            return $"Неверное значение поворота: {rotationValue}.";
        }
        else if (input.StartsWith("<reset>"))
        {
            _spriteRenderer.color = Color.white;
            _spriteRenderer.transform.localScale = Vector3.one;
            _spriteRenderer.transform.rotation = Quaternion.identity;
            return "Спрайт сброшен к настройкам по умолчанию.";
        }
        else if (input.StartsWith("<playsound=") && input.EndsWith(">"))
        {
            string soundName = input.Substring(11, input.Length - 12);
            AudioClip sound = FindSoundByName(soundName);
            if (sound != null)
            {
                _audioSource.PlayOneShot(sound);
                return $"Воспроизведение звука: {soundName}.";
            }
            return $"Звук '{soundName}' не найден.";
        }
        else if (input.StartsWith("<help>"))
        {
            return "Доступные команды:\n" +
                   "<b></b> - Сделать текст жирным\n" +
                   "<i></i> - Сделать текст курсивом\n" +
                   "<color=></color> - Изменить цвет текста или спрайта\n" +
                   "<sprite=></sprite> - Изменить спрайт\n" +
                   "<scale=></scale> - Изменить масштаб спрайта\n" +
                   "<opacity=></opacity> - Изменить прозрачность спрайта (0-255)\n" +
                   "<rotate=></rotate> - Повернуть спрайт на указанное количество градусов\n" +
                   "<reset> - Сбросить свойства спрайта\n" +
                   "<playsound=></playsound> - Проиграть звук\n" +
                   "<help> - Показать это меню помощи";
        }
        else
        {
            return "Неизвестная команда или неверный синтаксис HTML.";
        }
    }

    private Sprite FindSpriteByName(string name)
    {
        foreach (Sprite sprite in _availableSprites)
        {
            if (sprite.name == name)
                return sprite;
        }
        return null;
    }

    private AudioClip FindSoundByName(string name)
    {
        foreach (AudioClip sound in _soundClips)
        {
            if (sound.name == name)
                return sound;
        }
        return null;
    }

    private void DisplayToConsole(string message)
    {
        _consoleText.text = message;
    }

    private void ClearConsole()
    {
        _consoleText.text = "";
    }
}
