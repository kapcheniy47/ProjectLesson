using UnityEngine;

public class PlayerAnimationController : MonoBehaviour
{
    [SerializeField] private Animator _animatorPlayer;
    [SerializeField] private float _idleDelay = 0.1f;

    private bool _isMoving = false;
    private float _idleTimer = 0f;

    public void UpdateAnimationState(float moveInput, bool isGrounded, float verticalVelocity)
    {
        bool isWalking = Mathf.Abs(moveInput) > 0.1f;

        if (isWalking)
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

        if (!isGrounded)
        {
            _animatorPlayer.SetBool("isJumping", verticalVelocity > 0);
        }
        else
        {
            _animatorPlayer.SetBool("isJumping", false);
        }
    }
}
