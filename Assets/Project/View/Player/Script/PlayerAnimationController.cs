using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public class PlayerAnimationController : MonoBehaviour
{
    // Хеши считаются один раз, а не при каждом SetBool.
    private static readonly int IdleHash = Animator.StringToHash("isIdle");
    private static readonly int WalkingHash = Animator.StringToHash("isWalking");
    private static readonly int JumpingHash = Animator.StringToHash("isJumping");

    [SerializeField] private Animator _animatorPlayer;
    [SerializeField, Tooltip("Задержка перед Idle, чтобы анимация не мигала при смене направления.")]
    private float _idleDelay = 0.05f;
    [SerializeField] private float _walkThreshold = 0.1f;

    private bool _isMoving;
    private float _idleTimer;
    private bool _wasInAir;

    // Кэш последних значений — пишем в Animator только при реальной смене состояния.
    private bool _idleValue;
    private bool _walkingValue;
    private bool _jumpingValue;
    private bool _initialized;

    private void Awake()
    {
        if (_animatorPlayer == null) _animatorPlayer = GetComponent<Animator>();
        ApplyState(idle: true, walking: false, jumping: false);
    }

    private void Reset() => _animatorPlayer = GetComponent<Animator>();

    /// <summary>Вызывать из Update — внутри используется Time.deltaTime.</summary>
    /// <param name="verticalVelocity">Задел под Fall/Blend Tree, сейчас не используется.</param>
    public void UpdateAnimationState(float moveInput, bool isGrounded, float verticalVelocity)
    {
        if (_animatorPlayer == null) return;

        bool isWalking = Mathf.Abs(moveInput) > _walkThreshold;

        if (!isGrounded)
        {
            _wasInAir = true;
            _isMoving = false; // сбрасываем «инерцию» бега и таймер
            _idleTimer = 0f;
            ApplyState(idle: false, walking: false, jumping: true);
            return;
        }

        if (_wasInAir)
        {
            _wasInAir = false;
            _idleTimer = 0f;
            _isMoving = isWalking; // приземлились с зажатой кнопкой — сразу Walk, без кадра Idle
        }

        if (isWalking)
        {
            _isMoving = true;
            _idleTimer = 0f;
            ApplyState(idle: false, walking: true, jumping: false);
            return;
        }

        if (_isMoving)
        {
            _idleTimer += Time.deltaTime;
            if (_idleTimer < _idleDelay)
            {
                ApplyState(idle: false, walking: true, jumping: false);
                return;
            }

            _isMoving = false;
            _idleTimer = 0f;
        }

        ApplyState(idle: true, walking: false, jumping: false);
    }

    /// <summary>Принудительный Idle + сброс состояния. Вызывается, когда управление отключено.</summary>
    public void ForceIdle()
    {
        _isMoving = false;
        _idleTimer = 0f;
        _wasInAir = false;

        ApplyState(idle: true, walking: false, jumping: false);
    }

    private void ApplyState(bool idle, bool walking, bool jumping)
    {
        if (_animatorPlayer == null) return;

        if (_initialized && _idleValue == idle && _walkingValue == walking && _jumpingValue == jumping)
            return;

        _idleValue = idle;
        _walkingValue = walking;
        _jumpingValue = jumping;
        _initialized = true;

        _animatorPlayer.SetBool(IdleHash, idle);
        _animatorPlayer.SetBool(WalkingHash, walking);
        _animatorPlayer.SetBool(JumpingHash, jumping);
    }
}