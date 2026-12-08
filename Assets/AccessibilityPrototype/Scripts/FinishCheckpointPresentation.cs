using UnityEngine;

[DisallowMultipleComponent]
public sealed class FinishCheckpointPresentation : MonoBehaviour
{
    [Header("Checkpoint final")]
    [SerializeField] private PlayerRespawn playerRespawn;
    [SerializeField] private Transform finishCheckpoint;

    [Header("Objetos exibidos na conclusao")]
    [SerializeField] private GameObject finishText;
    [SerializeField] private GameObject finishBackground;

    private void Awake()
    {
        ResolvePlayerRespawn();
        SetVisible(false);
    }

    private void OnEnable()
    {
        ResolvePlayerRespawn();

        if (playerRespawn != null)
        {
            playerRespawn.RespawnPointChanged -= HandleRespawnPointChanged;
            playerRespawn.RespawnPointChanged += HandleRespawnPointChanged;
        }

        RefreshVisibility();
    }

    private void Start()
    {
        RefreshVisibility();
    }

    private void OnDisable()
    {
        if (playerRespawn != null)
        {
            playerRespawn.RespawnPointChanged -= HandleRespawnPointChanged;
        }
    }

    private void HandleRespawnPointChanged(Transform checkpoint)
    {
        SetVisible(checkpoint != null && checkpoint == finishCheckpoint);
    }

    private void RefreshVisibility()
    {
        bool reachedFinish =
            playerRespawn != null &&
            finishCheckpoint != null &&
            playerRespawn.currentRespawnPoint == finishCheckpoint;

        SetVisible(reachedFinish);
    }

    private void ResolvePlayerRespawn()
    {
        if (playerRespawn == null)
        {
            playerRespawn = FindObjectOfType<PlayerRespawn>(true);
        }
    }

    private void SetVisible(bool visible)
    {
        SetTargetVisible(finishText, visible);
        SetTargetVisible(finishBackground, visible);
    }

    private static void SetTargetVisible(GameObject target, bool visible)
    {
        if (target != null && target.activeSelf != visible)
        {
            target.SetActive(visible);
        }
    }
}
