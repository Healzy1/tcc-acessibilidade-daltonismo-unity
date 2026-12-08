using System.Collections;
using TMPro;
using UnityEngine;

public class WorldInstructionFader : MonoBehaviour
{
    [Header("Objetos visuais")]
    public TMP_Text instructionText;
    public MeshRenderer backgroundRenderer;

    [Header("Configuração")]
    public float fadeDuration = 0.3f;

    private Coroutine currentRoutine;
    private Color textOriginalColor;
    private Color backgroundOriginalColor;
    private Material backgroundMaterial;

    private void Awake()
    {
        if (instructionText != null)
            textOriginalColor = instructionText.color;

        if (backgroundRenderer != null)
        {
            backgroundMaterial = backgroundRenderer.material;

            if (backgroundMaterial != null)
            {
                backgroundOriginalColor = backgroundMaterial.color;
            }
        }
    }

    public void ShowInstant()
    {
        if (currentRoutine != null)
            StopCoroutine(currentRoutine);

        if (instructionText != null)
        {
            instructionText.color = textOriginalColor;
            instructionText.gameObject.SetActive(true);
        }

        if (backgroundRenderer != null && backgroundMaterial != null)
        {
            backgroundMaterial.color = backgroundOriginalColor;
            backgroundRenderer.gameObject.SetActive(true);
        }
    }

    public void SetVisibleColors(
        Color instructionColor,
        Color backgroundColor
    )
    {
        textOriginalColor = instructionColor;
        backgroundOriginalColor = backgroundColor;
    }

    public void HideWithFade()
    {
        if (currentRoutine != null)
            StopCoroutine(currentRoutine);

        currentRoutine = StartCoroutine(FadeOutRoutine());
    }

    private IEnumerator FadeOutRoutine()
    {
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);

            if (instructionText != null)
            {
                Color c = textOriginalColor;
                c.a = Mathf.Lerp(textOriginalColor.a, 0f, t);
                instructionText.color = c;
            }

            if (backgroundRenderer != null && backgroundMaterial != null)
            {
                Color c = backgroundOriginalColor;
                c.a = Mathf.Lerp(backgroundOriginalColor.a, 0f, t);
                backgroundMaterial.color = c;
            }

            yield return null;
        }

        if (instructionText != null)
            instructionText.gameObject.SetActive(false);

        if (backgroundRenderer != null)
            backgroundRenderer.gameObject.SetActive(false);

        currentRoutine = null;
    }
}
