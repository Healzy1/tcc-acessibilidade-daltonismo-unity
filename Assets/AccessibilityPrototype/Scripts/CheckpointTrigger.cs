using UnityEngine;

public class CheckpointTrigger : MonoBehaviour
{
    [Header("Checkpoint")]
    public Transform checkpointTransform;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        PlayerRespawn playerRespawn = other.GetComponentInParent<PlayerRespawn>();

        if (playerRespawn != null)
        {
            Transform targetCheckpoint = checkpointTransform != null ? checkpointTransform : transform;
            playerRespawn.SetRespawnPoint(targetCheckpoint);
        }
        else
        {
            Debug.LogWarning("PlayerRespawn não encontrado no player.");
        }
    }
}