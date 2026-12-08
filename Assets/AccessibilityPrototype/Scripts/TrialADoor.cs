using UnityEngine;

public class TrialADoor : MonoBehaviour
{
    [Header("Referências")]
    public TrialAManager trialManager;
    public Animator doorAnimator;

    [Header("Collider físico da porta")]
    public Collider doorBlockCollider;

    [Header("Configuração da Porta")]
    public TrialAManager.DoorColor doorColor;
    public string animatorTriggerName = "Open";

    [Header("Interação")]
    public GameObject interactPrompt;

    private bool playerInRange = false;
    private bool alreadyOpened = false;

    private void Start()
    {
        if (interactPrompt != null)
        {
            interactPrompt.SetActive(false);
        }
    }

    private void Update()
    {
        if (playerInRange && !alreadyOpened && Input.GetKeyDown(KeyCode.E))
        {
            Debug.Log("E pressionado na porta " + doorColor);
            TryInteract();
        }
    }

    private void TryInteract()
    {
        if (trialManager == null)
        {
            Debug.LogWarning("Trial Manager não foi atribuído.");
            return;
        }

        if (doorAnimator == null)
        {
            Debug.LogWarning("Door Animator não foi atribuído.");
            return;
        }

        if (trialManager.IsCorrectDoor(doorColor))
        {
            alreadyOpened = true;

            doorAnimator.SetTrigger(animatorTriggerName);

            if (doorBlockCollider != null)
            {
                doorBlockCollider.enabled = false;
            }

            if (interactPrompt != null)
            {
                interactPrompt.SetActive(false);
            }

            Debug.Log("Porta correta aberta: " + doorColor);
        }
        else
        {
            Debug.Log("Porta errada: " + doorColor);
            trialManager.ShowIncorrectDoorFeedback("PORTA INCORRETA");
        }
    }

    public void ResetDoor()
    {
        alreadyOpened = false;
        playerInRange = false;

        if (doorBlockCollider != null)
        {
            doorBlockCollider.enabled = true;
        }

        if (interactPrompt != null)
        {
            interactPrompt.SetActive(false);
        }

        if (doorAnimator != null)
        {
            doorAnimator.Rebind();
            doorAnimator.Update(0f);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("Algo entrou no trigger da porta " + doorColor + ": " + other.name);

        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            Debug.Log("Player entrou no trigger da porta " + doorColor);

            if (interactPrompt != null && !alreadyOpened)
            {
                interactPrompt.SetActive(true);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            Debug.Log("Player saiu do trigger da porta " + doorColor);

            if (interactPrompt != null)
            {
                interactPrompt.SetActive(false);
            }
        }
    }
}
