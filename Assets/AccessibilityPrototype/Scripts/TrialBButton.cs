using UnityEngine;

public class TrialBButton : MonoBehaviour
{
    [Header("Referências")]
    public TrialBManager trialManager;
    public Animator buttonAnimator;

    [Header("Configuração do Botão")]
    public TrialBManager.PathColor buttonColor;
    public string animatorTriggerName = "Press";

    [Header("Interação")]
    public GameObject interactPrompt;

    private bool playerInRange = false;
    private float nextAllowedPressTime = 0f;

    [Header("Cooldown")]
    public float pressCooldown = 0.25f;

    private void Start()
    {
        if (interactPrompt != null)
            interactPrompt.SetActive(false);
    }

    private void Update()
    {
        if (playerInRange && Time.time >= nextAllowedPressTime && Input.GetKeyDown(KeyCode.E))
        {
            nextAllowedPressTime = Time.time + pressCooldown;
            TryInteract();
        }
    }

    private void TryInteract()
    {
        if (trialManager == null)
        {
            Debug.LogWarning("TrialBManager não foi atribuído.");
            return;
        }

        if (buttonAnimator != null)
        {
            buttonAnimator.ResetTrigger(animatorTriggerName);
            buttonAnimator.SetTrigger(animatorTriggerName);
        }

        trialManager.HandleButtonPress(buttonColor);
    }

    public void ResetButton()
    {
        playerInRange = false;
        nextAllowedPressTime = 0f;

        if (interactPrompt != null)
        {
            interactPrompt.SetActive(false);
        }

        if (buttonAnimator != null)
        {
            buttonAnimator.Rebind();
            buttonAnimator.Update(0f);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;

            if (interactPrompt != null)
                interactPrompt.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;

            if (interactPrompt != null)
                interactPrompt.SetActive(false);
        }
    }
}
