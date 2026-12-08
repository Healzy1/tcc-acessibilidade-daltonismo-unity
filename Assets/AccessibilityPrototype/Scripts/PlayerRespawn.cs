using System;
using UnityEngine;
using KinematicCharacterController;
using Eyelone.LegacyMovement;

public class PlayerRespawn : MonoBehaviour
{
    public event Action<Transform> RespawnPointChanged;

    [Header("Respawn")]
    public Transform firstRespawnPoint;
    public Transform currentRespawnPoint;

    [Header("Queda")]
    public float fallThresholdY = -2f;

    [Header("Referencias")]
    public Rigidbody playerRigidbody;
    public KinematicCharacterMotor playerMotor;
    public CharacterMovement parkourMovement;
    public LegacyCharacterMovement legacyMovement;
    public CameraController parkourCamera;
    public LegacyCameraController legacyCamera;
    public ConditionManager conditionManager;
    public TrialAManager trialAManager;
    public TrialBManager trialBManager;

    private Transform trackedTransform;

    private void Awake()
    {
        if (playerMotor == null)
        {
            playerMotor =
                GetComponentInChildren<KinematicCharacterMotor>();
        }

        trackedTransform =
            playerMotor != null ? playerMotor.transform : transform;

        if (parkourMovement == null)
        {
            parkourMovement = GetComponentInChildren<CharacterMovement>(true);
        }

        if (legacyMovement == null)
        {
            legacyMovement = GetComponentInChildren<LegacyCharacterMovement>(true);
        }

        if (parkourCamera == null)
        {
            parkourCamera = GetComponentInChildren<CameraController>(true);
        }

        if (legacyCamera == null)
        {
            legacyCamera = GetComponentInChildren<LegacyCameraController>(true);
        }

        if (conditionManager == null)
        {
            conditionManager = FindObjectOfType<ConditionManager>(true);
        }
    }

    private void Update()
    {
        if (trackedTransform != null &&
            trackedTransform.position.y < fallThresholdY)
        {
            Respawn();
        }
    }

    public void SetRespawnPoint(Transform newRespawnPoint)
    {
        if (newRespawnPoint == null)
            return;

        currentRespawnPoint = newRespawnPoint;
        RespawnPointChanged?.Invoke(currentRespawnPoint);

        Debug.Log(
            "Novo checkpoint ativado: " +
            currentRespawnPoint.name
        );
    }

    public void RestartFromFirstCheckpoint()
    {
        if (firstRespawnPoint == null)
        {
            Debug.LogError(
                "First Respawn Point nao foi configurado.",
                this
            );

            return;
        }

        if (trialAManager != null)
        {
            trialAManager.ResetTrial();
        }

        if (trialBManager != null)
        {
            trialBManager.ResetTrial();
        }

        SetRespawnPoint(firstRespawnPoint);
        Respawn();
    }

    public void Respawn()
    {
        if (currentRespawnPoint == null)
        {
            Debug.LogWarning(
                "Current Respawn Point nao configurado.",
                this
            );

            return;
        }

        if (playerMotor != null)
        {
            ResetMovementState();

            Vector3 displacement =
                currentRespawnPoint.position -
                playerMotor.transform.position;

            // Move toda a estrutura do player sem aplicar
            // o deslocamento duas vezes. A raiz nao gira porque
            // tambem contem a estrutura da camera.
            transform.position += displacement;

            // Sincroniza o estado interno do KCC.
            playerMotor.SetPositionAndRotation(
                currentRespawnPoint.position,
                currentRespawnPoint.rotation
            );

            ResetCameraState(playerMotor.transform);

            playerMotor.BaseVelocity = Vector3.zero;
        }
        else
        {
            ResetMovementState();

            transform.SetPositionAndRotation(
                currentRespawnPoint.position,
                currentRespawnPoint.rotation
            );
        }

        if (playerRigidbody != null)
        {
            playerRigidbody.velocity = Vector3.zero;
            playerRigidbody.angularVelocity = Vector3.zero;
        }

        if (trialBManager != null &&
            currentRespawnPoint.name == "CP_Before_TrialB")
        {
            trialBManager.ResetTrial();
        }

        // Resets de Trials podem restaurar temporariamente o visual base.
        // Reaplicar aqui cobre tanto o botao de reinicio quanto quedas.
        if (conditionManager != null)
        {
            conditionManager.ApplyCondition();
        }

        Debug.Log(
            "Player respawnado em: " +
            currentRespawnPoint.name
        );
    }

    private void ResetMovementState()
    {
        if (parkourMovement != null)
        {
            parkourMovement.ResetMovementState();
        }

        if (legacyMovement != null)
        {
            legacyMovement.ResetMovementState();
        }
    }

    private void ResetCameraState(Transform target)
    {
        if (parkourCamera != null)
        {
            parkourCamera.ResetCameraForNewTarget(target);
        }

        if (legacyCamera != null)
        {
            legacyCamera.ResetCameraForNewTarget(target);
        }
    }
}
