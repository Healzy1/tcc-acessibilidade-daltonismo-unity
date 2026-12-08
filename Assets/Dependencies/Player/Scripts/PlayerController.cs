using System.Text;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Component References")]
    [SerializeField] private CharacterMovement characterMovement;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private Animator animator;

    [Header("Profile")]
    [SerializeField] private MovementProfile movementProfile;

    private Vector2 moveInput;
    private bool jumpPressed;
    private bool jumpReleased;
    private bool dashPressed;
    private bool slidePressed;
    private bool hasValidSetup;

    private MovementProfile ActiveProfile => movementProfile != null ? movementProfile : (characterMovement != null ? characterMovement.MovementProfile : null);

    private void Awake()
    {
        hasValidSetup = ValidateRequiredReferences(logErrors: true);
        if (!hasValidSetup)
        {
            enabled = false;
            return;
        }

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void OnValidate()
    {
        ValidateRequiredReferences(logErrors: false);
    }

    private void Update()
    {
        if (!hasValidSetup)
        {
            return;
        }

        ReadInput();
        UpdateMovementIntent();
        UpdateCamera();
        UpdateAnimations();
    }

    private void ReadInput()
    {
        moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        jumpPressed = Input.GetKeyDown(KeyCode.Space);
        jumpReleased = Input.GetKeyUp(KeyCode.Space);
        dashPressed = Input.GetKeyDown(KeyCode.LeftShift);
        slidePressed = Input.GetKeyDown(KeyCode.LeftControl);
    }

    private void UpdateMovementIntent()
    {
        characterMovement.SetInput(new CharacterMovementInput
        {
            MoveInput = moveInput,
            RawMoveInput = moveInput,
            LookRotation = cameraController.LookRotation,
            JumpPressed = jumpPressed,
            JumpReleased = jumpReleased,
            DashPressed = dashPressed,
            SlidePressed = slidePressed,
            AttackPressed = false
        });
    }

    private void UpdateCamera()
    {
        float lookX = -Input.GetAxisRaw("Mouse Y");
        float lookY = Input.GetAxisRaw("Mouse X");
        cameraController.IncrementLookRotation(new Vector2(lookX, lookY), Time.deltaTime);
    }

    private void UpdateAnimations()
    {
        bool grounded = characterMovement.Motor.GroundingStatus.IsStableOnGround;
        float planarSpeed = characterMovement.PlanarVelocity.magnitude;
        bool moving = moveInput.sqrMagnitude > 0.01f;
        bool combatLocomotion = characterMovement.IsInCombatLocomotion;
        bool running = moving && !combatLocomotion;
        float normalizedSpeed = Mathf.Clamp01(planarSpeed / Mathf.Max(0.01f, characterMovement.EffectiveGroundSpeedValue));

        animator.SetBool("EstaNoChao", grounded);
        animator.SetBool("Mover", moving);
        animator.SetBool("Correr", running);
        animator.SetFloat("Velocidade", running ? Mathf.Max(0.5f, normalizedSpeed) : normalizedSpeed * 0.6f);
        animator.SetFloat("AereoVelocidade", characterMovement.VerticalVelocity);

        animator.SetInteger("LocomotionState", (int)characterMovement.CurrentLocomotionState);
        animator.SetBool("IsInCombatLocomotion", combatLocomotion);
        animator.SetFloat("VerticalSpeed", characterMovement.VerticalVelocity);
        animator.SetBool("HasBufferedJump", characterMovement.HasBufferedJump);
        animator.SetBool("WallContact", characterMovement.HasWallContact);
        animator.SetBool("LedgeHang", characterMovement.CurrentLocomotionState == LocomotionState.LedgeHang);

        if (jumpPressed && grounded)
        {
            animator.SetTrigger("Saltar");
        }
    }

    private bool ValidateRequiredReferences(bool logErrors)
    {
        bool ok = true;

        if (characterMovement == null)
        {
            ok = false;
            if (logErrors) Debug.LogError("PlayerController missing CharacterMovement reference.", this);
        }

        if (cameraController == null)
        {
            ok = false;
            if (logErrors) Debug.LogError("PlayerController missing CameraController reference.", this);
        }

        if (animator == null)
        {
            ok = false;
            if (logErrors) Debug.LogError("PlayerController missing Animator reference.", this);
        }

        return ok;
    }

    [ContextMenu("Audit Tuning")]
    private void AuditTuning()
    {
        StringBuilder sb = new StringBuilder(512);
        MovementProfile profile = ActiveProfile;

        sb.AppendLine("=== TUNING AUDIT ===");
        sb.AppendLine($"Player: {name}");
        sb.AppendLine($"Profile ativo: {(profile != null ? profile.name : "<none>")}");
        sb.AppendLine($"LocomotionState: {characterMovement.CurrentLocomotionState}");
        sb.AppendLine($"CombatLocomotion: {characterMovement.IsInCombatLocomotion}");
        sb.AppendLine($"CanDash: {characterMovement.CanDash}  DashFail: {characterMovement.LastDashFailureReason}");
        sb.AppendLine($"CanVault: {characterMovement.CanVault}  CanLedgeGrab: {characterMovement.CanLedgeGrab}  CanWallJumpNow: {characterMovement.CanWallJumpNow}");
        sb.AppendLine($"PlanarSpeed: {characterMovement.PlanarVelocity.magnitude:F2}  Vertical: {characterMovement.VerticalVelocity:F2}");
        Debug.Log(sb.ToString(), this);
    }
}
