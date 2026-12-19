using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public class TerminalTrigger : MonoBehaviour
{
    [SerializeField] private GameObject _buttonPrompt;
    [SerializeField] private KeyCode _buttonInteractionOpen = KeyCode.Q;
    [SerializeField] private KeyCode _buttonInteractionClose = KeyCode.Escape;
    [SerializeField] private GameObject _pcObj;
    [SerializeField] private GameObject _terminalObj;
    [SerializeField] private PlayerMoveController _playerMoveController;
    [SerializeField] private Volume _terminalVolume;
    [SerializeField] private Camera _cameraPlayer;
    [SerializeField] private LayerMask _lightLayerMask;

    [Header("Open Transition (0 -> 1)")]
    [SerializeField] private float _openDuration = 1.0f;
    [SerializeField] private AnimationCurve _openCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField][Range(0f, 1f)] private float _openTargetWeight = 1f;

    [Header("Close Transition (1 -> 0)")]
    [SerializeField] private float _closeDuration = 0.7f;
    [SerializeField] private AnimationCurve _closeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField][Range(0f, 1f)] private float _closeTargetWeight = 0f;

    private bool _isPlayerInside;
    private Coroutine _transitionCoroutine;
    private int _defaultCullingMask;

    private bool IsTerminalOpen => _terminalObj != null && _terminalObj.activeSelf;

    private void Awake()
    {
        if (_cameraPlayer != null)
            _defaultCullingMask = _cameraPlayer.cullingMask;
    }

    private void Start()
    {
        if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);
        if (_terminalObj != null) _terminalObj.SetActive(false);
        if (_pcObj != null) _pcObj.SetActive(false);
        if (_playerMoveController != null) _playerMoveController.enabled = true;
        if (_terminalVolume != null) _terminalVolume.weight = _closeTargetWeight;
        if (_buttonPrompt != null) _buttonPrompt.SetActive(false);
    }

    private void Update()
    {
        // Терминал открыт — Q не читаем ВООБЩЕ, она уходит в ввод текста.
        if (IsTerminalOpen)
        {
            if (Input.GetKeyDown(_buttonInteractionClose))
                CloseTerminal();

            return;
        }

        // Watchdog: терминал выключил кто-то другой — дочищаем за ним,
        // иначе ПК остаётся висеть, а управление игроком отключено навсегда.
        if (_pcObj != null && _pcObj.activeSelf)
        {
            Debug.LogWarning("[TerminalTrigger] _terminalObj выключен извне. Другой скрипт закрывает терминал напрямую — дочищаю состояние.", this);
            CloseTerminal();
            return;
        }

        if (!_isPlayerInside) return;

        if (Input.GetKeyDown(_buttonInteractionOpen))
            OpenTerminal();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            _isPlayerInside = true;
            if (_buttonPrompt != null) _buttonPrompt.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            _isPlayerInside = false;
            if (_buttonPrompt != null) _buttonPrompt.SetActive(false);
            CloseTerminal();
        }
    }

    private void OpenTerminal()
    {
        if (_terminalObj == null)
        {
            Debug.LogWarning("[TerminalTrigger] Невозможно открыть: _terminalObj не назначен или уничтожен.", this);
            return;
        }

        if (_pcObj == null)
            Debug.LogWarning("[TerminalTrigger] _pcObj не назначен в инспекторе — ПК не будет включаться/выключаться.", this);

        if (_cameraPlayer != null)
            _cameraPlayer.cullingMask &= ~_lightLayerMask.value;

        _terminalObj.SetActive(true);
        if (_pcObj != null) _pcObj.SetActive(true);
        if (_playerMoveController != null) _playerMoveController.enabled = false;

        StartTransition(open: true);
    }

    public void CloseTerminal()
    {
        bool wasOpen = IsTerminalOpen;

        // Гасим оба объекта безусловно — что бы ни случилось, ПК не останется висеть.
        if (_terminalObj != null) _terminalObj.SetActive(false);
        if (_pcObj != null) _pcObj.SetActive(false);

        if (_cameraPlayer != null) _cameraPlayer.cullingMask = _defaultCullingMask;
        if (_playerMoveController != null) _playerMoveController.enabled = true;

        if (_terminalObj == null)
        {
            if (_transitionCoroutine != null)
            {
                StopCoroutine(_transitionCoroutine);
                _transitionCoroutine = null;
            }
            if (_terminalVolume != null) _terminalVolume.weight = _closeTargetWeight;
            return;
        }

        // Переход запускаем, только если есть что гасить.
        bool needFade = _terminalVolume != null &&
                        !Mathf.Approximately(_terminalVolume.weight, _closeTargetWeight);

        if (wasOpen || needFade)
            StartTransition(open: false);
    }

    // ------- Плавный переход ---------

    private void StartTransition(bool open)
    {
        if (_terminalVolume == null) return;

        if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);
        _transitionCoroutine = StartCoroutine(TransitionRoutine(open));
    }

    private IEnumerator TransitionRoutine(bool open)
    {
        float duration = open ? _openDuration : _closeDuration;
        AnimationCurve curve = open ? _openCurve : _closeCurve;
        float targetWeight = open ? _openTargetWeight : _closeTargetWeight;
        float startWeight = _terminalVolume.weight;

        if (duration <= 0f)
        {
            _terminalVolume.weight = targetWeight;
            _transitionCoroutine = null;
            yield break;
        }

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / duration;
            float curveT = curve.Evaluate(Mathf.Clamp01(t));
            _terminalVolume.weight = Mathf.Lerp(startWeight, targetWeight, curveT);
            yield return null;
        }

        _terminalVolume.weight = targetWeight;
        _transitionCoroutine = null;
    }
}