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
    [SerializeField] private Button _clearButton;  // Кнопка для очистки
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private AudioSource _audioSource;  // Для проигрывания звука
    [SerializeField] private AudioClip[] _soundClips;

    // Добавляем массив спрайтов, которые можно будет выбирать по имени
    [SerializeField] private Sprite[] _availableSprites;  // Массив доступных спрайтов

    private void Start()
    {
        _terminalUI.SetActive(false);
        _consoleText.text = "";
        _submitButton.onClick.AddListener(HandleCommand);
        _clearButton.onClick.AddListener(ClearConsole); // Подключаем очистку консоли по кнопке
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
            _outputText.text = "Welcome to the HTML-like terminal.\nEnter a command:";
            _inputField.text = "";  // Очищаем поле ввода только при открытии
            _inputField.Select();
            _inputField.ActivateInputField();
        }
    }

    public void HandleCommand()
    {
        string input = _inputField.text.Trim();

        // Если поле ввода пустое — ничего не делаем
        if (string.IsNullOrEmpty(input))
        {
            DisplayToConsole("No command entered.");
            return;
        }

        // Обрабатываем команду
        string result = ParseHTML(input);

        // Добавляем команду и результат в терминал
        _outputText.text += $"\n> {input}";
        _outputText.text += $"\n{result}";

        // Показываем результат в консоли
        DisplayToConsole(result);

        // Не очищаем поле автоматически
        _inputField.text = "";  // Очищаем поле ввода после выполнения команды
        _inputField.ActivateInputField(); // Снова активируем поле ввода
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
                return $"Color changed to {color}.";
            }
            return $"Invalid color value: {color}.";
        }
        else if (input.StartsWith("<sprite=") && input.EndsWith(">"))
        {
            string spriteName = input.Substring(8, input.Length - 9);
            Sprite newSprite = FindSpriteByName(spriteName); // Теперь эта функция найдёт спрайт по имени
            if (newSprite != null)
            {
                _spriteRenderer.sprite = newSprite;
                return $"Sprite changed to {spriteName}.";
            }
            return $"Sprite '{spriteName}' not found.";
        }
        else if (input.StartsWith("<scale=") && input.EndsWith(">"))
        {
            string scaleValue = input.Substring(7, input.Length - 8);
            if (float.TryParse(scaleValue, out float newScale))
            {
                _spriteRenderer.transform.localScale = new Vector3(newScale, newScale, 1);
                return $"Scale changed to {newScale}.";
            }
            return $"Invalid scale value: {scaleValue}.";
        }
        else if (input.StartsWith("<opacity=") && input.EndsWith(">"))
        {
            string opacityValue = input.Substring(9, input.Length - 10); // Извлекаем значение прозрачности
            if (int.TryParse(opacityValue, out int opacity) && opacity >= 0 && opacity <= 255)
            {
                // Преобразуем значение от 0-255 в диапазон от 0-1 для Unity
                float normalizedOpacity = opacity / 255f;
                Color currentColor = _spriteRenderer.color;
                _spriteRenderer.color = new Color(currentColor.r, currentColor.g, currentColor.b, normalizedOpacity);

                return $"Opacity set to {opacity}.";
            }
            return $"Invalid opacity value. Please enter a value between 0 and 255.";
        }
        else if (input.StartsWith("<rotate=") && input.EndsWith(">"))
        {
            string rotationValue = input.Substring(8, input.Length - 9);
            if (float.TryParse(rotationValue, out float rotation))
            {
                _spriteRenderer.transform.rotation = Quaternion.Euler(0, 0, rotation); // Поворот объекта
                return $"Rotation changed to {rotation} degrees.";
            }
            return $"Invalid rotation value: {rotationValue}.";
        }
        else if (input.StartsWith("<reset>"))
        {
            // Сбрасываем значения по умолчанию
            _spriteRenderer.color = Color.white;
            _spriteRenderer.transform.localScale = Vector3.one;
            _spriteRenderer.transform.rotation = Quaternion.identity;
            return "Sprite reset to default settings.";
        }
        else if (input.StartsWith("<playsound=") && input.EndsWith(">"))
        {
            string soundName = input.Substring(11, input.Length - 12);
            AudioClip sound = FindSoundByName(soundName);
            if (sound != null)
            {
                _audioSource.PlayOneShot(sound);
                return $"Playing sound: {soundName}.";
            }
            return $"Sound '{soundName}' not found.";
        }
        else if (input.StartsWith("<help>"))
        {
            return "Available commands:\n" +
                   "<b></b> - Bold text\n" +
                   "<i></i> - Italic text\n" +
                   "<color=></color> - Change text or sprite color\n" +
                   "<sprite=></sprite> - Change sprite\n" +
                   "<scale=></scale> - Scale sprite\n" +
                   "<opacity=></opacity> - Change sprite opacity\n" +
                   "<rotate=></rotate> - Rotate sprite\n" +
                   "<reset> - Reset sprite properties\n" +
                   "<playsound=></playsound> - Play sound\n" +
                   "<help> - Show this help menu";
        }
        else
        {
            return "Unknown command or invalid HTML-like syntax.";
        }
    }

    private Sprite FindSpriteByName(string name)
    {
        foreach (Sprite sprite in _availableSprites) // Ищем спрайт по имени в массиве _availableSprites
        {
            if (sprite.name == name)
                return sprite;
        }
        return null; // Если спрайт не найден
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
        _consoleText.text = message; // Показываем сообщение в консоли
    }

    // Очищаем консоль при нажатии кнопки "Clear"
    private void ClearConsole()
    {
        _consoleText.text = "";
    }
}
