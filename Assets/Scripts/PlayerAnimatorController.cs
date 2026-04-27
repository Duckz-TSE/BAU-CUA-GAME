using UnityEngine;

public class PlayerAnimatorController : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private CharacterController characterController;

    // Animator parameter hashes (faster than strings)
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int IsCrouchingHash = Animator.StringToHash("IsCrouching");
    private static readonly int IsJumpingHash = Animator.StringToHash("IsJumping");
    void Update()
    {
        if (animator == null || characterController == null) return;

        // Force idle when seated at table or bar
        if (playerController != null && (playerController.IsLockedToTable() || playerController.IsLockedToBar() || playerController.IsLockedToShelf()))
        {
            animator.SetFloat(SpeedHash, 0f);
            animator.SetBool(IsGroundedHash, true);
            animator.SetBool(IsCrouchingHash, false);
            animator.SetBool(IsJumpingHash, false);
            return;
        }

        bool grounded = characterController.isGrounded;

        Vector3 horizontalVel = characterController.velocity;
        horizontalVel.y = 0;
        float speed = horizontalVel.magnitude;

        bool isJumping = !grounded && characterController.velocity.y > 0.5f;

        animator.SetFloat(SpeedHash, speed);
        animator.SetBool(IsGroundedHash, grounded);
        animator.SetBool(IsCrouchingHash, playerController.IsCrouching());
        animator.SetBool(IsJumpingHash, isJumping);
    }
}
