using System.Text;
using UnityEngine;

namespace Eyelone.LegacyMovement
{
    public class LegacyPlayerController : MonoBehaviour
    {
        [Header("Component References")]
        [SerializeField] private LegacyCharacterMovement characterMovement;
        [SerializeField] private LegacyCameraController cameraController;
        [SerializeField] private Animator animator;

        [Header("Profile")]
        [SerializeField] private MovementProfile movementProfile;

        private bool modoCorrerAtivo;
        private Vector2 moveInput;
        private bool wantsToJump;
        private bool wantsToDash;
        private bool estaMovendo;
        private bool estaCorrendo;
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

            ProcessInputs();
            UpdateState();
            UpdateMovement();
            UpdateCamera();
            UpdateAnimations();
            ProcessActions();
        }

        private void ProcessInputs()
        {
            moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            wantsToJump = Input.GetKeyDown(KeyCode.Space);
            wantsToDash = Input.GetKeyDown(KeyCode.LeftShift);

            if (Input.GetKeyDown(KeyCode.LeftControl))
            {
                modoCorrerAtivo = !modoCorrerAtivo;
            }
        }

        private void UpdateState()
        {
            estaMovendo = moveInput.sqrMagnitude > 0.01f;
            estaCorrendo = modoCorrerAtivo && estaMovendo;
        }

        private void UpdateMovement()
        {
            characterMovement.SetSprinting(estaCorrendo);
            characterMovement.SetInput(new LegacyCharacterMovementInput
            {
                MoveInput = moveInput,
                RawMoveInput = moveInput,
                LookRotation = cameraController.LookRotation,
                WantsToJump = wantsToJump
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
            bool estaNoChao = characterMovement.Motor.GroundingStatus.IsStableOnGround;
            float velocidade = estaCorrendo ? 1f : (estaMovendo ? 0.5f : 0f);

            animator.SetBool("EstaNoChao", estaNoChao);
            animator.SetBool("Mover", estaMovendo);
            animator.SetBool("Correr", estaCorrendo);
            animator.SetFloat("Velocidade", velocidade);

            if (wantsToJump && estaNoChao)
            {
                animator.SetTrigger("Saltar");
            }
        }

        private void ProcessActions()
        {
            if (wantsToDash)
            {
                characterMovement.TryStartDash(out _);
            }
        }

        private bool ValidateRequiredReferences(bool logErrors)
        {
            bool ok = true;

            if (characterMovement == null)
            {
                ok = false;
                if (logErrors) Debug.LogError("LegacyPlayerController missing LegacyCharacterMovement reference.", this);
            }

            if (cameraController == null)
            {
                ok = false;
                if (logErrors) Debug.LogError("LegacyPlayerController missing LegacyCameraController reference.", this);
            }

            if (animator == null)
            {
                ok = false;
                if (logErrors) Debug.LogError("LegacyPlayerController missing Animator reference.", this);
            }

            return ok;
        }

        [ContextMenu("Audit Legacy Tuning")]
        private void AuditTuning()
        {
            StringBuilder sb = new StringBuilder(512);
            sb.AppendLine("=== LEGACY TUNING AUDIT ===");
            sb.AppendLine($"Player: {name}");
            sb.AppendLine($"Grounded: {characterMovement.Motor.GroundingStatus.IsStableOnGround}");
            sb.AppendLine($"IsDashing: {characterMovement.IsDashing}");
            sb.AppendLine($"CanDash: {characterMovement.CanDash}");
            sb.AppendLine($"DashFail: {characterMovement.LastDashFailureReason}");
            Debug.Log(sb.ToString(), this);
        }
    }
}
