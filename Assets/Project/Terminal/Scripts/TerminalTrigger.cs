using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class TerminalTrigger : MonoBehaviour
{
    [SerializeField] private GameObject _buttonPrompt;
    [SerializeField] private KeyCode _buttonInteractionOpen = KeyCode.Q;
    [SerializeField] private KeyCode _buttonInteractionClose = KeyCode.Escape;
    [SerializeField, Tooltip("Может быть общим для всех триггеров.")]
    private GameObject _pcObj;
    [SerializeField, Tooltip("У каждого триггера свой.")]
    private GameObject _terminalObj;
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

    // Какой триггер сейчас держит открытый терминал. Остальные в это время молчат.
    private static TerminalTrigger _activeTrigger;
    private static readonly List<TerminalTrigger> _instances = new List<TerminalTrigger>();

    private bool _isPlayerInside;
    private Coroutine _transitionCoroutine;
    private int _defaultCullingMask;

    private bool IsTerminalOpen => _terminalObj != null && _terminalObj.activeSelf;
    private bool IsActive => _activeTrigger == this;

    private void Awake()
    {
        if (_cameraPlayer != null)
            _defaultCullingMask = _cameraPlayer.cullingMask;

        // _pcObj общим быть может, а вот терминалы обязаны быть разными.
        foreach (TerminalTrigger other in _instances)
        {
            if (_terminalObj != null && _terminalObj == other._terminalObj)
                Debug.LogWarning($"[TerminalTrigger] '{gameObject.name}' и '{other.gameObject.name}' ссылаются на один _terminalObj ({_terminalObj.name}). У каждого триггера должен быть свой терминал.", this);
        }

        _instances.Add(this);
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

    private void OnDisable()
    {
        if (_transitionCoroutine != null)
        {
            StopCoroutine(_transitionCoroutine);
            _transitionCoroutine = null;
        }

        if (!IsActive) return;

        // Наш объект выключили с открытым терминалом — убираем всё сами, без корутин.
        _activeTrigger = null;

        if (_terminalObj != null) _terminalObj.SetActive(false);
        if (_pcObj != null) _pcObj.SetActive(false);
        if (_terminalVolume != null) _terminalVolume.weight = _closeTargetWeight;

        RestoreWorld();
    }

    private void OnDestroy()
    {
        _instances.Remove(this);

        if (!IsActive) return;

        _activeTrigger = null;
        RestoreWorld();
    }

    private void Update()
    {
        // Открыт чужой терминал — не трогаем ни ПК, ни камеру, ни игрока.
        if (_activeTrigger != null && !IsActive) return;

        if (IsActive)
        {
            // Самолечение только для СВОЕГО терминала.
            if (_terminalObj != null && !_terminalObj.activeSelf)
            {
                CloseTerminal();
                return;
            }

            if (Input.GetKeyDown(_buttonInteractionClose))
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

            // Закрываем, только если терминал открыл именно этот триггер.
            if (IsActive) CloseTerminal();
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
            Debug.LogWarning("[TerminalTrigger] _pcObj не назначен в инспекторе.", this);

        // Если каким-то образом открыт другой терминал — сначала закрываем его.
        if (_activeTrigger != null && _activeTrigger != this)
            _activeTrigger.CloseTerminal();

        _activeTrigger = this;

        if (_cameraPlayer != null)
            _cameraPlayer.cullingMask &= ~_lightLayerMask.value;

        _terminalObj.SetActive(true);
        if (_pcObj != null) _pcObj.SetActive(true);

        if (_playerMoveController != null)
            _playerMoveController.enabled = false;
        else
            Debug.LogWarning("[TerminalTrigger] _playerMoveController не назначен — игрок сможет двигаться при открытом терминале.", this);

        StartTransition(open: true);
    }

    public void CloseTerminal()
    {
        bool wasActive = IsActive;

        // Наш терминал не открыт — чужой ПК и чужой мир не трогаем.
        if (!wasActive && !IsTerminalOpen) return;

        if (_terminalObj != null) _terminalObj.SetActive(false);

        // Общий ПК гасит только тот, кто его включал.
        if (wasActive && _pcObj != null) _pcObj.SetActive(false);

        if (wasActive)
        {
            _activeTrigger = null;
            RestoreWorld();
        }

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

        bool needFade = wasActive && _terminalVolume != null &&
                        !Mathf.Approximately(_terminalVolume.weight, _closeTargetWeight);

        if (wasActive || needFade)
            StartTransition(open: false);
    }

    private void RestoreWorld()
    {
        if (_cameraPlayer != null)
            _cameraPlayer.cullingMask = _defaultCullingMask;

        if (_playerMoveController != null)
            _playerMoveController.enabled = true;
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