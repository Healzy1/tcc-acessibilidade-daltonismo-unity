using System.Collections;
using TMPro;
using UnityEngine;

public class SimpleTrialFeedback : MonoBehaviour
{
    [Header("UI")]
    public CanvasGroup feedbackCanvasGroup;
    public TMP_Text feedbackText;

    [Header("Comportamento")]
    public bool deactivateOnStart = true;
    public bool deactivateWhenHidden = true;
    public bool hideTextObjectWhenIdle = true;

    [Header("Tempo")]
    public float visibleDuration = 1.0f;
    public float fadeDuration = 0.25f;

    private Coroutine currentRoutine;

    private void Awake()
    {
        if (feedbackCanvasGroup == null)
        {
            feedbackCanvasGroup = GetComponent<CanvasGroup>();
        }

        ApplyHiddenVisualState();
        SetTextObjectActive(false);

        if (deactivateOnStart)
        {
            DeactivateFeedbackObject();
        }
    }

    public void ShowIncorrectChoice(string message = "ESCOLHA INCORRETA")
    {
        EnsureFeedbackObjectActive();
        SetTextObjectActive(true);

        if (currentRoutine != null)
        {
            StopCoroutine(currentRoutine);
        }

        currentRoutine = StartCoroutine(ShowFeedbackRoutine(message));
    }

    public void HideImmediately()
    {
        if (currentRoutine != null)
        {
            StopCoroutine(currentRoutine);
            currentRoutine = null;
        }

        ApplyHiddenVisualState();
        SetTextObjectActive(false);

        if (deactivateWhenHidden)
        {
            DeactivateFeedbackObject();
        }
    }

    // Use this when switching between capture cameras and main gameplay camera.
    // true  -> keep feedback system ready (hidden until an error happens)
    // false -> force-hide and deactivate
    public void SetFeedbackAvailability(bool available)
    {
        if (available)
        {
            EnsureFeedbackObjectActive();
            ApplyHiddenVisualState();
            SetTextObjectActive(false);
            return;
        }

        if (currentRoutine != null)
        {
            StopCoroutine(currentRoutine);
            currentRoutine = null;
        }

        ApplyHiddenVisualState();
        SetTextObjectActive(false);
        DeactivateFeedbackObject();
    }

    private IEnumerator ShowFeedbackRoutine(string message)
    {
        if (feedbackCanvasGroup == null || feedbackText == null)
            yield break;

        feedbackText.text = message;
        EnsureFeedbackObjectActive();
        SetTextObjectActive(true);

        feedbackCanvasGroup.alpha = 1f;
        feedbackCanvasGroup.interactable = true;
        feedbackCanvasGroup.blocksRaycasts = true;

        yield return new WaitForSeconds(visibleDuration);

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            feedbackCanvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            yield return null;
        }

        currentRoutine = null;
        ApplyHiddenVisualState();
        SetTextObjectActive(false);

        if (deactivateWhenHidden)
        {
            DeactivateFeedbackObject();
        }
    }

    private void OnDisable()
    {
        currentRoutine = null;
    }

    private void EnsureFeedbackObjectActive()
    {
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        if (feedbackCanvasGroup != null && feedbackCanvasGroup.gameObject != gameObject && !feedbackCanvasGroup.gameObject.activeSelf)
        {
            feedbackCanvasGroup.gameObject.SetActive(true);
        }
    }

    private void ApplyHiddenVisualState()
    {
        if (feedbackCanvasGroup == null)
        {
            return;
        }

        feedbackCanvasGroup.alpha = 0f;
        feedbackCanvasGroup.interactable = false;
        feedbackCanvasGroup.blocksRaycasts = false;
    }

    private void SetTextObjectActive(bool active)
    {
        if (!hideTextObjectWhenIdle || feedbackText == null)
        {
            return;
        }

        if (feedbackText.gameObject.activeSelf != active)
        {
            feedbackText.gameObject.SetActive(active);
        }
    }

    private void DeactivateFeedbackObject()
    {
        if (feedbackCanvasGroup != null && feedbackCanvasGroup.gameObject != gameObject)
        {
            feedbackCanvasGroup.gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(false);
    }
}
