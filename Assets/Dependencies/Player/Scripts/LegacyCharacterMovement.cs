using KinematicCharacterController;
using UnityEngine;

namespace Eyelone.LegacyMovement
{
    public enum LegacyDashStartFailureReason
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

    public struct LegacyCharacterMovementInput
    {
        public Vector2 MoveInput;
        public Vector2 RawMoveInput;
        public Quaternion LookRotation;
        public bool WantsToJump;
    }

    [RequireComponent(typeof(KinematicCharacterMotor))]
    public class LegacyCharacterMovement : MonoBehaviour, ICharacterController
    {
        [Header("References")]
        public KinematicCharacterMotor Motor;

        [Header("Profile")]
        [SerializeField] private MovementProfile movementProfile;

        [Header("Sprint")]
        public float SprintSpeedMultiplier = 1.5f;
        private bool _isSprinting;

        [Header("Ground Movement")]
        public float MaxSpeed = 7f;
        public float Acceleration = 60f;
        public float Deceleration = 120f;
        public float RotationSpeed = 10f;
        public float Gravity = 30f;
        public float JumpHeight = 1.5f;
        [Range(0.01f, 0.3f)] public float JumpRequestDuration = 0.1f;

        [Header("Air Movement")]
        public float AirMaxSpeed = 10f;
        public float AirAcceleration = 5f;
        [Min(0f)] public float Drag = 0f;

        [Header("Ground Steering")]
        public float DirectionChangeAccelerationMultiplier = 2f;
        [Range(-1f, 1f)] public float SharpTurnDotThreshold = 0.25f;

        [Header("Air Control")]
        [Range(0f, 1f)] public float AirControl = 0.8f;

        [Header("Dash Settings")]
        public float DashSpeed = 14f;
        public float DashDuration = 0.2f;
        public float DashCooldown = 0.8f;
        public int MaxAirDashes = 1;
        public bool LockDirectionDuringDash = true;
        public bool InvincibleDuringDash = true;

        [Header("Dash Collision")]
        public bool UseCapsuleSweepForDash = true;
        [Min(0f)] public float MinDashDistanceWhenBlocked = 0.35f;
        [Min(0f)] public float DashObstacleBuffer = 0.03f;
        public LayerMask obstacleMask = Physics.DefaultRaycastLayers;
        [Range(0f, 1f)] public float obstacleMinFrontDot = 0.35f;
        [Min(0.1f)] public float obstacleMinHeight = 1.0f;

        [Header("Jump Momentum")]
        [Range(0f, 2f)] public float JumpMomentumCarry = 1f;
        public bool EnableJumpMomentum = true;
        public float SprintJumpMomentumMultiplier = 1.2f;
        public float JumpMomentumDrag = 0.5f;
        public float JumpMomentumTurnSpeedDegrees = 360f;
        public AnimationCurve JumpMomentumControlCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Range(0f, 1f)] public float MaxJumpMomentumControlInfluence = 0.6f;

        [Header("Dash Jump Boost")]
        public float DashJumpHeightMultiplier = 1.25f;
        public float DashJumpBoostWindow = 0.2f;

        [Header("Dash Jump Momentum")]
        public float DashJumpMomentumMultiplier = 1.5f;
        public float DashJumpMomentumDrag = 0.5f;

        [Header("Dash Jump Air Control")]
        public bool UseDashCurveForAirControl = true;
        public AnimationCurve DashJumpAirControlCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Range(0f, 1f)] public float MaxDashJumpAirControl = 0.6f;

        [Header("Dash Control")]
        public AnimationCurve DashControlCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Range(0f, 1f)] public float MaxDashControlInfluence = 0.5f;
        public float DashTurnSpeedDegrees = 720f;
        public float DashJumpTurnSpeedDegrees = 360f;
        public bool LockDashJumpInputToDashStartYaw = true;

        [Header("Air Dash Momentum")]
        [Range(0f, 1f)] public float AirDashMomentumCarry = 0.5f;
        [Range(0f, 1f)] public float AirDashVerticalCarry = 0.15f;

        [Header("Dash Rotation")]
        public float DashRotationSpeed = 10f;
        public float MaxDashRotationMultiplier = 3f;
        public bool UseDashCurveForRotation = true;

        private readonly RaycastHit[] _dashSweepHits = new RaycastHit[KinematicCharacterMotor.MaxHitsBudget];

        private bool _isDashing;
        private float _dashEndTime;
        private float _dashActiveDuration;
        private float _lastDashTime;
        private float _lastDashEndTime = float.NegativeInfinity;
        private Vector3 _dashDirection;
        private int _currentAirDashes;
        private bool _dashStartedOnGround;
        private Vector3 _dashJumpMomentum;
        private bool _hasDashMomentum;
        private float _dashJumpStartTime;
        private Vector3 _jumpMomentum;
        private bool _hasJumpMomentum;
        private float _jumpMomentumStartTime;
        private float _jumpMomentumDuration;
        private float jumpRequestExpireTime;
        private Vector3 moveInput;
        private Vector2 rawMoveInput;
        private Quaternion _lastLookRotation = Quaternion.identity;
        private Quaternion _dashJumpReferenceLookRotation = Quaternion.identity;
        private Vector3 _lastKnownVelocity;
        private Vector3 _dashInheritedVelocity;
        private float _dashStartVerticalVelocity;
        private LegacyDashStartFailureReason _lastDashFailureReason = LegacyDashStartFailureReason.None;

        public bool IsDashing => _isDashing;
        public bool CanDash => CanStartDashByState(Motor != null && Motor.GroundingStatus.IsStableOnGround, out _);
        public LegacyDashStartFailureReason LastDashFailureReason => _lastDashFailureReason;
        public MovementProfile MovementProfile => movementProfile;
        public float EffectiveGroundSpeedValue => EffectiveGroundSpeed;
        public float EffectiveGroundSprintSpeedValue => EffectiveGroundSpeed * SprintSpeedMultiplier;
        public float EffectiveAirSpeedValue => EffectiveAirSpeed;
        public float EffectiveDashSpeedValue => EffectiveDashSpeed;
        public float EffectiveJumpHeightValue => EffectiveJumpHeight;
        public float EffectiveJumpSpeedValue => Mathf.Sqrt(2f * Gravity * EffectiveJumpHeight);
        public int RemainingAirDashes => Mathf.Max(0, MaxAirDashes - _currentAirDashes);

        private float EffectiveGroundSpeed => MaxSpeed * (movementProfile != null ? movementProfile.GroundSpeedMultiplier : 1f);
        private float EffectiveAirSpeed => AirMaxSpeed * (movementProfile != null ? movementProfile.AirSpeedMultiplier : 1f);
        private float EffectiveDashSpeed => DashSpeed * (movementProfile != null ? movementProfile.DashSpeedMultiplier : 1f);
        private float EffectiveJumpHeight => JumpHeight * (movementProfile != null ? movementProfile.JumpHeightMultiplier : 1f);
        private bool IsDashEnabled => movementProfile == null || movementProfile.EnableDash;

        private void Awake()
        {
            if (Motor == null)
            {
                Motor = GetComponent<KinematicCharacterMotor>();
            }

            if (Motor == null)
            {
                Debug.LogError("LegacyCharacterMovement requires a valid KinematicCharacterMotor reference.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (Motor == null)
            {
                Motor = GetComponent<KinematicCharacterMotor>();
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

        public void SetInput(in LegacyCharacterMovementInput input)
        {
            _lastLookRotation = input.LookRotation;
            rawMoveInput = input.RawMoveInput.sqrMagnitude > 0f ? input.RawMoveInput : input.MoveInput;
            moveInput = BuildWorldDirectionFromInput(rawMoveInput, _lastLookRotation);

            if (input.WantsToJump)
            {
                jumpRequestExpireTime = Time.time + JumpRequestDuration;
                if (_isDashing && _dashStartedOnGround)
                {
                    StopDash();
                }
            }
        }

        public void SetSprinting(bool isSprinting)
        {
            _isSprinting = isSprinting;
        }

        public void ResetMovementState()
        {
            _isSprinting = false;
            _isDashing = false;
            _dashEndTime = float.NegativeInfinity;
            _dashActiveDuration = 0f;
            _lastDashTime = float.NegativeInfinity;
            _lastDashEndTime = float.NegativeInfinity;
            _dashDirection = Vector3.zero;
            _currentAirDashes = 0;
            _dashStartedOnGround = false;
            _dashJumpMomentum = Vector3.zero;
            _hasDashMomentum = false;
            _dashJumpStartTime = float.NegativeInfinity;
            _jumpMomentum = Vector3.zero;
            _hasJumpMomentum = false;
            _jumpMomentumStartTime = float.NegativeInfinity;
            _jumpMomentumDuration = 0f;
            jumpRequestExpireTime = float.NegativeInfinity;
            moveInput = Vector3.zero;
            rawMoveInput = Vector2.zero;
            _dashJumpReferenceLookRotation = Quaternion.identity;
            _lastKnownVelocity = Vector3.zero;
            _dashInheritedVelocity = Vector3.zero;
            _dashStartVerticalVelocity = 0f;
            _lastDashFailureReason = LegacyDashStartFailureReason.None;

            if (Motor != null)
            {
                Motor.BaseVelocity = Vector3.zero;
            }
        }

        public void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            if (_isDashing)
            {
                float dashProgress = GetDashProgress();
                float rotationFactor = UseDashCurveForRotation ? DashControlCurve.Evaluate(dashProgress) : dashProgress;
                Quaternion targetRotation = Quaternion.LookRotation(_dashDirection);
                float rotationSpeed = DashRotationSpeed * (1f + (MaxDashRotationMultiplier - 1f) * rotationFactor);
                currentRotation = Quaternion.Slerp(currentRotation, targetRotation, rotationSpeed * deltaTime);
                return;
            }

            if (_hasDashMomentum && !Motor.GroundingStatus.IsStableOnGround)
            {
                float airTime = Time.time - _dashJumpStartTime;
                float progress = Mathf.Clamp01(airTime / Mathf.Max(0.01f, DashDuration));
                Vector3 direction = _dashJumpMomentum.sqrMagnitude > 0.0001f ? _dashJumpMomentum.normalized : Motor.CharacterForward;
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                float rotationSpeed = DashRotationSpeed * (1f + (MaxDashRotationMultiplier - 1f) * progress);
                currentRotation = Quaternion.Slerp(currentRotation, targetRotation, rotationSpeed * deltaTime);
                return;
            }

            if (moveInput.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveInput);
                currentRotation = Quaternion.Slerp(currentRotation, targetRotation, RotationSpeed * deltaTime);
            }
        }

        public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            if (Motor == null)
            {
                return;
            }

            bool isGrounded = Motor.GroundingStatus.IsStableOnGround;

            if (_isDashing)
            {
                if (Time.time >= _dashEndTime)
                {
                    StopDash();
                }
                else
                {
                    float dashProgress = GetDashProgress();
                    Vector3 dashVelocityDirection = _dashDirection;

                    if (!LockDirectionDuringDash && moveInput.sqrMagnitude > 0.0001f)
                    {
                        float controlFactor = DashControlCurve.Evaluate(dashProgress) * MaxDashControlInfluence;
                        float maxRadians = Mathf.Deg2Rad * DashTurnSpeedDegrees * controlFactor * deltaTime;
                        dashVelocityDirection = Vector3.RotateTowards(_dashDirection, moveInput.normalized, maxRadians, 0f).normalized;
                        _dashDirection = dashVelocityDirection;
                    }

                    Vector3 dashVelocity = dashVelocityDirection * EffectiveDashSpeed + _dashInheritedVelocity;
                    currentVelocity.x = dashVelocity.x;
                    currentVelocity.z = dashVelocity.z;
                    currentVelocity.y = _dashStartedOnGround ? 0f : (_dashStartVerticalVelocity * AirDashVerticalCarry);
                    _lastKnownVelocity = currentVelocity;
                    return;
                }
            }

            if (Time.time < jumpRequestExpireTime)
            {
                if (isGrounded)
                {
                    bool dashBoostActive = IsDashBoostActive();
                    float jumpHeight = EffectiveJumpHeight;
                    if (dashBoostActive)
                    {
                        jumpHeight *= DashJumpHeightMultiplier;
                    }

                    float jumpSpeed = Mathf.Sqrt(2f * Gravity * jumpHeight);
                    currentVelocity.y = jumpSpeed;

                    if (EnableJumpMomentum && !dashBoostActive)
                    {
                        Vector3 currentHorizontal = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
                        if (currentHorizontal.sqrMagnitude > 0.0001f)
                        {
                            float sprintMultiplier = _isSprinting ? SprintJumpMomentumMultiplier : 1f;
                            _jumpMomentum = currentHorizontal * JumpMomentumCarry * sprintMultiplier;
                            _hasJumpMomentum = true;
                            _jumpMomentumStartTime = Time.time;
                            _jumpMomentumDuration = Mathf.Max(0.01f, (2f * jumpSpeed) / Gravity);
                        }
                        else
                        {
                            _hasJumpMomentum = false;
                            _jumpMomentumDuration = 0f;
                        }
                    }
                    else
                    {
                        _hasJumpMomentum = false;
                        _jumpMomentumDuration = 0f;
                    }

                    if (dashBoostActive)
                    {
                        _dashJumpStartTime = Time.time;
                        Vector3 momentumDirection = _dashJumpMomentum.sqrMagnitude > 0.0001f ? _dashJumpMomentum.normalized : Motor.CharacterForward;
                        _dashJumpMomentum = momentumDirection * (EffectiveDashSpeed * DashJumpMomentumMultiplier);
                        _dashJumpReferenceLookRotation = Quaternion.Euler(0f, _lastLookRotation.eulerAngles.y, 0f);
                        currentVelocity.x = _dashJumpMomentum.x;
                        currentVelocity.z = _dashJumpMomentum.z;
                        _hasDashMomentum = true;
                        _currentAirDashes = MaxAirDashes;
                    }
                    else
                    {
                        _hasDashMomentum = false;
                    }

                    jumpRequestExpireTime = 0f;
                    Motor.ForceUnground();
                    isGrounded = false;
                }
                else
                {
                    jumpRequestExpireTime = 0f;
                }
            }

            if (isGrounded)
            {
                _hasJumpMomentum = false;
                _jumpMomentumDuration = 0f;

                float maxSpeed = EffectiveGroundSpeed;
                if (_isSprinting)
                {
                    maxSpeed *= SprintSpeedMultiplier;
                }

                Vector3 targetVelocity = moveInput * maxSpeed;
                float acceleration = moveInput.sqrMagnitude > 0.01f ? Acceleration : Deceleration;
                Vector3 horizontalVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
                if (moveInput.sqrMagnitude > 0.01f && horizontalVelocity.sqrMagnitude > 0.01f)
                {
                    float directionDot = Vector3.Dot(horizontalVelocity.normalized, targetVelocity.normalized);
                    if (directionDot < SharpTurnDotThreshold)
                    {
                        acceleration *= DirectionChangeAccelerationMultiplier;
                    }
                }

                currentVelocity = Vector3.MoveTowards(currentVelocity, targetVelocity, acceleration * deltaTime);

                if (moveInput.sqrMagnitude < 0.01f)
                {
                    Vector3 horizontal = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
                    if (horizontal.sqrMagnitude < 0.01f)
                    {
                        currentVelocity.x = 0f;
                        currentVelocity.z = 0f;
                    }
                }

                _lastKnownVelocity = currentVelocity;
                return;
            }

            currentVelocity.y -= Gravity * deltaTime;

            if (_hasDashMomentum)
            {
                float airTime = Time.time - _dashJumpStartTime;
                float normalizedProgress = Mathf.Clamp01(airTime / Mathf.Max(0.01f, DashDuration));
                Quaternion referenceLook = LockDashJumpInputToDashStartYaw ? _dashJumpReferenceLookRotation : _lastLookRotation;
                float controlInfluence = UseDashCurveForAirControl
                    ? EvaluateControlInfluence(DashControlCurve, normalizedProgress, MaxDashControlInfluence)
                    : EvaluateControlInfluence(DashJumpAirControlCurve, normalizedProgress, MaxDashJumpAirControl);

                ApplyAirMomentum(ref currentVelocity, ref _dashJumpMomentum, referenceLook, DashJumpTurnSpeedDegrees, DashJumpMomentumDrag, controlInfluence, deltaTime);
            }
            else if (_hasJumpMomentum)
            {
                float airTime = Time.time - _jumpMomentumStartTime;
                float duration = Mathf.Max(0.01f, _jumpMomentumDuration);
                float normalizedProgress = Mathf.Clamp01(airTime / duration);
                float controlInfluence = EvaluateControlInfluence(JumpMomentumControlCurve, normalizedProgress, MaxJumpMomentumControlInfluence);

                ApplyAirMomentum(ref currentVelocity, ref _jumpMomentum, _lastLookRotation, JumpMomentumTurnSpeedDegrees, JumpMomentumDrag, controlInfluence, deltaTime);
            }
            else
            {
                Vector3 desiredVelocity = moveInput * EffectiveAirSpeed;
                Vector3 horizontal = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
                Vector3 targetHorizontal = Vector3.Lerp(horizontal, desiredVelocity, AirControl * AirAcceleration * deltaTime);
                currentVelocity.x = targetHorizontal.x;
                currentVelocity.z = targetHorizontal.z;
            }

            currentVelocity.x = ApplyDrag(currentVelocity.x, Drag, deltaTime);
            currentVelocity.z = ApplyDrag(currentVelocity.z, Drag, deltaTime);
            _lastKnownVelocity = currentVelocity;
        }

        public bool TryStartDash(out LegacyDashStartFailureReason failureReason)
        {
            failureReason = LegacyDashStartFailureReason.None;
            if (Motor == null)
            {
                failureReason = LegacyDashStartFailureReason.MissingMotor;
                _lastDashFailureReason = failureReason;
                return false;
            }

            bool isGrounded = Motor.GroundingStatus.IsStableOnGround;
            if (!CanStartDashByState(isGrounded, out failureReason))
            {
                _lastDashFailureReason = failureReason;
                return false;
            }

            Vector3 dashDirection = moveInput.sqrMagnitude > 0.0001f ? moveInput.normalized : Motor.CharacterForward;
            if (dashDirection.sqrMagnitude < 0.0001f)
            {
                dashDirection = transform.forward;
            }

            if (dashDirection.sqrMagnitude < 0.0001f)
            {
                failureReason = LegacyDashStartFailureReason.InvalidDirection;
                _lastDashFailureReason = failureReason;
                return false;
            }

            float dashDistance = EffectiveDashSpeed * DashDuration;
            if (!TryResolveDashDistance(dashDirection, isGrounded, ref dashDistance, out failureReason))
            {
                _lastDashFailureReason = failureReason;
                return false;
            }

            _dashActiveDuration = Mathf.Max(0.01f, dashDistance / Mathf.Max(0.01f, EffectiveDashSpeed));
            _isDashing = true;
            _dashEndTime = Time.time + _dashActiveDuration;
            _lastDashTime = Time.time;
            _dashStartedOnGround = isGrounded;
            _dashDirection = dashDirection;
            _dashStartVerticalVelocity = _lastKnownVelocity.y;
            _dashJumpMomentum = _dashDirection * EffectiveDashSpeed;
            _hasDashMomentum = false;
            _dashJumpReferenceLookRotation = Quaternion.Euler(0f, _lastLookRotation.eulerAngles.y, 0f);

            if (isGrounded)
            {
                _currentAirDashes = 0;
                _dashInheritedVelocity = Vector3.zero;
            }
            else
            {
                _currentAirDashes++;
                _dashInheritedVelocity = new Vector3(_lastKnownVelocity.x, 0f, _lastKnownVelocity.z) * AirDashMomentumCarry;
            }

            Motor.SetRotation(Quaternion.LookRotation(_dashDirection));
            _lastDashFailureReason = LegacyDashStartFailureReason.None;
            return true;
        }

        public bool IsInvincible()
        {
            return InvincibleDuringDash && _isDashing;
        }

        private bool CanStartDashByState(bool isGrounded, out LegacyDashStartFailureReason reason)
        {
            if (!IsDashEnabled || DashDuration <= 0f)
            {
                reason = LegacyDashStartFailureReason.DashDisabled;
                return false;
            }

            if (_isDashing)
            {
                reason = LegacyDashStartFailureReason.AlreadyDashing;
                return false;
            }

            if (Time.time < _lastDashTime + DashCooldown)
            {
                reason = LegacyDashStartFailureReason.Cooldown;
                return false;
            }

            if (!isGrounded && _currentAirDashes >= MaxAirDashes)
            {
                reason = LegacyDashStartFailureReason.NoAirDashes;
                return false;
            }

            reason = LegacyDashStartFailureReason.None;
            return true;
        }

        private bool TryResolveDashDistance(Vector3 dashDirection, bool isGrounded, ref float dashDistance, out LegacyDashStartFailureReason reason)
        {
            reason = LegacyDashStartFailureReason.None;
            if (!UseCapsuleSweepForDash)
            {
                return true;
            }

            LayerMask sweepLayers = obstacleMask.value == 0 ? Motor.CollidableLayers : obstacleMask;
            int hitCount = Motor.CharacterSweep(Motor.TransientPosition, Motor.TransientRotation, dashDirection.normalized, dashDistance, out RaycastHit closestHit, _dashSweepHits, sweepLayers, QueryTriggerInteraction.Ignore, 0f);
            if (hitCount <= 0)
            {
                return true;
            }

            float frontDot = Vector3.Dot(-dashDirection.normalized, closestHit.normal.normalized);
            bool lowEdgeNearGround = isGrounded && frontDot > 0.05f && closestHit.normal.y < 0.95f && closestHit.point.y <= (transform.position.y + obstacleMinHeight);
            bool blockingHit = frontDot >= obstacleMinFrontDot || lowEdgeNearGround;
            if (!blockingHit)
            {
                return true;
            }

            float safeDistance = Mathf.Max(0f, closestHit.distance - DashObstacleBuffer);
            if (safeDistance < MinDashDistanceWhenBlocked)
            {
                reason = LegacyDashStartFailureReason.BlockedByObstacle;
                return false;
            }

            dashDistance = Mathf.Min(dashDistance, safeDistance);
            return true;
        }

        private bool IsDashBoostActive()
        {
            return DashJumpBoostWindow > 0f && !float.IsNegativeInfinity(_lastDashEndTime) && Time.time <= _lastDashEndTime + DashJumpBoostWindow;
        }

        private float GetDashProgress()
        {
            return 1f - ((_dashEndTime - Time.time) / Mathf.Max(0.01f, _dashActiveDuration));
        }

        private void StopDash()
        {
            if (!_isDashing)
            {
                return;
            }

            _isDashing = false;
            _lastDashEndTime = Time.time;
            _dashInheritedVelocity = Vector3.zero;
            _dashActiveDuration = DashDuration;
        }

        private static float ApplyDrag(float v, float drag, float deltaTime)
        {
            return v * (1f / (1f + drag * deltaTime));
        }

        private static float EvaluateControlInfluence(AnimationCurve curve, float normalizedProgress, float maxInfluence)
        {
            float curveValue = curve != null ? curve.Evaluate(normalizedProgress) : 1f;
            return Mathf.Clamp01(curveValue * maxInfluence);
        }

        private void ApplyAirMomentum(ref Vector3 currentVelocity, ref Vector3 momentum, Quaternion referenceLook, float turnSpeedDegrees, float momentumDrag, float controlInfluence, float deltaTime)
        {
            Vector3 desiredDirection = BuildWorldDirectionFromInput(rawMoveInput, referenceLook);
            if (desiredDirection.sqrMagnitude < 0.0001f)
            {
                desiredDirection = moveInput.sqrMagnitude > 0.0001f ? moveInput.normalized : Motor.CharacterForward;
            }

            Vector3 horizontalVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
            if (horizontalVelocity.sqrMagnitude < 0.0001f)
            {
                horizontalVelocity = momentum;
            }

            if (horizontalVelocity.sqrMagnitude < 0.0001f)
            {
                horizontalVelocity = desiredDirection;
            }

            float maxRadians = Mathf.Deg2Rad * turnSpeedDegrees * controlInfluence * deltaTime;
            Vector3 steeredDirection = Vector3.RotateTowards(horizontalVelocity.normalized, desiredDirection, maxRadians, 0f).normalized;
            float speed = ApplyDrag(horizontalVelocity.magnitude, momentumDrag, deltaTime);
            momentum = steeredDirection * speed;
            currentVelocity.x = momentum.x;
            currentVelocity.z = momentum.z;
        }

        private static Vector3 BuildWorldDirectionFromInput(Vector2 input, Quaternion lookRotation)
        {
            if (input.sqrMagnitude < 0.0001f)
            {
                return Vector3.zero;
            }

            Quaternion yawOnly = Quaternion.Euler(0f, lookRotation.eulerAngles.y, 0f);
            Vector3 world = yawOnly * new Vector3(input.x, 0f, input.y);
            if (world.sqrMagnitude > 1f)
            {
                world.Normalize();
            }

            return world;
        }

        public void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport)
        {
            _hasDashMomentum = false;
            _hasJumpMomentum = false;
            _currentAirDashes = 0;
            _dashJumpStartTime = 0f;
            _jumpMomentumStartTime = 0f;
            _jumpMomentumDuration = 0f;
        }

        public void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport)
        {
            if (_isDashing)
            {
                float frontalHit = Vector3.Dot(-_dashDirection.normalized, hitNormal.normalized);
                if (frontalHit > obstacleMinFrontDot)
                {
                    StopDash();
                }
            }
        }

        public void AfterCharacterUpdate(float deltaTime) { }
        public void BeforeCharacterUpdate(float deltaTime) { }
        public bool IsColliderValidForCollisions(Collider coll) => true;
        public void OnDiscreteCollisionDetected(Collider hitCollider) { }
        public void PostGroundingUpdate(float deltaTime) { }
        public void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, Vector3 atCharacterPosition, Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport) { }
    }
}
