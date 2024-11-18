using UnityEngine;

public class PlayerMoveController : MonoBehaviour
{
    [Header("Player Parameters")]
    [SerializeField] private float _moveSpeed = 5f;
    [SerializeField] private float _jumpForce = 10f;

    [Header("Ground Checker")]
    [SerializeField] private float _groundCheckRadius;
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private Transform _groundCheck;

    [Header("Components Player")]
    [SerializeField] private Rigidbody2D _rigidbodyPlayer;
    [SerializeField] private PlayerAnimationController _animationController;
    [SerializeField] private SpriteRenderer _spriteRenderer;

    private bool isGrounded;
    private float moveInput;

    void Update()
    {
        moveInput = Input.GetAxisRaw("Horizontal");
        isGrounded = Physics2D.OverlapCircle(_groundCheck.position, _groundCheckRadius, _groundLayer);

        if (moveInput != 0)
        {
            _spriteRenderer.flipX = moveInput > 0;
        }

        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            SetLinearVelocity(new Vector2(GetLinearVelocity().x, _jumpForce));
        }

        _animationController.UpdateAnimationState(moveInput, isGrounded, GetLinearVelocity().y);
    }

    void FixedUpdate()
    {
        SetLinearVelocity(new Vector2(moveInput * _moveSpeed, GetLinearVelocity().y));
    }

    private Vector2 GetLinearVelocity()
    {
        return _rigidbodyPlayer.linearVelocity;
    }

    private void SetLinearVelocity(Vector2 velocity)
    {
        _rigidbodyPlayer.linearVelocity = velocity;
    }
}
