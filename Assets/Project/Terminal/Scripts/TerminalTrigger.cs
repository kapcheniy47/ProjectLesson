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
    [Tooltip("Длительность плавного появления терминала, сек")]
    [SerializeField] private float _openDuration = 1.0f;
    [Tooltip("Кривая плавности при открытии")]
    [SerializeField] private AnimationCurve _openCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Tooltip("Целевой weight терминала в открытом состоянии")]
    [SerializeField][Range(0f, 1f)] private float _openTargetWeight = 1f;

    [Header("Close Transition (1 -> 0)")]
    [Tooltip("Длительность плавного исчезновения терминала, сек")]
    [SerializeField] private float _closeDuration = 0.7f;
    [Tooltip("Кривая плавности при закрытии")]
    [SerializeField] private AnimationCurve _closeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Tooltip("Целевой weight терминала в закрытом состоянии")]
    [SerializeField][Range(0f, 1f)] private float _closeTargetWeight = 0f;

    private bool _isPlayerInside = false;
    private Coroutine _transitionCoroutine;
    private int _defaultCullingMask;

    private void Awake()
    {
        if (_cameraPlayer != null)
            _defaultCullingMask = _cameraPlayer.cullingMask;
    }

    private void Start()
    {
        if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);
        _terminalObj.SetActive(false);
        _pcObj.SetActive(false);
        _playerMoveController.enabled = true;
        _terminalVolume.weight = _closeTargetWeight;

        _buttonPrompt.SetActive(false);
    }

    private void Update()
    {
        if (!_isPlayerInside) return;

        if (Input.GetKeyDown(_buttonInteractionOpen))
        {
            if (!_terminalObj.activeSelf)
                OpenTerminal();
            else
                CloseTerminal();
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
        if (_cameraPlayer != null)
            _cameraPlayer.cullingMask &= ~_lightLayerMask.value;

        _terminalObj.SetActive(true);
        _pcObj.SetActive(true);
        _playerMoveController.enabled = false;
        StartTransition(open: true);
    }

    public void CloseTerminal()
    {
        if (_cameraPlayer != null)
            _cameraPlayer.cullingMask = _defaultCullingMask;

        _terminalObj.SetActive(false);
        _pcObj.SetActive(false);
        _playerMoveController.enabled = true;
        StartTransition(open: false);
    }

    // ------- Плавный переход ---------

    private void StartTransition(bool open)
    {
        if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);
        _transitionCoroutine = StartCoroutine(TransitionRoutine(open));
    }

    private IEnumerator TransitionRoutine(bool open)
    {
        float duration = open ? _openDuration : _closeDuration;
        AnimationCurve curve = open ? _openCurve : _closeCurve;
        float targetWeight = open ? _openTargetWeight : _closeTargetWeight;

        float startWeight = _terminalVolume.weight;

        // Если длительность <= 0 — ставим сразу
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