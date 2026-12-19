using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMoveController : MonoBehaviour
{
    [Header("Player Parameters")]
    [SerializeField] private float _moveSpeed = 5f;
    [SerializeField, Tooltip("Стартовая вертикальная скорость прыжка.")]
    private float _jumpForce = 10f;
    [SerializeField, Range(0f, 1f), Tooltip("Насколько гасить подъём, если отпустить Jump раньше (короткий прыжок).")]
    private float _jumpCutMultiplier = 0.45f;

    [Header("Acceleration")]
    [SerializeField, Tooltip("Выключи — будет мгновенная скорость, как в исходной версии.")]
    private bool _useAcceleration = true;
    [SerializeField, Tooltip("Юнитов/сек². Время разгона = moveSpeed / acceleration.")]
    private float _acceleration = 60f;
    [SerializeField, Tooltip("Юнитов/сек². Торможение, когда ввод отпущен.")]
    private float _deceleration = 80f;
    [SerializeField, Range(0f, 1f), Tooltip("Управляемость в воздухе: 1 — как на земле, 0 — нет контроля.")]
    private float _airControlMultiplier = 0.65f;

    [Header("Jump Assist")]
    [SerializeField, Tooltip("Сколько секунд после схода с края ещё можно прыгнуть.")]
    private float _coyoteTime = 0.1f;
    [SerializeField, Tooltip("За сколько секунд до приземления нажатие Jump запоминается.")]
    private float _jumpBufferTime = 0.1f;

    [Header("Ground Checker")]
    [SerializeField] private float _groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private Transform _groundCheck;

    [Header("Components Player")]
    [SerializeField] private Rigidbody2D _rigidbodyPlayer;
    [SerializeField] private PlayerAnimationController _animationController;
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField, Tooltip("Куда смотрит спрайт без flipX. У тебя было flipX = moveInput > 0, значит влево — галочку не ставь.")]
    private bool _spriteFacesRight = false;

    public bool IsGrounded => _isGrounded;

    private bool _isGrounded;
    private float _moveInput;
    private float _moveVelocityX;
    private float _coyoteTimer;
    private float _jumpBufferTimer;
    private bool _jumpRequested;
    private bool _jumpInProgress;

    private void Awake()
    {
        if (_rigidbodyPlayer == null) _rigidbodyPlayer = GetComponent<Rigidbody2D>();
        if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
        if (_animationController == null) _animationController = GetComponent<PlayerAnimationController>();

        if (_groundCheck == null)
        {
            _groundCheck = transform;
            Debug.LogWarning($"[{nameof(PlayerMoveController)}] Не назначен Ground Check — использую центр объекта.", this);
        }
    }

    private void Reset()
    {
        _rigidbodyPlayer = GetComponent<Rigidbody2D>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _animationController = GetComponent<PlayerAnimationController>();
    }

    private void OnEnable()
    {
        // Чистый старт: никакого накопленного ввода и буфера прыжка.
        _moveInput = 0f;
        _moveVelocityX = 0f;
        _jumpRequested = false;
        _jumpBufferTimer = 0f;
    }

    private void OnDisable()
    {
        _moveInput = 0f;
        _moveVelocityX = 0f;
        _jumpRequested = false;
        _jumpBufferTimer = 0f;

        // Выключение скрипта не останавливает Rigidbody — гасим скорость сами.
        if (_rigidbodyPlayer != null)
        {
            Vector2 velocity = GetLinearVelocity();
            SetLinearVelocity(new Vector2(0f, velocity.y));
        }

        // Update больше не вызовется — ставим Idle вручную, иначе анимация залипнет в Walk.
        if (_animationController != null)
            _animationController.ForceIdle();
    }

    private void Update()
    {
        ReadInput();
        UpdateFacing();

        if (_animationController != null)
            _animationController.UpdateAnimationState(_moveInput, _isGrounded, GetLinearVelocity().y);
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        UpdateGroundedState();

        float targetSpeed = _moveInput * _moveSpeed;
        _moveVelocityX = UpdateMoveVelocity(_moveVelocityX, targetSpeed, dt);

        Vector2 velocity = GetLinearVelocity();
        velocity.x = _moveVelocityX;

        TryJump(ref velocity);
        SetLinearVelocity(velocity);

        // Тикаем после проверки прыжка, чтобы нажатие с buffer = 0 успело сработать.
        _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);
        if (_jumpBufferTimer <= 0f)
            _jumpRequested = false;
    }

    private float UpdateMoveVelocity(float current, float target, float dt)
    {
        if (!_useAcceleration)
            return target;

        float rate;
        if (Mathf.Abs(target) > 0.001f)
        {
            // Разворот через ноль тормозим сильнее — иначе управление ощущается ватным.
            bool reversing = Mathf.Abs(current) > 0.001f && Mathf.Sign(target) != Mathf.Sign(current);
            rate = reversing ? _acceleration + _deceleration : _acceleration;
        }
        else
        {
            rate = _deceleration;
        }

        if (!_isGrounded)
            rate *= _airControlMultiplier;

        return Mathf.MoveTowards(current, target, rate * dt);
    }

    private void ReadInput()
    {
        _moveInput = Input.GetAxisRaw("Horizontal");

        if (Input.GetButtonDown("Jump"))
        {
            _jumpRequested = true;
            _jumpBufferTimer = _jumpBufferTime;
        }

        // Отпустили кнопку на подъёме — режем высоту прыжка.
        if (Input.GetButtonUp("Jump"))
        {
            Vector2 velocity = GetLinearVelocity();
            if (velocity.y > 0f)
            {
                velocity.y *= _jumpCutMultiplier;
                SetLinearVelocity(velocity);
            }
        }
    }

    private void UpdateGroundedState()
    {
        Vector2 velocity = GetLinearVelocity();
        bool hasGround = Physics2D.OverlapCircle(_groundCheck.position, _groundCheckRadius, _groundLayer) != null;

        // В начале прыжка ноги ещё достают до земли — опорой это не считаем (фикс двойного прыжка).
        if (_jumpInProgress && velocity.y > 0f)
            hasGround = false;

        _isGrounded = hasGround;

        if (_isGrounded)
        {
            _coyoteTimer = _coyoteTime;
            if (velocity.y <= 0.01f)
                _jumpInProgress = false;
        }
        else
        {
            _coyoteTimer = Mathf.Max(0f, _coyoteTimer - Time.fixedDeltaTime);
        }
    }

    private void TryJump(ref Vector2 velocity)
    {
        if (!_jumpRequested) return;
        if (!_isGrounded && _coyoteTimer <= 0f) return;

        velocity.y = _jumpForce;
        _jumpRequested = false;
        _jumpBufferTimer = 0f;
        _coyoteTimer = 0f; // coyote нельзя переиспользовать в том же прыжке
        _jumpInProgress = true;
    }

    private void UpdateFacing()
    {
        if (_spriteRenderer == null || Mathf.Approximately(_moveInput, 0f)) return;

        bool facingRight = _moveInput > 0f;
        _spriteRenderer.flipX = facingRight != _spriteFacesRight;
    }

    private Vector2 GetLinearVelocity()
    {
        return _rigidbodyPlayer.linearVelocity;
    }

    private void SetLinearVelocity(Vector2 velocity)
    {
        _rigidbodyPlayer.linearVelocity = velocity;
    }

    private void OnDrawGizmosSelected()
    {
        if (_groundCheck == null) return;

        Gizmos.color = _isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(_groundCheck.position, _groundCheckRadius);
    }
}