using Eyelone.LegacyMovement;
using UnityEngine;

public enum PlayerMovementPreset
{
    Parkour,
    Legacy
}

public class PlayerMovementPresetSelector : MonoBehaviour
{
    [Header("Preset")]
    [SerializeField] private PlayerMovementPreset preset = PlayerMovementPreset.Parkour;

    [Header("Parkour Stack")]
    [SerializeField] private CharacterMovement parkourCharacterMovement;
    [SerializeField] private PlayerController parkourPlayerController;
    [SerializeField] private CameraController parkourCameraController;
    [SerializeField] private TraversalAbilities parkourTraversalAbilities;

    [Header("Legacy Stack")]
    [SerializeField] private LegacyCharacterMovement legacyCharacterMovement;
    [SerializeField] private LegacyPlayerController legacyPlayerController;
    [SerializeField] private LegacyCameraController legacyCameraController;

    public PlayerMovementPreset Preset => preset;

    private void Reset()
    {
        parkourCharacterMovement = GetComponent<CharacterMovement>();
        parkourPlayerController = GetComponent<PlayerController>();
        parkourTraversalAbilities = GetComponent<TraversalAbilities>();
        legacyCharacterMovement = GetComponent<LegacyCharacterMovement>();
        legacyPlayerController = GetComponent<LegacyPlayerController>();
    }

    private void Awake()
    {
        ApplyPreset();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            ApplyPreset();
        }
    }

    [ContextMenu("Apply Preset")]
    public void ApplyPreset()
    {
        bool useParkour = preset == PlayerMovementPreset.Parkour;

        SetComponentEnabled(parkourCharacterMovement, useParkour);
        SetComponentEnabled(parkourPlayerController, useParkour);
        SetComponentEnabled(parkourCameraController, useParkour);
        SetComponentEnabled(parkourTraversalAbilities, useParkour);

        SetComponentEnabled(legacyCharacterMovement, !useParkour);
        SetComponentEnabled(legacyPlayerController, !useParkour);
        SetComponentEnabled(legacyCameraController, !useParkour);
    }

    public void SetPreset(PlayerMovementPreset newPreset)
    {
        preset = newPreset;
        ApplyPreset();
    }

    private static void SetComponentEnabled(Behaviour behaviour, bool enabledState)
    {
        if (behaviour != null)
        {
            behaviour.enabled = enabledState;
        }
    }
}
