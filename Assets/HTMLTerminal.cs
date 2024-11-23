using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HTMLTerminal : MonoBehaviour
{
    [SerializeField] private GameObject _terminalUI;
    [SerializeField] private TMP_InputField _inputField;
    [SerializeField] private TMP_Text _outputText;
    [SerializeField] private SpriteRenderer _spriteRenderer; // Ссылка на SpriteRenderer
    [SerializeField] private Sprite[] _availableSprites;     // Доступные спрайты

    private void Start()
    {
        _terminalUI.SetActive(false);
        _inputField.onEndEdit.AddListener(HandleHTMLInput);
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
            _inputField.text = "";
            _outputText.text = "Welcome to the HTML-like terminal.\nEnter a command:";
            _inputField.ActivateInputField();
        }
    }

    // Обработка HTML-подобного ввода
    private void HandleHTMLInput(string input)
    {
        string output = ParseHTML(input);
        _outputText.text += "\n> " + input;
        _outputText.text += "\n" + output;

        _inputField.text = "";
        _inputField.ActivateInputField();
    }

    // Парсер для простых HTML-подобных тегов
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

            // Изменение цвета спрайта
            if (ColorUtility.TryParseHtmlString(color, out Color newColor))
            {
                _spriteRenderer.color = newColor;
            }
            return $"<color={color}>{content}</color>";
        }
        else if (input.StartsWith("<sprite=") && input.EndsWith(">"))
        {
            // Изменение изображения спрайта
            string spriteName = input.Substring(8, input.Length - 9);
            Sprite newSprite = FindSpriteByName(spriteName);
            if (newSprite != null)
            {
                _spriteRenderer.sprite = newSprite;
                return $"Sprite changed to {spriteName}.";
            }
            return $"Sprite '{spriteName}' not found.";
        }
        else if (input.StartsWith("<scale=") && input.EndsWith(">"))
        {
            // Изменение размера спрайта
            string scaleValue = input.Substring(7, input.Length - 8);
            if (float.TryParse(scaleValue, out float newScale))
            {
                _spriteRenderer.transform.localScale = new Vector3(newScale, newScale, 1);
                return $"Scale changed to {newScale}.";
            }
            return $"Invalid scale value: {scaleValue}.";
        }
        else
        {
            return "Unknown command or invalid HTML-like syntax.";
        }
    }

    // Метод поиска спрайта по имени
    private Sprite FindSpriteByName(string name)
    {
        foreach (Sprite sprite in _availableSprites)
        {
            if (sprite.name == name)
                return sprite;
        }
        return null;
    }
}
