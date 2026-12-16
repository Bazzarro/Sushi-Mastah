using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float turnSpeed = 720f;
    [SerializeField] private float gravity = -20f;

    private CharacterController controller;
    private Animator animator;
    private float verticalVelocity;

    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        // 1. Read both axes together so horizontal, vertical, and diagonal all register
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        Vector3 moveDir = new Vector3(horizontal, 0f, vertical).normalized;

        // 2. Keep the player grounded so slope and step collisions stay accurate
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
        verticalVelocity += gravity * Time.deltaTime;

        // 3. Move through CharacterController so walls and solid props block the player
        Vector3 velocity = (moveDir * moveSpeed) + (Vector3.up * verticalVelocity);
        controller.Move(velocity * Time.deltaTime);

        // 4. Rotate smoothly toward the movement direction
        if (moveDir.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                turnSpeed * Time.deltaTime
            );
        }

        // 5. Trigger animation for any direction (horizontal, vertical, or diagonal)
        bool isMoving = moveDir.sqrMagnitude > 0.01f;
        if (animator != null)
        {
            animator.SetBool(IsMovingHash, isMoving);
        }

        AudioManager.Instance?.UpdateFootsteps(isMoving);

        
    }
}
