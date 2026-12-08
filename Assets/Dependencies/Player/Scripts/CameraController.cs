using Cinemachine;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    public CharacterMovement CharacterMovement;
    public Transform CameraTarget;
    public float TargetHeight = 1f;
    public Vector3 TargetOffset = Vector3.zero;
    public Vector2 XRotationRange = new Vector2(-70f, 70f);
    public CinemachineVirtualCamera VirtualCamera;

    [Header("Profile")]
    [SerializeField] private MovementProfile movementProfile;

    [Header("Look")]
    [Min(0.01f)] public float LookSensitivity = 120f;
    public bool ScaleLookByDeltaTime = true;

    [Header("Zoom")]
    public float DefaultDistance = 3f;
    public float MinDistance = 2f;
    public float MaxDistance = 5f;
    public float ScrollSensitivity = 5f;
    public float ZoomSmoothTime = 0.2f;

    [Header("Parkour Feedback")]
    public float BaseFieldOfView = 60f;
    public float SpeedFovBonus = 3f;
    public float DashFovBonus = 4f;
    public float VaultFovBonus = 3f;
    public float CombatFovBonus = 1.5f;
    public float FovSmoothTime = 0.18f;
    public float DutchAmount = 4f;
    public float DutchSmoothTime = 0.12f;
    public float LookAheadDistance = 0.6f;
    public float LookAheadSmoothTime = 0.1f;
    public float LandingDropDistance = 0.15f;

    private Vector2 targetLook;
    private float currentDistance;
    private float desiredDistance;
    private float zoomVelocity;
    private float currentFov;
    private float fovVelocity;
    private float currentDutch;
    private float dutchVelocity;
    private Vector3 currentLookAhead;
    private Vector3 lookAheadVelocity;
    private Cinemachine3rdPersonFollow followComponent;

    public Quaternion LookRotation => CameraTarget != null ? CameraTarget.rotation : Quaternion.identity;
    public MovementProfile MovementProfile => movementProfile;
    public float EffectiveLookSensitivity => ActiveLookSensitivity;
    public float EffectiveZoomSensitivity => ActiveZoomSensitivity;
    public bool ZoomEnabled => IsZoomEnabled;
    public float CurrentDistance => currentDistance;
    public float DesiredDistance => desiredDistance;

    private float ActiveLookSensitivity => movementProfile != null ? movementProfile.CameraLookSensitivity : LookSensitivity;
    private float ActiveZoomSensitivity => movementProfile != null ? movementProfile.CameraZoomSensitivity : ScrollSensitivity;
    private bool IsZoomEnabled => movementProfile == null || movementProfile.EnableCameraZoom;

    private void Awake()
    {
        CacheFollowComponent();
        EnsureDistanceRange();
        currentDistance = DefaultDistance;
        desiredDistance = DefaultDistance;
        currentFov = BaseFieldOfView;
        ApplyZoomImmediate();
        ApplyLensImmediate();
    }

    private void OnEnable()
    {
        CacheFollowComponent();
        ApplyZoomImmediate();
        ApplyLensImmediate();
    }

    private void OnValidate()
    {
        LookSensitivity = Mathf.Max(0.01f, LookSensitivity);
        ScrollSensitivity = Mathf.Max(0f, ScrollSensitivity);
        ZoomSmoothTime = Mathf.Max(0.01f, ZoomSmoothTime);
        BaseFieldOfView = Mathf.Max(1f, BaseFieldOfView);
        FovSmoothTime = Mathf.Max(0.01f, FovSmoothTime);
        DutchSmoothTime = Mathf.Max(0.01f, DutchSmoothTime);
        LookAheadSmoothTime = Mathf.Max(0.01f, LookAheadSmoothTime);
        EnsureDistanceRange();
    }

    private void Update()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        HandleZoomInput();
        ApplyZoom();
        ApplyLensFeedback();
    }

    private void LateUpdate()
    {
        if (CharacterMovement == null || CameraTarget == null)
        {
            return;
        }

        Vector3 velocity = CharacterMovement.PlanarVelocity;
        Vector3 planarLookAhead = velocity.sqrMagnitude > 0.0001f ? velocity.normalized * Mathf.Min(LookAheadDistance, velocity.magnitude * 0.04f) : Vector3.zero;
        currentLookAhead = Vector3.SmoothDamp(currentLookAhead, planarLookAhead, ref lookAheadVelocity, LookAheadSmoothTime);

        Vector3 landingOffset = Vector3.down * (CharacterMovement.LandingRecoveryNormalized * LandingDropDistance);
        Vector3 targetPosition = CharacterMovement.transform.position + Vector3.up * TargetHeight;
        Quaternion yawRotation = Quaternion.Euler(0f, targetLook.y, 0f);
        targetPosition += yawRotation * TargetOffset;
        targetPosition += currentLookAhead + landingOffset;

        CameraTarget.position = targetPosition;
        CameraTarget.rotation = Quaternion.Euler(targetLook.x, targetLook.y, 0f);
    }

    public void IncrementLookRotation(Vector2 lookDelta)
    {
        IncrementLookRotation(lookDelta, Time.deltaTime);
    }

    public void IncrementLookRotation(Vector2 lookDelta, float deltaTime)
    {
        float frameScale = ScaleLookByDeltaTime ? Mathf.Max(0f, deltaTime) : 1f;
        targetLook += lookDelta * ActiveLookSensitivity * frameScale;
        targetLook.x = Mathf.Clamp(targetLook.x, XRotationRange.x, XRotationRange.y);
    }

    public void ResetCameraForNewTarget(Transform newTarget)
    {
        if (newTarget == null)
        {
            return;
        }

        CharacterMovement = newTarget.GetComponent<CharacterMovement>();
        targetLook.y = newTarget.eulerAngles.y;
        targetLook.x = 10f;
    }

    public void SetTargetOffset(float x, float y, float z)
    {
        TargetOffset = new Vector3(x, y, z);
    }

    private void HandleZoomInput()
    {
        if (!IsZoomEnabled)
        {
            desiredDistance = DefaultDistance;
            return;
        }

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > Mathf.Epsilon)
        {
            desiredDistance -= scroll * ActiveZoomSensitivity;
            desiredDistance = Mathf.Clamp(desiredDistance, MinDistance, MaxDistance);
        }
    }

    private void ApplyZoom()
    {
        if (followComponent == null)
        {
            CacheFollowComponent();
        }

        if (followComponent == null)
        {
            return;
        }

        currentDistance = Mathf.SmoothDamp(currentDistance, desiredDistance, ref zoomVelocity, ZoomSmoothTime);
        followComponent.CameraDistance = currentDistance;
    }

    private void ApplyLensFeedback()
    {
        if (VirtualCamera == null || CharacterMovement == null)
        {
            return;
        }

        float targetFov = BaseFieldOfView;
        float normalizedSpeed = Mathf.Clamp01(CharacterMovement.PlanarVelocity.magnitude / Mathf.Max(0.01f, CharacterMovement.EffectiveGroundSpeedValue));
        targetFov += normalizedSpeed * SpeedFovBonus;

        switch (CharacterMovement.CurrentLocomotionState)
        {
            case LocomotionState.Dash:
                targetFov += DashFovBonus;
                break;
            case LocomotionState.Vault:
                targetFov += VaultFovBonus;
                break;
        }

        if (CharacterMovement.IsInCombatLocomotion)
        {
            targetFov += CombatFovBonus;
        }

        currentFov = Mathf.SmoothDamp(currentFov, targetFov, ref fovVelocity, FovSmoothTime);
        LensSettings lens = VirtualCamera.m_Lens;
        lens.FieldOfView = currentFov;

        float targetDutch = 0f;
        if (CharacterMovement.CurrentLocomotionState == LocomotionState.Dash)
        {
            Vector3 localVelocity = CharacterMovement.transform.InverseTransformDirection(CharacterMovement.PlanarVelocity);
            targetDutch = Mathf.Clamp(localVelocity.x, -1f, 1f) * -DutchAmount;
        }

        currentDutch = Mathf.SmoothDamp(currentDutch, targetDutch, ref dutchVelocity, DutchSmoothTime);
        lens.Dutch = currentDutch;
        VirtualCamera.m_Lens = lens;
    }

    private void ApplyZoomImmediate()
    {
        if (followComponent == null)
        {
            return;
        }

        currentDistance = Mathf.Clamp(DefaultDistance, MinDistance, MaxDistance);
        desiredDistance = currentDistance;
        followComponent.CameraDistance = currentDistance;
    }

    private void ApplyLensImmediate()
    {
        if (VirtualCamera == null)
        {
            return;
        }

        LensSettings lens = VirtualCamera.m_Lens;
        lens.FieldOfView = BaseFieldOfView;
        lens.Dutch = 0f;
        VirtualCamera.m_Lens = lens;
    }

    private void CacheFollowComponent()
    {
        if (VirtualCamera == null)
        {
            followComponent = null;
            return;
        }

        followComponent = VirtualCamera.GetCinemachineComponent<Cinemachine3rdPersonFollow>();
        if (followComponent == null)
        {
            followComponent = VirtualCamera.AddCinemachineComponent<Cinemachine3rdPersonFollow>();
        }
    }

    private void EnsureDistanceRange()
    {
        MinDistance = Mathf.Max(0.1f, MinDistance);
        MaxDistance = Mathf.Max(MinDistance, MaxDistance);
        DefaultDistance = Mathf.Clamp(DefaultDistance, MinDistance, MaxDistance);
    }
}
