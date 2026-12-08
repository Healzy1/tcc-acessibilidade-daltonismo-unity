using KinematicCharacterController;
using UnityEngine;

public enum DashStartFailureReason
{
    None,
    MissingMotor,
    DashDisabled,
    AlreadyDashing,
    Cooldown,
    NoAirDashes,
    InvalidDirection,
    BlockedByObstacle
}

public enum LocomotionState
{
    TraversalGrounded,
    TraversalAirborne,
    Dash,
    WallSlide,
    WallJump,
    LedgeHang,
    Vault,
    Slide,
    CombatGrounded,
    CombatAirborne
}

public struct CharacterMovementInput
{
    public Vector2 MoveInput;
    public Vector2 RawMoveInput;
    public Quaternion LookRotation;
    public bool JumpPressed;
    public bool JumpReleased;
    public bool DashPressed;
    public bool SlidePressed;
    public bool AttackPressed;
}

[RequireComponent(typeof(KinematicCharacterMotor))]
public class CharacterMovement : MonoBehaviour, ICharacterController
{
    [Header("References")]
    public KinematicCharacterMotor Motor;

    [Header("Profile")]
    [SerializeField] private MovementProfile movementProfile;
    [SerializeField] private TraversalAbilities traversalAbilities;

    [Header("Ground")]
    public float MaxSpeed = 8.5f;
    [Range(0.1f, 1f)] public float CombatGroundSpeedMultiplier = 0.78f;
    public float Acceleration = 65f;
    public float Deceleration = 90f;
    public float RotationSpeed = 14f;
    public float CombatRotationSpeed = 18f;

    [Header("Air")]
    public float AirMaxSpeed = 9f;
    public float AirAcceleration = 7f;
    [Range(0f, 1f)] public float AirControl = 0.9f;
    [Min(0f)] public float Drag = 0.08f;
    [Range(0.1f, 1f)] public float CombatAirControlMultiplier = 0.8f;

    [Header("Steering")]
    public float DirectionChangeAccelerationMultiplier = 2.2f;
    [Range(-1f, 1f)] public float SharpTurnDotThreshold = 0.15f;

    [Header("Jump")]
    public float Gravity = 34f;
    public float JumpHeight = 1.8f;
    [Range(0.01f, 0.3f)] public float JumpRequestDuration = 0.1f;
    [Range(0f, 0.3f)] public float CoyoteTime = 0.1f;
    public float JumpCutGravityMultiplier = 2.2f;
    [Range(0.1f, 1f)] public float ApexGravityMultiplier = 0.7f;
    public float FallGravityMultiplier = 1.35f;
    public float ApexVerticalSpeedThreshold = 2.5f;
    public float DashJumpHeightMultiplier = 1.15f;
    public float DashJumpBoostWindow = 0.2f;
    public float DashJumpMomentumMultiplier = 1.15f;

    [Header("Traversal Dash")]
    public float DashSpeed = 16f;
    public float DashDuration = 0.16f;
    public float DashCooldown = 0.3f;
    public int MaxAirDashes = 1;
    public bool LockDirectionDuringDash = false;
    public bool InvincibleDuringDash = true;
    public AnimationCurve DashControlCurve = AnimationCurve.EaseInOut(0f, 0.2f, 1f, 1f);
    [Range(0f, 1f)] public float MaxDashControlInfluence = 0.35f;
    public float DashTurnSpeedDegrees = 540f;
    public float DashRotationSpeed = 16f;

    [Header("Combat Evade")]
    public float CombatLocomotionDuration = 0.65f;
    public float CombatEvadeSpeed = 11f;
    public float CombatEvadeDuration = 0.12f;
    public float CombatEvadeCooldown = 0.22f;
    public float CombatEvadeInvulnerabilityWindow = 0.12f;

    [Header("Collision")]
    public bool UseCapsuleSweepForDash = true;
    [Min(0f)] public float MinDashDistanceWhenBlocked = 0.35f;
    [Min(0f)] public float DashObstacleBuffer = 0.03f;
    public LayerMask obstacleMask = Physics.DefaultRaycastLayers;
    [Range(0f, 1f)] public float obstacleMinFrontDot = 0.35f;
    [Min(0.1f)] public float obstacleMinHeight = 1f;

    [Header("Slide")]
    public float MinSlideSpeed = 6f;
    public float SlideDuration = 0.45f;
    public float SlideSpeedMultiplier = 1.2f;
    public float SlideDrag = 15f;

    [Header("Wall")]
    public float WallSlideMaxFallSpeed = 4.5f;
    public float WallContactGraceTime = 0.12f;
    public float WallCheckDistance = 0.8f;
    public float WallJumpAwaySpeed = 7.2f;
    public float WallJumpUpSpeed = 9f;
    [Range(0f, 1f)] public float WallJumpCameraInfluence = 0.35f;
    public float WallJumpStateDuration = 0.18f;

    [Header("Ledge")]
    public float LedgeMinHeight = 1f;
    public float LedgeMaxHeight = 2.15f;
    public float LedgeForwardCheckDistance = 0.7f;
    public float LedgeHangForwardOffset = 0.45f;
    public float LedgeClimbForwardOffset = 0.75f;
    public float LedgeClimbDuration = 0.22f;
    public float LedgeClimbArcHeight = 0.28f;

    [Header("Vault")]
    public float MinVaultSpeed = 6.5f;
    public float VaultCheckDistance = 1.15f;
    public float VaultMinObstacleHeight = 0.2f;
    public float VaultMaxObstacleHeight = 1.35f;
    public float VaultDuration = 0.22f;
    public float VaultArcHeight = 0.4f;
    public float VaultExitForwardOffset = 0.75f;

    [Header("Feedback")]
    public float LandingRecoveryDuration = 0.08f;
    public float DashQueueWindow = 0.14f;

    private readonly RaycastHit[] _dashSweepHits = new RaycastHit[KinematicCharacterMotor.MaxHitsBudget];
    private readonly Collider[] _parkourOverlaps = new Collider[8];

    private Vector3 moveInput;
    private Vector2 rawMoveInput;
    private Quaternion _lastLookRotation = Quaternion.identity;
    private bool _jumpReleasedThisFrame;
    private bool _slideRequestedThisFrame;
    private float _jumpRequestExpireTime = float.NegativeInfinity;
    private float _dashQueuedUntil = float.NegativeInfinity;
    private float _lastGroundedTime = float.NegativeInfinity;
    private float _landingRecoveryUntil = float.NegativeInfinity;
    private float _combatLocomotionUntil = float.NegativeInfinity;
    private float _lastTraversalDashEndTime = float.NegativeInfinity;
    private float _lastDashTime = float.NegativeInfinity;
    private bool _isDashing;
    private bool _isCombatDash;
    private float _dashEndTime;
    private float _dashActiveDuration;
    private float _dashInvulnerabilityUntil = float.NegativeInfinity;
    private Vector3 _dashDirection;
    private int _currentAirDashes;
    private DashStartFailureReason _lastDashFailureReason = DashStartFailureReason.None;
    private bool _isSliding;
    private float _slideEndTime;
    private float _slideSpeed;
    private Vector3 _slideDirection;
    private bool _isLedgeHanging;
    private bool _isClimbingLedge;
    private Vector3 _ledgeHangPosition;
    private Quaternion _ledgeHangRotation = Quaternion.identity;
    private Vector3 _ledgeClimbStartPosition;
    private Vector3 _ledgeClimbTargetPosition;
    private float _ledgeClimbStartTime;
    private bool _isVaulting;
    private Vector3 _vaultStartPosition;
    private Vector3 _vaultTargetPosition;
    private Quaternion _vaultRotation = Quaternion.identity;
    private float _vaultStartTime;
    private float _vaultEndTime;
    private Vector3 _lastWallNormal;
    private float _lastWallContactTime = float.NegativeInfinity;
    private float _wallJumpStateUntil = float.NegativeInfinity;
    private bool _wasGroundedLastFrame;
    private Vector3 _lastKnownVelocity;
    private LocomotionState _currentLocomotionState = LocomotionState.TraversalGrounded;

    public bool IsDashing => _isDashing;
    public bool CanDash => CanStartTraversalDash(Motor != null && Motor.GroundingStatus.IsStableOnGround, out _);
    public DashStartFailureReason LastDashFailureReason => _lastDashFailureReason;
    public MovementProfile MovementProfile => movementProfile;
    public LocomotionState CurrentLocomotionState => _currentLocomotionState;
    public bool IsInCombatLocomotion => IsCombatLocomotionActive || _isCombatDash;
    public bool HasBufferedJump => Time.time <= _jumpRequestExpireTime;
    public bool HasWallContact => Time.time <= _lastWallContactTime + WallContactGraceTime;
    public bool CanWallJumpNow => HasWallContact && HasAbility(TraversalAbility.WallJump) && !_isDashing && !_isVaulting;
    public bool CanVault => HasAbility(TraversalAbility.Vault) && !IsInCombatLocomotion;
    public bool CanLedgeGrab => HasAbility(TraversalAbility.LedgeGrab) && !IsInCombatLocomotion;
    public float EffectiveGroundSpeedValue => EffectiveGroundSpeed;
    public float EffectiveGroundSprintSpeedValue => EffectiveGroundSpeed;
    public float EffectiveAirSpeedValue => EffectiveAirSpeed;
    public float EffectiveDashSpeedValue => EffectiveDashSpeed;
    public float EffectiveJumpHeightValue => EffectiveJumpHeight;
    public float EffectiveJumpSpeedValue => Mathf.Sqrt(2f * Gravity * EffectiveJumpHeight);
    public int RemainingAirDashes => Mathf.Max(0, MaxAirDashes - _currentAirDashes);
    public Vector3 PlanarVelocity => Vector3.ProjectOnPlane(_lastKnownVelocity, Motor != null ? Motor.CharacterUp : Vector3.up);
    public float VerticalVelocity => Vector3.Dot(_lastKnownVelocity, Motor != null ? Motor.CharacterUp : Vector3.up);
    public float LandingRecoveryNormalized => LandingRecoveryDuration <= 0f ? 0f : Mathf.Clamp01((_landingRecoveryUntil - Time.time) / LandingRecoveryDuration);
    public float JumpSpeed => Mathf.Sqrt(2f * Gravity * EffectiveJumpHeight);

    private float EffectiveGroundSpeed => MaxSpeed * (movementProfile != null ? movementProfile.GroundSpeedMultiplier : 1f);
    private float EffectiveAirSpeed => AirMaxSpeed * (movementProfile != null ? movementProfile.AirSpeedMultiplier : 1f);
    private float EffectiveDashSpeed => DashSpeed * (movementProfile != null ? movementProfile.DashSpeedMultiplier : 1f);
    private float EffectiveJumpHeight => JumpHeight * (movementProfile != null ? movementProfile.JumpHeightMultiplier : 1f);
    private bool IsDashEnabled => (movementProfile == null || movementProfile.EnableDash) && HasAbility(TraversalAbility.Dash);
    private bool IsCombatLocomotionActive => Time.time <= _combatLocomotionUntil;

    private void Awake()
    {
        if (Motor == null)
        {
            Motor = GetComponent<KinematicCharacterMotor>();
        }

        if (Motor == null)
        {
            Debug.LogError("CharacterMovement requires a valid KinematicCharacterMotor reference.", this);
            enabled = false;
            return;
        }
    }

    private void OnEnable()
    {
        if (Motor == null)
        {
            Motor = GetComponent<KinematicCharacterMotor>();
        }

        if (traversalAbilities == null)
        {
            traversalAbilities = GetComponent<TraversalAbilities>();
        }

        if (Motor != null)
        {
            Motor.CharacterController = this;
        }
    }

    private void OnDisable()
    {
        if (Motor != null && ReferenceEquals(Motor.CharacterController, this))
        {
            Motor.CharacterController = null;
        }
    }

    private void OnValidate()
    {
        MaxSpeed = Mathf.Max(0f, MaxSpeed);
        CombatGroundSpeedMultiplier = Mathf.Clamp(CombatGroundSpeedMultiplier, 0.1f, 1f);
        Acceleration = Mathf.Max(0f, Acceleration);
        Deceleration = Mathf.Max(0f, Deceleration);
        RotationSpeed = Mathf.Max(0f, RotationSpeed);
        CombatRotationSpeed = Mathf.Max(0f, CombatRotationSpeed);
        AirMaxSpeed = Mathf.Max(0f, AirMaxSpeed);
        AirAcceleration = Mathf.Max(0f, AirAcceleration);
        Drag = Mathf.Max(0f, Drag);
        CombatAirControlMultiplier = Mathf.Clamp(CombatAirControlMultiplier, 0.1f, 1f);
        DirectionChangeAccelerationMultiplier = Mathf.Max(1f, DirectionChangeAccelerationMultiplier);
        Gravity = Mathf.Max(0.01f, Gravity);
        JumpHeight = Mathf.Max(0.01f, JumpHeight);
        JumpRequestDuration = Mathf.Max(0.01f, JumpRequestDuration);
        CoyoteTime = Mathf.Max(0f, CoyoteTime);
        JumpCutGravityMultiplier = Mathf.Max(1f, JumpCutGravityMultiplier);
        ApexGravityMultiplier = Mathf.Clamp(ApexGravityMultiplier, 0.1f, 1f);
        FallGravityMultiplier = Mathf.Max(1f, FallGravityMultiplier);
        ApexVerticalSpeedThreshold = Mathf.Max(0.1f, ApexVerticalSpeedThreshold);
        DashJumpHeightMultiplier = Mathf.Max(0f, DashJumpHeightMultiplier);
        DashJumpBoostWindow = Mathf.Max(0f, DashJumpBoostWindow);
        DashJumpMomentumMultiplier = Mathf.Max(0f, DashJumpMomentumMultiplier);
        DashSpeed = Mathf.Max(0f, DashSpeed);
        DashDuration = Mathf.Max(0.01f, DashDuration);
        DashCooldown = Mathf.Max(0f, DashCooldown);
        MaxAirDashes = Mathf.Max(0, MaxAirDashes);
        MaxDashControlInfluence = Mathf.Clamp01(MaxDashControlInfluence);
        DashTurnSpeedDegrees = Mathf.Max(0f, DashTurnSpeedDegrees);
        DashRotationSpeed = Mathf.Max(0f, DashRotationSpeed);
        CombatLocomotionDuration = Mathf.Max(0f, CombatLocomotionDuration);
        CombatEvadeSpeed = Mathf.Max(0f, CombatEvadeSpeed);
        CombatEvadeDuration = Mathf.Max(0.01f, CombatEvadeDuration);
        CombatEvadeCooldown = Mathf.Max(0f, CombatEvadeCooldown);
        CombatEvadeInvulnerabilityWindow = Mathf.Max(0f, CombatEvadeInvulnerabilityWindow);
        MinDashDistanceWhenBlocked = Mathf.Max(0f, MinDashDistanceWhenBlocked);
        DashObstacleBuffer = Mathf.Max(0f, DashObstacleBuffer);
        obstacleMinHeight = Mathf.Max(0.1f, obstacleMinHeight);
        MinSlideSpeed = Mathf.Max(0f, MinSlideSpeed);
        SlideDuration = Mathf.Max(0.01f, SlideDuration);
        SlideSpeedMultiplier = Mathf.Max(0.1f, SlideSpeedMultiplier);
        SlideDrag = Mathf.Max(0f, SlideDrag);
        WallSlideMaxFallSpeed = Mathf.Max(0.1f, WallSlideMaxFallSpeed);
        WallContactGraceTime = Mathf.Max(0f, WallContactGraceTime);
        WallCheckDistance = Mathf.Max(0.1f, WallCheckDistance);
        WallJumpAwaySpeed = Mathf.Max(0f, WallJumpAwaySpeed);
        WallJumpUpSpeed = Mathf.Max(0f, WallJumpUpSpeed);
        WallJumpCameraInfluence = Mathf.Clamp01(WallJumpCameraInfluence);
        WallJumpStateDuration = Mathf.Max(0f, WallJumpStateDuration);
        LedgeMinHeight = Mathf.Max(0.1f, LedgeMinHeight);
        LedgeMaxHeight = Mathf.Max(LedgeMinHeight, LedgeMaxHeight);
        LedgeForwardCheckDistance = Mathf.Max(0.1f, LedgeForwardCheckDistance);
        LedgeHangForwardOffset = Mathf.Max(0.1f, LedgeHangForwardOffset);
        LedgeClimbForwardOffset = Mathf.Max(0f, LedgeClimbForwardOffset);
        LedgeClimbDuration = Mathf.Max(0.01f, LedgeClimbDuration);
        LedgeClimbArcHeight = Mathf.Max(0f, LedgeClimbArcHeight);
        MinVaultSpeed = Mathf.Max(0f, MinVaultSpeed);
        VaultCheckDistance = Mathf.Max(0.1f, VaultCheckDistance);
        VaultMinObstacleHeight = Mathf.Max(0f, VaultMinObstacleHeight);
        VaultMaxObstacleHeight = Mathf.Max(VaultMinObstacleHeight, VaultMaxObstacleHeight);
        VaultDuration = Mathf.Max(0.01f, VaultDuration);
        VaultArcHeight = Mathf.Max(0f, VaultArcHeight);
        VaultExitForwardOffset = Mathf.Max(0f, VaultExitForwardOffset);
        LandingRecoveryDuration = Mathf.Max(0f, LandingRecoveryDuration);
        DashQueueWindow = Mathf.Max(0f, DashQueueWindow);
    }

    public void SetInput(in CharacterMovementInput input)
    {
        _lastLookRotation = input.LookRotation;
        rawMoveInput = input.RawMoveInput.sqrMagnitude > 0f ? input.RawMoveInput : input.MoveInput;
        moveInput = BuildWorldDirectionFromInput(rawMoveInput, _lastLookRotation);

        if (input.JumpPressed)
        {
            _jumpRequestExpireTime = Time.time + JumpRequestDuration;
        }

        if (input.JumpReleased)
        {
            _jumpReleasedThisFrame = true;
        }

        if (input.DashPressed)
        {
            _dashQueuedUntil = Time.time + DashQueueWindow;
        }

        if (input.SlidePressed)
        {
            _slideRequestedThisFrame = true;
        }

        if (input.AttackPressed)
        {
            EnterCombatLocomotionWindow();
        }
    }

    public void SetSprinting(bool isSprinting)
    {
    }

    public void ResetMovementState()
    {
        moveInput = Vector3.zero;
        rawMoveInput = Vector2.zero;
        _jumpReleasedThisFrame = false;
        _slideRequestedThisFrame = false;
        _jumpRequestExpireTime = float.NegativeInfinity;
        _dashQueuedUntil = float.NegativeInfinity;
        _lastGroundedTime = float.NegativeInfinity;
        _landingRecoveryUntil = float.NegativeInfinity;
        _combatLocomotionUntil = float.NegativeInfinity;
        _lastTraversalDashEndTime = float.NegativeInfinity;
        _lastDashTime = float.NegativeInfinity;
        _isDashing = false;
        _isCombatDash = false;
        _dashEndTime = float.NegativeInfinity;
        _dashActiveDuration = 0f;
        _dashInvulnerabilityUntil = float.NegativeInfinity;
        _dashDirection = Vector3.zero;
        _currentAirDashes = 0;
        _lastDashFailureReason = DashStartFailureReason.None;
        _isSliding = false;
        _slideEndTime = float.NegativeInfinity;
        _slideSpeed = 0f;
        _slideDirection = Vector3.zero;
        _isLedgeHanging = false;
        _isClimbingLedge = false;
        _ledgeHangPosition = Vector3.zero;
        _ledgeHangRotation = Quaternion.identity;
        _ledgeClimbStartPosition = Vector3.zero;
        _ledgeClimbTargetPosition = Vector3.zero;
        _ledgeClimbStartTime = float.NegativeInfinity;
        _isVaulting = false;
        _vaultStartPosition = Vector3.zero;
        _vaultTargetPosition = Vector3.zero;
        _vaultRotation = Quaternion.identity;
        _vaultStartTime = float.NegativeInfinity;
        _vaultEndTime = float.NegativeInfinity;
        _lastWallNormal = Vector3.zero;
        _lastWallContactTime = float.NegativeInfinity;
        _wallJumpStateUntil = float.NegativeInfinity;
        _wasGroundedLastFrame = false;
        _lastKnownVelocity = Vector3.zero;
        _currentLocomotionState = LocomotionState.TraversalGrounded;

        if (Motor != null)
        {
            Motor.BaseVelocity = Vector3.zero;
        }
    }

    public void EnterCombatLocomotionWindow()
    {
        if (!HasAbility(TraversalAbility.CombatEvade))
        {
            return;
        }

        _combatLocomotionUntil = Mathf.Max(_combatLocomotionUntil, Time.time + CombatLocomotionDuration);
    }

    public void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
    {
        Quaternion targetRotation = currentRotation;
        float sharpness = RotationSpeed;

        if (_isLedgeHanging || _isClimbingLedge)
        {
            targetRotation = _ledgeHangRotation;
            sharpness = CombatRotationSpeed;
        }
        else if (_isVaulting)
        {
            targetRotation = _vaultRotation;
            sharpness = DashRotationSpeed;
        }
        else if (_isSliding && _slideDirection.sqrMagnitude > 0.0001f)
        {
            targetRotation = Quaternion.LookRotation(_slideDirection, Motor.CharacterUp);
        }
        else if (_isDashing && _dashDirection.sqrMagnitude > 0.0001f)
        {
            targetRotation = Quaternion.LookRotation(_dashDirection, Motor.CharacterUp);
            sharpness = DashRotationSpeed;
        }
        else if (_currentLocomotionState == LocomotionState.WallSlide && _lastWallNormal.sqrMagnitude > 0.0001f)
        {
            Vector3 wallFacing = Vector3.ProjectOnPlane(-_lastWallNormal, Motor.CharacterUp);
            if (wallFacing.sqrMagnitude > 0.0001f)
            {
                targetRotation = Quaternion.LookRotation(wallFacing, Motor.CharacterUp);
            }
        }
        else if (IsInCombatLocomotion)
        {
            Vector3 cameraForward = Vector3.ProjectOnPlane(_lastLookRotation * Vector3.forward, Motor.CharacterUp);
            if (cameraForward.sqrMagnitude > 0.0001f)
            {
                targetRotation = Quaternion.LookRotation(cameraForward.normalized, Motor.CharacterUp);
            }
            sharpness = CombatRotationSpeed;
        }
        else if (moveInput.sqrMagnitude > 0.0001f)
        {
            targetRotation = Quaternion.LookRotation(moveInput.normalized, Motor.CharacterUp);
        }

        currentRotation = Quaternion.Slerp(currentRotation, targetRotation, 1f - Mathf.Exp(-sharpness * deltaTime));
    }

    public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
    {
        if (Motor == null)
        {
            return;
        }

        bool isGrounded = Motor.GroundingStatus.IsStableOnGround;

        if (_isVaulting)
        {
            UpdateVaultVelocity(ref currentVelocity, deltaTime);
            _lastKnownVelocity = currentVelocity;
            return;
        }

        if (_isLedgeHanging || _isClimbingLedge)
        {
            UpdateLedgeVelocity(ref currentVelocity, deltaTime);
            _lastKnownVelocity = currentVelocity;
            return;
        }

        if (_isDashing)
        {
            if (Time.time >= _dashEndTime)
            {
                StopDash();
            }
            else
            {
                UpdateDashVelocity(ref currentVelocity, deltaTime);
                _lastKnownVelocity = currentVelocity;
                ClearTransientInputs();
                return;
            }
        }

        if (_isSliding)
        {
            if (Time.time >= _slideEndTime || _slideSpeed <= 0.01f || !isGrounded)
            {
                StopSlide();
            }
            else
            {
                UpdateSlideVelocity(ref currentVelocity, deltaTime);
                if (TryStartVault(_slideDirection, _slideSpeed, out _))
                {
                    _lastKnownVelocity = currentVelocity;
                    ClearTransientInputs();
                    return;
                }
            }
        }

        TryConsumeQueuedDash(isGrounded);
        if (_isDashing)
        {
            UpdateDashVelocity(ref currentVelocity, deltaTime);
            _lastKnownVelocity = currentVelocity;
            ClearTransientInputs();
            return;
        }

        HandleJumpRequests(ref currentVelocity, ref isGrounded);

        if (isGrounded)
        {
            UpdateGroundVelocity(ref currentVelocity, deltaTime);

            if (_slideRequestedThisFrame)
            {
                TryStartSlide(currentVelocity);
            }

            if (!_isSliding)
            {
                Vector3 planarVelocity = Vector3.ProjectOnPlane(currentVelocity, Motor.CharacterUp);
                Vector3 probeDirection = moveInput.sqrMagnitude > 0.0001f ? moveInput.normalized : (planarVelocity.sqrMagnitude > 0.0001f ? planarVelocity.normalized : transform.forward);
                if (TryStartVault(probeDirection, planarVelocity.magnitude, out _))
                {
                    _lastKnownVelocity = currentVelocity;
                    ClearTransientInputs();
                    return;
                }
            }
        }
        else
        {
            UpdateAirVelocity(ref currentVelocity, deltaTime);
            TryStartLedgeGrab();
        }

        ApplyGravity(ref currentVelocity, deltaTime);
        ApplyJumpCut(ref currentVelocity);

        _lastKnownVelocity = currentVelocity;
        ClearTransientInputs();
    }

    public void StartDash()
    {
        TryStartDash(out _);
    }

    public bool TryStartDash(out DashStartFailureReason failureReason)
    {
        failureReason = DashStartFailureReason.None;
        if (Motor == null)
        {
            failureReason = DashStartFailureReason.MissingMotor;
            _lastDashFailureReason = failureReason;
            return false;
        }

        bool grounded = Motor.GroundingStatus.IsStableOnGround;
        bool combatDash = IsInCombatLocomotion && HasAbility(TraversalAbility.CombatEvade);
        if (!CanStartDashByState(grounded, combatDash, out failureReason))
        {
            _lastDashFailureReason = failureReason;
            return false;
        }

        Vector3 dashDirection = ResolveDashDirection(combatDash);
        if (dashDirection.sqrMagnitude < 0.0001f)
        {
            failureReason = DashStartFailureReason.InvalidDirection;
            _lastDashFailureReason = failureReason;
            return false;
        }

        float dashSpeed = combatDash ? CombatEvadeSpeed : EffectiveDashSpeed;
        float dashDuration = combatDash ? CombatEvadeDuration : DashDuration;
        float dashDistance = dashSpeed * dashDuration;

        if (!TryResolveDashDistance(dashDirection, grounded, ref dashDistance, out failureReason))
        {
            if (!combatDash && TryStartVault(dashDirection, dashSpeed, out _))
            {
                _lastDashFailureReason = DashStartFailureReason.None;
                failureReason = DashStartFailureReason.None;
                return true;
            }

            _lastDashFailureReason = failureReason;
            return false;
        }

        _dashDirection = dashDirection.normalized;
        _dashActiveDuration = Mathf.Max(0.01f, dashDistance / Mathf.Max(0.01f, dashSpeed));
        _dashEndTime = Time.time + _dashActiveDuration;
        _dashInvulnerabilityUntil = Time.time + (combatDash ? CombatEvadeInvulnerabilityWindow : (_dashActiveDuration * 0.8f));
        _isCombatDash = combatDash;
        _isDashing = true;
        _lastDashTime = Time.time;

        if (!combatDash && !grounded)
        {
            _currentAirDashes++;
        }

        if (combatDash)
        {
            EnterCombatLocomotionWindow();
        }

        _lastDashFailureReason = DashStartFailureReason.None;
        return true;
    }

    public bool IsInvincible()
    {
        return Time.time <= _dashInvulnerabilityUntil && (_isCombatDash || InvincibleDuringDash);
    }

    private void UpdateDashVelocity(ref Vector3 currentVelocity, float deltaTime)
    {
        if (!_isCombatDash && !LockDirectionDuringDash && moveInput.sqrMagnitude > 0.0001f)
        {
            float controlFactor = EvaluateCurve(DashControlCurve, GetDashProgress()) * MaxDashControlInfluence;
            float maxRadians = Mathf.Deg2Rad * DashTurnSpeedDegrees * controlFactor * deltaTime;
            _dashDirection = Vector3.RotateTowards(_dashDirection, moveInput.normalized, maxRadians, 0f).normalized;
        }

        float speed = _isCombatDash ? CombatEvadeSpeed : EffectiveDashSpeed;
        currentVelocity = _dashDirection * speed;
    }

    private void UpdateGroundVelocity(ref Vector3 currentVelocity, float deltaTime)
    {
        currentVelocity = Motor.GetDirectionTangentToSurface(currentVelocity, Motor.GroundingStatus.GroundNormal) * currentVelocity.magnitude;

        float speedMultiplier = IsInCombatLocomotion ? CombatGroundSpeedMultiplier : 1f;
        float maxSpeed = EffectiveGroundSpeed * speedMultiplier;
        Vector3 targetVelocity = Vector3.zero;

        if (moveInput.sqrMagnitude > 0.0001f)
        {
            Vector3 inputRight = Vector3.Cross(moveInput, Motor.CharacterUp);
            Vector3 reorientedInput = Vector3.Cross(Motor.GroundingStatus.GroundNormal, inputRight).normalized * moveInput.magnitude;
            targetVelocity = reorientedInput * maxSpeed;
        }

        float accel = moveInput.sqrMagnitude > 0.01f ? Acceleration : Deceleration;
        Vector3 planarCurrent = Vector3.ProjectOnPlane(currentVelocity, Motor.CharacterUp);
        if (moveInput.sqrMagnitude > 0.01f && planarCurrent.sqrMagnitude > 0.01f && targetVelocity.sqrMagnitude > 0.01f)
        {
            float directionDot = Vector3.Dot(planarCurrent.normalized, targetVelocity.normalized);
            if (directionDot < SharpTurnDotThreshold)
            {
                accel *= DirectionChangeAccelerationMultiplier;
            }
        }

        Vector3 newPlanar = Vector3.MoveTowards(planarCurrent, targetVelocity, accel * deltaTime);
        currentVelocity = Motor.GetDirectionTangentToSurface(newPlanar, Motor.GroundingStatus.GroundNormal) * newPlanar.magnitude;
    }

    private void UpdateAirVelocity(ref Vector3 currentVelocity, float deltaTime)
    {
        Vector3 targetVelocity = moveInput * EffectiveAirSpeed;
        if (Motor.GroundingStatus.FoundAnyGround)
        {
            Vector3 obstructionNormal = Vector3.Cross(Vector3.Cross(Motor.CharacterUp, Motor.GroundingStatus.GroundNormal), Motor.CharacterUp).normalized;
            targetVelocity = Vector3.ProjectOnPlane(targetVelocity, obstructionNormal);
        }

        float airControlMultiplier = IsInCombatLocomotion ? CombatAirControlMultiplier : 1f;
        Vector3 velocityDiff = Vector3.ProjectOnPlane(targetVelocity - currentVelocity, Motor.CharacterUp);
        currentVelocity += velocityDiff * (AirAcceleration * AirControl * airControlMultiplier) * deltaTime;

        if (HasWallContact && currentVelocity.y < -WallSlideMaxFallSpeed && !IsInCombatLocomotion && HasAbility(TraversalAbility.WallJump))
        {
            currentVelocity.y = -WallSlideMaxFallSpeed;
        }

        currentVelocity.x = ApplyDrag(currentVelocity.x, Drag, deltaTime);
        currentVelocity.z = ApplyDrag(currentVelocity.z, Drag, deltaTime);
    }

    private void HandleJumpRequests(ref Vector3 currentVelocity, ref bool isGrounded)
    {
        if (Time.time > _jumpRequestExpireTime)
        {
            return;
        }

        if (_isLedgeHanging)
        {
            JumpFromLedge(ref currentVelocity);
            ConsumeJump();
            return;
        }

        if (CanWallJumpNow && !isGrounded)
        {
            PerformWallJump(ref currentVelocity);
            ConsumeJump();
            return;
        }

        if (!isGrounded && Time.time > _lastGroundedTime + CoyoteTime)
        {
            return;
        }

        float jumpHeight = EffectiveJumpHeight;
        bool dashBoostActive = Time.time <= _lastTraversalDashEndTime + DashJumpBoostWindow;
        if (dashBoostActive)
        {
            jumpHeight *= DashJumpHeightMultiplier;
        }

        float jumpSpeed = Mathf.Sqrt(2f * Gravity * jumpHeight);
        Vector3 planarVelocity = Vector3.ProjectOnPlane(currentVelocity, Motor.CharacterUp);
        currentVelocity = planarVelocity + (Motor.CharacterUp * jumpSpeed);

        if (dashBoostActive && _dashDirection.sqrMagnitude > 0.0001f)
        {
            currentVelocity += _dashDirection.normalized * (EffectiveDashSpeed * Mathf.Max(0f, DashJumpMomentumMultiplier - 1f));
        }

        isGrounded = false;
        Motor.ForceUnground(0.1f);
        ConsumeJump();
    }

    private void PerformWallJump(ref Vector3 currentVelocity)
    {
        Vector3 up = Motor.CharacterUp;
        Vector3 cameraForward = Vector3.ProjectOnPlane(_lastLookRotation * Vector3.forward, up).normalized;
        Vector3 awayFromWall = Vector3.ProjectOnPlane(_lastWallNormal, up).normalized;
        Vector3 jumpDirection = (awayFromWall + (cameraForward * WallJumpCameraInfluence)).normalized;
        if (jumpDirection.sqrMagnitude < 0.0001f)
        {
            jumpDirection = awayFromWall.sqrMagnitude > 0.0001f ? awayFromWall : transform.forward;
        }

        currentVelocity = (jumpDirection * WallJumpAwaySpeed) + (up * WallJumpUpSpeed);
        _wallJumpStateUntil = Time.time + WallJumpStateDuration;
        _lastWallContactTime = float.NegativeInfinity;
        Motor.ForceUnground(0.1f);
    }

    private void JumpFromLedge(ref Vector3 currentVelocity)
    {
        StopLedgeHang();
        Vector3 jumpForward = moveInput.sqrMagnitude > 0.0001f ? moveInput.normalized : Vector3.ProjectOnPlane(_ledgeHangRotation * Vector3.forward, Motor.CharacterUp).normalized;
        currentVelocity = (jumpForward * (EffectiveGroundSpeed * 0.8f)) + (Motor.CharacterUp * JumpSpeed);
        Motor.ForceUnground(0.1f);
    }

    private void ApplyGravity(ref Vector3 currentVelocity, float deltaTime)
    {
        if (_isLedgeHanging || _isClimbingLedge || _isVaulting || _isDashing)
        {
            return;
        }

        float multiplier = 1f;
        if (currentVelocity.y < -0.01f)
        {
            multiplier = FallGravityMultiplier;
        }
        else if (Mathf.Abs(currentVelocity.y) <= ApexVerticalSpeedThreshold)
        {
            multiplier = ApexGravityMultiplier;
        }

        currentVelocity += -Motor.CharacterUp * (Gravity * multiplier * deltaTime);
    }

    private void ApplyJumpCut(ref Vector3 currentVelocity)
    {
        if (!_jumpReleasedThisFrame || currentVelocity.y <= 0f)
        {
            return;
        }

        currentVelocity += -Motor.CharacterUp * (Gravity * (JumpCutGravityMultiplier - 1f) * Time.deltaTime);
    }

    private void TryConsumeQueuedDash(bool isGrounded)
    {
        if (Time.time > _dashQueuedUntil)
        {
            return;
        }

        if (_isLedgeHanging || _isClimbingLedge || _isVaulting)
        {
            return;
        }

        if (TryStartDash(out _))
        {
            _dashQueuedUntil = float.NegativeInfinity;
        }
    }

    private void TryStartSlide(Vector3 currentVelocity)
    {
        if (_isSliding || _isDashing || _isVaulting || _isLedgeHanging || IsInCombatLocomotion)
        {
            return;
        }

        if (!HasAbility(TraversalAbility.Slide))
        {
            return;
        }

        Vector3 planarVelocity = Vector3.ProjectOnPlane(currentVelocity, Motor.CharacterUp);
        if (planarVelocity.magnitude < MinSlideSpeed)
        {
            return;
        }

        _slideDirection = planarVelocity.normalized;
        _slideSpeed = Mathf.Max(MinSlideSpeed, planarVelocity.magnitude * SlideSpeedMultiplier);
        _slideEndTime = Time.time + SlideDuration;
        _isSliding = true;
    }

    private void StopSlide()
    {
        _isSliding = false;
        _slideSpeed = 0f;
    }

    private void UpdateSlideVelocity(ref Vector3 currentVelocity, float deltaTime)
    {
        _slideSpeed = Mathf.MoveTowards(_slideSpeed, 0f, SlideDrag * deltaTime);
        Vector3 slideDirection = Motor.GetDirectionTangentToSurface(_slideDirection, Motor.GroundingStatus.GroundNormal).normalized;
        if (slideDirection.sqrMagnitude <= 0.0001f)
        {
            slideDirection = _slideDirection;
        }

        currentVelocity = slideDirection * _slideSpeed;
        _slideDirection = slideDirection;
    }

    private void UpdateVaultVelocity(ref Vector3 currentVelocity, float deltaTime)
    {
        float duration = Mathf.Max(0.01f, _vaultEndTime - _vaultStartTime);
        float progress = Mathf.Clamp01((Time.time - _vaultStartTime) / duration);
        Vector3 targetPosition = Vector3.Lerp(_vaultStartPosition, _vaultTargetPosition, progress);
        targetPosition += Motor.CharacterUp * (VaultArcHeight * Mathf.Sin(progress * Mathf.PI));
        currentVelocity = Motor.GetVelocityForMovePosition(Motor.TransientPosition, targetPosition, deltaTime);

        if (Time.time >= _vaultEndTime)
        {
            _isVaulting = false;
            Motor.SetRotation(_vaultRotation);
        }
    }

    private bool TryStartVault(Vector3 travelDirection, float currentSpeed, out RaycastHit obstacleHit)
    {
        obstacleHit = default;
        if (_isVaulting || _isLedgeHanging || _isClimbingLedge || _isCombatDash || IsInCombatLocomotion)
        {
            return false;
        }

        if (!HasAbility(TraversalAbility.Vault) || currentSpeed < MinVaultSpeed)
        {
            return false;
        }

        Vector3 up = Motor.CharacterUp;
        Vector3 direction = Vector3.ProjectOnPlane(travelDirection, up).normalized;
        if (direction.sqrMagnitude < 0.0001f)
        {
            return false;
        }

        Vector3 lowOrigin = transform.position + (up * (VaultMinObstacleHeight + 0.15f));
        if (!Physics.Raycast(lowOrigin, direction, out obstacleHit, VaultCheckDistance, obstacleMask, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        float frontDot = Vector3.Dot(-direction, obstacleHit.normal.normalized);
        if (frontDot < obstacleMinFrontDot)
        {
            return false;
        }

        Vector3 topOrigin = obstacleHit.point + (up * (VaultMaxObstacleHeight + 0.25f)) - (obstacleHit.normal * 0.1f);
        if (!Physics.Raycast(topOrigin, -up, out RaycastHit topHit, VaultMaxObstacleHeight + 0.5f, obstacleMask, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        float obstacleHeight = topHit.point.y - transform.position.y;
        if (obstacleHeight < VaultMinObstacleHeight || obstacleHeight > VaultMaxObstacleHeight)
        {
            return false;
        }

        Vector3 endPosition = topHit.point + (direction * VaultExitForwardOffset);
        if (Motor.CharacterOverlap(endPosition, Quaternion.LookRotation(direction, up), _parkourOverlaps, Motor.CollidableLayers, QueryTriggerInteraction.Ignore) > 0)
        {
            return false;
        }

        _isVaulting = true;
        _vaultStartTime = Time.time;
        _vaultEndTime = Time.time + VaultDuration;
        _vaultStartPosition = Motor.TransientPosition;
        _vaultTargetPosition = endPosition;
        _vaultRotation = Quaternion.LookRotation(direction, up);
        StopSlide();
        StopDash();
        return true;
    }

    private void TryStartLedgeGrab()
    {
        if (_isLedgeHanging || _isClimbingLedge || _isVaulting || _isDashing || _isSliding || IsInCombatLocomotion)
        {
            return;
        }

        if (!CanLedgeGrab || VerticalVelocity >= -0.05f)
        {
            return;
        }

        Vector3 up = Motor.CharacterUp;
        Vector3 probeDirection = moveInput.sqrMagnitude > 0.0001f ? moveInput.normalized : Vector3.ProjectOnPlane(_lastLookRotation * Vector3.forward, up).normalized;
        if (probeDirection.sqrMagnitude < 0.0001f)
        {
            probeDirection = transform.forward;
        }

        Vector3 wallProbeOrigin = transform.position + (up * LedgeMinHeight);
        if (!Physics.Raycast(wallProbeOrigin, probeDirection, out RaycastHit wallHit, LedgeForwardCheckDistance, obstacleMask, QueryTriggerInteraction.Ignore))
        {
            return;
        }

        if (Mathf.Abs(Vector3.Dot(wallHit.normal, up)) > 0.35f)
        {
            return;
        }

        Vector3 topProbeOrigin = wallHit.point + (up * (LedgeMaxHeight + 0.2f)) - (wallHit.normal * 0.2f);
        if (!Physics.Raycast(topProbeOrigin, -up, out RaycastHit topHit, LedgeMaxHeight + 0.4f, obstacleMask, QueryTriggerInteraction.Ignore))
        {
            return;
        }

        float heightFromFeet = topHit.point.y - transform.position.y;
        if (heightFromFeet < LedgeMinHeight || heightFromFeet > LedgeMaxHeight)
        {
            return;
        }

        Vector3 forward = Vector3.ProjectOnPlane(-wallHit.normal, up).normalized;
        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = probeDirection;
        }

        float capsuleHeight = Motor.Capsule != null ? Motor.Capsule.height : 2f;
        Vector3 hangPosition = topHit.point - (forward * LedgeHangForwardOffset) - (up * Mathf.Max(0.5f, capsuleHeight - 0.55f));
        Vector3 exitPosition = topHit.point + (forward * LedgeClimbForwardOffset);
        Quaternion hangRotation = Quaternion.LookRotation(forward, up);

        if (Motor.CharacterOverlap(exitPosition, hangRotation, _parkourOverlaps, Motor.CollidableLayers, QueryTriggerInteraction.Ignore) > 0)
        {
            return;
        }

        _isLedgeHanging = true;
        _ledgeHangPosition = hangPosition;
        _ledgeHangRotation = hangRotation;
        Motor.ForceUnground(0.1f);
    }

    private void StopLedgeHang()
    {
        _isLedgeHanging = false;
        _isClimbingLedge = false;
    }

    private void UpdateLedgeVelocity(ref Vector3 currentVelocity, float deltaTime)
    {
        if (_isClimbingLedge)
        {
            float progress = Mathf.Clamp01((Time.time - _ledgeClimbStartTime) / Mathf.Max(0.01f, LedgeClimbDuration));
            Vector3 targetPosition = Vector3.Lerp(_ledgeClimbStartPosition, _ledgeClimbTargetPosition, progress);
            targetPosition += Motor.CharacterUp * (LedgeClimbArcHeight * Mathf.Sin(progress * Mathf.PI));
            currentVelocity = Motor.GetVelocityForMovePosition(Motor.TransientPosition, targetPosition, deltaTime);

            if (progress >= 1f)
            {
                _isClimbingLedge = false;
                _isLedgeHanging = false;
                Motor.SetRotation(_ledgeHangRotation);
            }

            return;
        }

        currentVelocity = Motor.GetVelocityForMovePosition(Motor.TransientPosition, _ledgeHangPosition, deltaTime);

        if (Time.time <= _jumpRequestExpireTime)
        {
            Vector3 jumpForward = moveInput.sqrMagnitude > 0.0001f ? moveInput.normalized : Vector3.ProjectOnPlane(_ledgeHangRotation * Vector3.forward, Motor.CharacterUp).normalized;
            currentVelocity = (jumpForward * (EffectiveGroundSpeed * 0.8f)) + (Motor.CharacterUp * JumpSpeed);
            StopLedgeHang();
            ConsumeJump();
            Motor.ForceUnground(0.1f);
            return;
        }

        if (_jumpReleasedThisFrame || rawMoveInput.y < -0.35f)
        {
            StopLedgeHang();
            return;
        }

        if (rawMoveInput.y > 0.35f)
        {
            _isClimbingLedge = true;
            _ledgeClimbStartTime = Time.time;
            _ledgeClimbStartPosition = Motor.TransientPosition;
            _ledgeClimbTargetPosition = _ledgeHangPosition + (_ledgeHangRotation * Vector3.forward * LedgeClimbForwardOffset) + (Motor.CharacterUp * 1.1f);
        }
    }

    private bool CanStartTraversalDash(bool isGrounded, out DashStartFailureReason reason)
    {
        if (!IsDashEnabled || DashDuration <= 0f)
        {
            reason = DashStartFailureReason.DashDisabled;
            return false;
        }

        if (_isDashing || _isVaulting || _isLedgeHanging || _isClimbingLedge)
        {
            reason = DashStartFailureReason.AlreadyDashing;
            return false;
        }

        if (Time.time < _lastDashTime + DashCooldown)
        {
            reason = DashStartFailureReason.Cooldown;
            return false;
        }

        if (!isGrounded && _currentAirDashes >= MaxAirDashes)
        {
            reason = DashStartFailureReason.NoAirDashes;
            return false;
        }

        reason = DashStartFailureReason.None;
        return true;
    }

    private bool CanStartDashByState(bool isGrounded, bool combatDash, out DashStartFailureReason reason)
    {
        if (Motor == null)
        {
            reason = DashStartFailureReason.MissingMotor;
            return false;
        }

        if (_isDashing || _isVaulting || _isLedgeHanging || _isClimbingLedge)
        {
            reason = DashStartFailureReason.AlreadyDashing;
            return false;
        }

        if (combatDash)
        {
            if (!HasAbility(TraversalAbility.CombatEvade))
            {
                reason = DashStartFailureReason.DashDisabled;
                return false;
            }

            if (Time.time < _lastDashTime + CombatEvadeCooldown)
            {
                reason = DashStartFailureReason.Cooldown;
                return false;
            }

            reason = DashStartFailureReason.None;
            return true;
        }

        return CanStartTraversalDash(isGrounded, out reason);
    }

    private Vector3 ResolveDashDirection(bool combatDash)
    {
        Vector3 up = Motor.CharacterUp;
        if (combatDash)
        {
            Vector3 combatDirection = BuildWorldDirectionFromInput(rawMoveInput, _lastLookRotation);
            if (combatDirection.sqrMagnitude > 0.0001f)
            {
                return combatDirection.normalized;
            }

            Vector3 cameraForward = Vector3.ProjectOnPlane(_lastLookRotation * Vector3.forward, up).normalized;
            return cameraForward.sqrMagnitude > 0.0001f ? cameraForward : transform.forward;
        }

        if (moveInput.sqrMagnitude > 0.0001f)
        {
            return moveInput.normalized;
        }

        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, up).normalized;
        return forward.sqrMagnitude > 0.0001f ? forward : transform.forward;
    }

    private bool TryResolveDashDistance(Vector3 dashDirection, bool isGrounded, ref float dashDistance, out DashStartFailureReason reason)
    {
        reason = DashStartFailureReason.None;
        if (!UseCapsuleSweepForDash)
        {
            return true;
        }

        LayerMask sweepLayers = obstacleMask.value == 0 ? Motor.CollidableLayers : obstacleMask;
        int hitCount = Motor.CharacterSweep(
            Motor.TransientPosition,
            Motor.TransientRotation,
            dashDirection.normalized,
            dashDistance,
            out RaycastHit closestHit,
            _dashSweepHits,
            sweepLayers,
            QueryTriggerInteraction.Ignore,
            0f);

        if (hitCount <= 0)
        {
            return true;
        }

        float frontDot = Vector3.Dot(-dashDirection.normalized, closestHit.normal.normalized);
        bool lowEdgeNearGround = isGrounded &&
                                 frontDot > 0.05f &&
                                 closestHit.normal.y < 0.95f &&
                                 closestHit.point.y <= (transform.position.y + obstacleMinHeight);
        bool blockingHit = frontDot >= obstacleMinFrontDot || lowEdgeNearGround;
        if (!blockingHit)
        {
            return true;
        }

        float safeDistance = Mathf.Max(0f, closestHit.distance - DashObstacleBuffer);
        if (safeDistance < MinDashDistanceWhenBlocked)
        {
            reason = DashStartFailureReason.BlockedByObstacle;
            return false;
        }

        dashDistance = Mathf.Min(dashDistance, safeDistance);
        return true;
    }

    private void StopDash()
    {
        if (!_isDashing)
        {
            return;
        }

        if (!_isCombatDash)
        {
            _lastTraversalDashEndTime = Time.time;
        }

        _isDashing = false;
        _isCombatDash = false;
        _dashEndTime = float.NegativeInfinity;
        _dashActiveDuration = 0f;
    }

    private float GetDashProgress()
    {
        if (_dashActiveDuration <= 0f)
        {
            return 1f;
        }

        return 1f - ((_dashEndTime - Time.time) / _dashActiveDuration);
    }

    private void RefreshLocomotionState()
    {
        if (_isVaulting)
        {
            _currentLocomotionState = LocomotionState.Vault;
            return;
        }

        if (_isLedgeHanging || _isClimbingLedge)
        {
            _currentLocomotionState = LocomotionState.LedgeHang;
            return;
        }

        if (_isSliding)
        {
            _currentLocomotionState = LocomotionState.Slide;
            return;
        }

        if (_isDashing)
        {
            _currentLocomotionState = LocomotionState.Dash;
            return;
        }

        bool grounded = Motor != null && Motor.GroundingStatus.IsStableOnGround;
        if (!grounded && Time.time <= _wallJumpStateUntil)
        {
            _currentLocomotionState = LocomotionState.WallJump;
            return;
        }

        if (!grounded && HasWallContact && VerticalVelocity < -0.05f && !IsInCombatLocomotion && HasAbility(TraversalAbility.WallJump))
        {
            _currentLocomotionState = LocomotionState.WallSlide;
            return;
        }

        _currentLocomotionState = grounded
            ? (IsInCombatLocomotion ? LocomotionState.CombatGrounded : LocomotionState.TraversalGrounded)
            : (IsInCombatLocomotion ? LocomotionState.CombatAirborne : LocomotionState.TraversalAirborne);
    }

    private static float ApplyDrag(float value, float drag, float deltaTime)
    {
        return value * (1f / (1f + drag * deltaTime));
    }

    private static float EvaluateCurve(AnimationCurve curve, float normalizedProgress)
    {
        return curve != null ? curve.Evaluate(normalizedProgress) : 1f;
    }

    private static Vector3 BuildWorldDirectionFromInput(Vector2 input, Quaternion lookRotation)
    {
        if (input.sqrMagnitude < 0.0001f)
        {
            return Vector3.zero;
        }

        Quaternion yawOnly = Quaternion.Euler(0f, lookRotation.eulerAngles.y, 0f);
        Vector3 world = yawOnly * new Vector3(input.x, 0f, input.y);
        return world.sqrMagnitude > 1f ? world.normalized : world;
    }

    private bool HasAbility(TraversalAbility ability)
    {
        return traversalAbilities == null || traversalAbilities.HasAbility(ability);
    }

    private void ConsumeJump()
    {
        _jumpRequestExpireTime = float.NegativeInfinity;
    }

    private void ClearTransientInputs()
    {
        _jumpReleasedThisFrame = false;
        _slideRequestedThisFrame = false;
    }

    public void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport)
    {
        _currentAirDashes = 0;
    }

    public void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport)
    {
        if (!hitStabilityReport.IsStable)
        {
            _lastWallNormal = hitNormal;
            _lastWallContactTime = Time.time;
        }

        if (!_isDashing)
        {
            return;
        }

        float frontalHit = Vector3.Dot(-_dashDirection.normalized, hitNormal.normalized);
        if (frontalHit > obstacleMinFrontDot)
        {
            if (!_isCombatDash && TryStartVault(_dashDirection, EffectiveDashSpeed, out _))
            {
                return;
            }

            StopDash();
        }
    }

    public void AfterCharacterUpdate(float deltaTime)
    {
        bool grounded = Motor.GroundingStatus.IsStableOnGround;
        if (grounded)
        {
            _lastGroundedTime = Time.time;
            if (!_wasGroundedLastFrame && VerticalVelocity < -0.1f)
            {
                _landingRecoveryUntil = Time.time + LandingRecoveryDuration;
            }
        }

        if (_isLedgeHanging && !_isClimbingLedge)
        {
            Motor.SetPositionAndRotation(_ledgeHangPosition, _ledgeHangRotation);
        }

        _wasGroundedLastFrame = grounded;
        RefreshLocomotionState();
    }

    public void BeforeCharacterUpdate(float deltaTime)
    {
    }

    public bool IsColliderValidForCollisions(Collider coll)
    {
        return true;
    }

    public void OnDiscreteCollisionDetected(Collider hitCollider)
    {
    }

    public void PostGroundingUpdate(float deltaTime)
    {
    }

    public void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, Vector3 atCharacterPosition, Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport)
    {
    }
}
