using Cinemachine;
using UnityEngine;

namespace Eyelone.LegacyMovement
{
    public class LegacyCameraController : MonoBehaviour
    {
        public LegacyCharacterMovement CharacterMovement;
        public Transform CameraTarget;
        public float TargetHeight = 1f;
        public Vector3 TargetOffset = Vector3.zero;
        public Vector2 XRotationRange = new Vector2(-70f, 70f);
        public CinemachineVirtualCamera VirtualCamera;

        [Header("Profile")]
        [SerializeField] private MovementProfile movementProfile;

        [Header("Look Settings")]
        [Min(0.01f)] public float LookSensitivity = 120f;
        public bool ScaleLookByDeltaTime = true;

        [Header("Zoom Settings")]
        public float DefaultDistance = 3f;
        public float MinDistance = 2f;
        public float MaxDistance = 5f;
        public float ScrollSensitivity = 5f;
        public float ZoomSmoothTime = 0.2f;

        private Vector2 targetLook;
        private float currentDistance;
        private float desiredDistance;
        private float zoomVelocity;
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
            ApplyZoomImmediate();
        }

        private void OnEnable()
        {
            CacheFollowComponent();
            ApplyZoomImmediate();
        }

        private void OnValidate()
        {
            LookSensitivity = Mathf.Max(0.01f, LookSensitivity);
            ScrollSensitivity = Mathf.Max(0f, ScrollSensitivity);
            ZoomSmoothTime = Mathf.Max(0.01f, ZoomSmoothTime);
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
        }

        private void LateUpdate()
        {
            if (CharacterMovement == null || CameraTarget == null)
            {
                return;
            }

            Vector3 targetPosition = CharacterMovement.transform.position + Vector3.up * TargetHeight;
            Quaternion yawRotation = Quaternion.Euler(0f, targetLook.y, 0f);
            targetPosition += yawRotation * TargetOffset;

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

            CharacterMovement = newTarget.GetComponent<LegacyCharacterMovement>();
            targetLook.y = newTarget.eulerAngles.y;
            targetLook.x = 10f;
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
}
