using UnityEngine;

public class PlayerAnimationController : MonoBehaviour
{
    [SerializeField] private Animator _animatorPlayer;
    [SerializeField] private float _idleDelay = 0.05f;

    private bool _isMoving = false;
    private float _idleTimer = 0f;
    private bool _wasJumping = false;

    public void UpdateAnimationState(float moveInput, bool isGrounded, float verticalVelocity)
    {
        bool isWalking = Mathf.Abs(moveInput) > 0.1f;

        if (!isGrounded)
        {
            _animatorPlayer.SetBool("isJumping", true);
            _animatorPlayer.SetBool("isWalking", false);
            _animatorPlayer.SetBool("isIdle", false);
            _wasJumping = true;
            return;
        }
        else
        {
            _animatorPlayer.SetBool("isJumping", false);

            if (_wasJumping)
            {
                _wasJumping = false;
                _animatorPlayer.SetBool("isWalking", false);
                _animatorPlayer.SetBool("isIdle", true);
                return;
            }
        }

        if (isWalking && isGrounded)
        {
            _isMoving = true;
            _idleTimer = 0f;
            _animatorPlayer.SetBool("isWalking", true);
            _animatorPlayer.SetBool("isIdle", false);
        }
        else
        {
            if (_isMoving)
            {
                _idleTimer += Time.deltaTime;

                if (_idleTimer >= _idleDelay && isGrounded)
                {
                    _isMoving = false;
                    _animatorPlayer.SetBool("isWalking", false);
                    _animatorPlayer.SetBool("isIdle", true);
                }
            }
        }
    }
}
