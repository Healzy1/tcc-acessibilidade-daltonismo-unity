using UnityEngine;

[CreateAssetMenu(
    fileName = "MovementProfile",
    menuName = "Eyelone/Movement Profile",
    order = 10)]
public class MovementProfile : ScriptableObject
{
    [Header("Feature Toggles")]
    public bool EnableDash = true;
    public bool EnableCombat = true;
    public bool EnableCameraZoom = true;

    [Header("Movement Multipliers")]
    [Min(0f)] public float GroundSpeedMultiplier = 1f;
    [Min(0f)] public float AirSpeedMultiplier = 1f;
    [Min(0f)] public float DashSpeedMultiplier = 1f;
    [Min(0f)] public float JumpHeightMultiplier = 1f;

    [Header("Camera")]
    [Min(0.01f)] public float CameraLookSensitivity = 120f;
    [Min(0f)] public float CameraZoomSensitivity = 5f;

    [ContextMenu("Apply Metroidvania Defaults")]
    public void ApplyMetroidvaniaDefaults()
    {
        EnableDash = true;
        EnableCombat = true;
        EnableCameraZoom = true;
        GroundSpeedMultiplier = 1f;
        AirSpeedMultiplier = 1f;
        DashSpeedMultiplier = 1f;
        JumpHeightMultiplier = 1f;
        CameraLookSensitivity = 120f;
        CameraZoomSensitivity = 5f;
    }

    [ContextMenu("Apply TCC Prototype Defaults")]
    public void ApplyTccPrototypeDefaults()
    {
        EnableDash = false;
        EnableCombat = false;
        EnableCameraZoom = true;
        GroundSpeedMultiplier = 1f;
        AirSpeedMultiplier = 1f;
        DashSpeedMultiplier = 0f;
        JumpHeightMultiplier = 1f;
        CameraLookSensitivity = 100f;
        CameraZoomSensitivity = 3f;
    }

    private void OnValidate()
    {
        GroundSpeedMultiplier = Mathf.Max(0f, GroundSpeedMultiplier);
        AirSpeedMultiplier = Mathf.Max(0f, AirSpeedMultiplier);
        DashSpeedMultiplier = Mathf.Max(0f, DashSpeedMultiplier);
        JumpHeightMultiplier = Mathf.Max(0f, JumpHeightMultiplier);
        CameraLookSensitivity = Mathf.Max(0.01f, CameraLookSensitivity);
        CameraZoomSensitivity = Mathf.Max(0f, CameraZoomSensitivity);
    }
}
