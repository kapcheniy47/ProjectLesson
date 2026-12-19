using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HTMLTerminal : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject _terminalUI;
    [SerializeField] private TMP_InputField _inputField;
    [SerializeField] private TMP_Text _outputText;
    [SerializeField] private TMP_Text _consoleText;
    [SerializeField] private Button _submitButton;
    [SerializeField] private Button _clearButton;

    [Header("Target")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private Sprite[] _availableSprites;
    [SerializeField] private AudioClip[] _soundClips;

    [Header("Behaviour")]
    [SerializeField, Min(1), Tooltip("Сколько строк держать в логе. Дальше старые вытесняются.")]
    private int _maxOutputLines = 100;
    [SerializeField, Min(0.01f), Tooltip("Максимальный масштаб для <scale=>.")]
    private float _maxScale = 25f;
    [SerializeField, Min(0), Tooltip("Сколько последних команд помнить для стрелок вверх/вниз. 0 — история выключена.")]
    private int _historyLimit = 20;

    public event Action<string> OnCommandExecuted;

    private const string WelcomeText =
        "Добро пожаловать в терминал HTML.\nВведите команду (<noparse><help></noparse> — список):";

    private readonly Dictionary<string, Sprite> _spritesByName = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, AudioClip> _soundsByName = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _outputLines = new List<string>();
    private readonly List<string> _history = new List<string>();

    private int _historyIndex;
    private Coroutine _focusRoutine;

    private Color _initialColor;
    private Vector3 _initialScale;
    private Quaternion _initialRotation;

    // Всё, что должно показаться как текст, а не как тег TMP, оборачиваем сюда.
    private static string Plain(string text) => "<noparse>" + text + "</noparse>";

    private void Awake()
    {
        if (_spriteRenderer != null)
        {
            _initialColor = _spriteRenderer.color;
            _initialScale = _spriteRenderer.transform.localScale;
            _initialRotation = _spriteRenderer.transform.rotation;
        }
        else
        {
            Debug.LogWarning("[HTMLTerminal] _spriteRenderer не назначен — команды над спрайтом работать не будут.", this);
        }

        BuildLookups();
    }

    private void OnEnable()
    {
        if (_submitButton != null) _submitButton.onClick.AddListener(HandleCommand);
        if (_clearButton != null) _clearButton.onClick.AddListener(ClearConsole);
        if (_inputField != null) _inputField.onSubmit.AddListener(HandleSubmit);

        if (_consoleText != null) _consoleText.text = "";
        if (_outputText != null && _outputLines.Count == 0) AppendOutput(WelcomeText);

        FocusInput();
    }

    private void OnDisable()
    {
        if (_submitButton != null) _submitButton.onClick.RemoveListener(HandleCommand);
        if (_clearButton != null) _clearButton.onClick.RemoveListener(ClearConsole);
        if (_inputField != null)
        {
            _inputField.onSubmit.RemoveListener(HandleSubmit);
            _inputField.DeactivateInputField();
        }

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        if (_focusRoutine != null)
        {
            StopCoroutine(_focusRoutine);
            _focusRoutine = null;
        }

        if (_consoleText != null) _consoleText.text = "";
    }

    private void Update()
    {
        if (_historyLimit <= 0 || _inputField == null || !_inputField.isFocused || _history.Count == 0) return;

        if (Input.GetKeyDown(KeyCode.UpArrow)) NavigateHistory(-1);
        else if (Input.GetKeyDown(KeyCode.DownArrow)) NavigateHistory(1);
    }

    // ---------- Публичный API ----------

    public void ToggleTerminal(bool state)
    {
        if (_terminalUI != null) _terminalUI.SetActive(state);
        else gameObject.SetActive(state);

        if (!state)
        {
            if (_inputField != null)
            {
                _inputField.text = "";
                _inputField.DeactivateInputField();
            }
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            return;
        }

        if (_inputField != null) _inputField.text = "";
        if (_outputLines.Count == 0) AppendOutput(WelcomeText);
        FocusInput();
    }

    public void HandleCommand()
    {
        if (_inputField == null) return;
        Execute(_inputField.text);
    }

    public void ClearConsole()
    {
        if (_consoleText != null) _consoleText.text = "";
    }

    // ---------- Выполнение ----------

    private void HandleSubmit(string value) => Execute(value);

    private void Execute(string rawInput)
    {
        string input = rawInput == null ? "" : rawInput.Trim();

        if (input.Length == 0)
        {
            DisplayToConsole("Вы ничего не ввели.");
            FocusInputImmediate();
            return;
        }

        PushHistory(input);

        string result = ParseCommand(input);

        AppendOutput(Plain("> " + input));
        if (!string.IsNullOrEmpty(result)) AppendOutput(result);

        DisplayToConsole(result);

        if (_inputField != null)
        {
            _inputField.text = "";
            FocusInputImmediate();
        }

        OnCommandExecuted?.Invoke(input);
    }

    private string ParseCommand(string input)
    {
        string lower = input.ToLowerInvariant();

        if (lower == "<help>") return GetHelp();
        if (lower == "<reset>") return ResetSprite();
        if (lower == "<clear>")
        {
            _outputLines.Clear();
            if (_outputText != null) _outputText.text = "";
            return "Лог очищен.";
        }

        // Содержимое прячем в noparse: жирный/курсив работают, а вложенные теги лог не ломают.
        if (TryGetPairedTag(input, "b", out string bold)) return $"<b>{Plain(bold)}</b>";
        if (TryGetPairedTag(input, "i", out string italic)) return $"<i>{Plain(italic)}</i>";

        if (lower.StartsWith("<color=")) return ApplyColor(input);

        if (TryGetParameter(input, "sprite", out string spriteName)) return ApplySprite(spriteName);
        if (TryGetParameter(input, "scale", out string scaleValue)) return ApplyScale(scaleValue);
        if (TryGetParameter(input, "opacity", out string opacityValue)) return ApplyOpacity(opacityValue);
        if (TryGetParameter(input, "rotate", out string rotateValue)) return ApplyRotation(rotateValue);
        if (TryGetParameter(input, "playsound", out string soundName)) return PlaySound(soundName);

        return "Неизвестная команда. Введите " + Plain("<help>") + " для списка команд.";
    }

    // ---------- Команды ----------

    private string ApplyColor(string input)
    {
        const string open = "<color=";
        const string close = "</color>";

        int openEnd = input.IndexOf('>');
        if (openEnd < 0 || !input.EndsWith(close, StringComparison.OrdinalIgnoreCase) ||
            input.Length < openEnd + 1 + close.Length)
        {
            return "Ошибка формата. Пример: " + Plain("<color=red>текст</color>");
        }

        string color = input.Substring(open.Length, openEnd - open.Length).Trim();
        if (color.Length == 0)
            return "Не указан цвет. Пример: " + Plain("<color=#FF0000>текст</color>");

        if (_spriteRenderer == null) return "Спрайт не назначен.";

        if (ColorUtility.TryParseHtmlString(color, out Color newColor))
        {
            _spriteRenderer.color = newColor;
            return $"Цвет спрайта изменён на {Plain(color)}.";
        }

        return $"Не удалось распознать цвет: {Plain(color)}.";
    }

    private string ApplySprite(string spriteName)
    {
        if (_spriteRenderer == null) return "Спрайт не назначен.";
        if (spriteName.Length == 0) return "Не указано имя спрайта.";

        if (_spritesByName.TryGetValue(spriteName, out Sprite sprite))
        {
            _spriteRenderer.sprite = sprite;
            return $"Спрайт изменён на {Plain(spriteName)}.";
        }

        return $"Спрайт {Plain("'" + spriteName + "'")} не найден.";
    }

    private string ApplyScale(string value)
    {
        if (_spriteRenderer == null) return "Спрайт не назначен.";

        if (!TryParseFloat(value, out float scale))
            return $"Некорректное значение масштаба: {Plain(value)}.";

        if (scale <= 0f || scale > _maxScale)
            return $"Масштаб должен быть больше 0 и не больше {_maxScale.ToString(CultureInfo.InvariantCulture)}.";

        _spriteRenderer.transform.localScale = new Vector3(scale, scale, 1f);
        return $"Масштаб спрайта изменён на {scale.ToString(CultureInfo.InvariantCulture)}.";
    }

    private string ApplyOpacity(string value)
    {
        if (_spriteRenderer == null) return "Спрайт не назначен.";

        if (!int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int opacity) ||
            opacity < 0 || opacity > 255)
        {
            return "Некорректная прозрачность. Введите целое число от 0 до 255.";
        }

        Color current = _spriteRenderer.color;
        _spriteRenderer.color = new Color(current.r, current.g, current.b, opacity / 255f);
        return $"Непрозрачность изменена на {opacity}.";
    }

    private string ApplyRotation(string value)
    {
        if (_spriteRenderer == null) return "Спрайт не назначен.";

        if (!TryParseFloat(value, out float angle))
            return $"Некорректный угол поворота: {Plain(value)}.";

        // Минус — чтобы положительный угол крутил по часовой, как написано в справке.
        _spriteRenderer.transform.Rotate(0f, 0f, -angle);
        return $"Спрайт повёрнут на {angle.ToString(CultureInfo.InvariantCulture)}° по часовой стрелке.";
    }

    private string PlaySound(string soundName)
    {
        if (_audioSource == null) return "Источник звука не назначен.";
        if (soundName.Length == 0) return "Не указано имя звука.";

        if (_soundsByName.TryGetValue(soundName, out AudioClip clip))
        {
            _audioSource.PlayOneShot(clip);
            return $"Воспроизводится звук: {Plain(soundName)}.";
        }

        return $"Звук {Plain("'" + soundName + "'")} не найден.";
    }

    private string ResetSprite()
    {
        if (_spriteRenderer == null) return "Спрайт не назначен.";

        _spriteRenderer.color = _initialColor;
        _spriteRenderer.transform.localScale = _initialScale;
        _spriteRenderer.transform.rotation = _initialRotation;
        return "Спрайт возвращён в исходное состояние.";
    }

    private string GetHelp()
    {
        string maxScale = _maxScale.ToString(CultureInfo.InvariantCulture);

        return "Доступные команды:\n" +
               // Plain("<color=...>текст</color>") + " - изменить цвет спрайта\n" +  // скрытая команда
               // Plain("<reset>") + " - сбросить спрайт\n" +                          // скрытая команда
               Plain("<sprite=имя>") + " - сменить спрайт\n" +
               Plain("<scale=число>") + $" - масштаб спрайта (0…{maxScale})\n" +
               Plain("<opacity=число>") + " - непрозрачность (0…255)\n" +
               Plain("<rotate=число>") + " - поворот по часовой стрелке в градусах\n" +
               Plain("<playsound=имя>") + " - проиграть звук\n" +
               Plain("<clear>") + " - очистить лог\n" +
               Plain("<help>") + " - этот список\n" +
               "Enter — выполнить, ↑/↓ — история команд.";
    }

    // ---------- Парсинг ----------

    private static bool TryGetPairedTag(string input, string tag, out string content)
    {
        string open = "<" + tag + ">";
        string close = "</" + tag + ">";
        content = null;

        if (input.Length < open.Length + close.Length) return false;
        if (!input.StartsWith(open, StringComparison.OrdinalIgnoreCase)) return false;
        if (!input.EndsWith(close, StringComparison.OrdinalIgnoreCase)) return false;

        content = input.Substring(open.Length, input.Length - open.Length - close.Length);
        return true;
    }

    private static bool TryGetParameter(string input, string name, out string value)
    {
        string open = "<" + name + "=";
        value = null;

        if (input.Length < open.Length + 1) return false;
        if (!input.StartsWith(open, StringComparison.OrdinalIgnoreCase)) return false;
        if (!input.EndsWith(">")) return false;

        value = input.Substring(open.Length, input.Length - open.Length - 1).Trim();
        return true;
    }

    private static bool TryParseFloat(string value, out float result)
    {
        string normalized = value.Trim().Replace(',', '.');
        return float.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out result)
               && !float.IsNaN(result) && !float.IsInfinity(result);
    }

    // ---------- Вывод, история, фокус ----------

    private void AppendOutput(string line)
    {
        _outputLines.Add(line);

        int overflow = _outputLines.Count - _maxOutputLines;
        if (overflow > 0) _outputLines.RemoveRange(0, overflow);

        if (_outputText != null) _outputText.text = string.Join("\n", _outputLines);
    }

    private void DisplayToConsole(string message)
    {
        if (_consoleText != null) _consoleText.text = message;
    }

    private void PushHistory(string input)
    {
        if (_historyLimit <= 0) return;

        if (_history.Count == 0 || _history[_history.Count - 1] != input)
            _history.Add(input);

        int overflow = _history.Count - _historyLimit;
        if (overflow > 0) _history.RemoveRange(0, overflow);

        _historyIndex = _history.Count;
    }

    private void NavigateHistory(int direction)
    {
        _historyIndex = Mathf.Clamp(_historyIndex + direction, 0, _history.Count);
        _inputField.text = _historyIndex == _history.Count ? "" : _history[_historyIndex];
        _inputField.caretPosition = _inputField.text.Length;
        _inputField.ForceLabelUpdate();
    }

    private void FocusInput()
    {
        if (_inputField == null) return;

        if (_focusRoutine != null) StopCoroutine(_focusRoutine);
        _focusRoutine = StartCoroutine(FocusNextFrame());
    }

    private IEnumerator FocusNextFrame()
    {
        yield return null; // в кадре включения UI фокус часто не встаёт

        if (_inputField != null)
        {
            _inputField.Select();
            _inputField.ActivateInputField();
        }

        _focusRoutine = null;
    }

    private void FocusInputImmediate()
    {
        if (_inputField == null) return;

        _inputField.caretPosition = 0;
        _inputField.ActivateInputField();
    }

    private void BuildLookups()
    {
        _spritesByName.Clear();
        if (_availableSprites != null)
        {
            foreach (Sprite sprite in _availableSprites)
            {
                if (sprite != null && !_spritesByName.ContainsKey(sprite.name))
                    _spritesByName.Add(sprite.name, sprite);
            }
        }

        _soundsByName.Clear();
        if (_soundClips != null)
        {
            foreach (AudioClip clip in _soundClips)
            {
                if (clip != null && !_soundsByName.ContainsKey(clip.name))
                    _soundsByName.Add(clip.name, clip);
            }
        }
    }
}