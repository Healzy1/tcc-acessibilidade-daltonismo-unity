using UnityEngine;
using TMPro;

public class TrialBManager : MonoBehaviour
{
    public enum PathColor
    {
        Red,
        Green,
        Blue
    }

    [Header("Configuração do Trial B")]
    public PathColor correctPath = PathColor.Red;

    [Header("Texto da instrução")]
    public TMP_Text instructionText;

    [Header("Plataformas/Caminhos")]
    public Collider redPathCollider;
    public Collider greenPathCollider;
    public Collider bluePathCollider;

    [Header("Visual opcional dos caminhos")]
    public GameObject redPathVisual;
    public GameObject greenPathVisual;
    public GameObject bluePathVisual;

    [Header("Instrução com fade")]
    public WorldInstructionFader instructionFader;

    [Header("Feedback UI")]
    public SimpleTrialFeedback feedbackUI;

    [Header("Integracao com condicoes")]
    public ConditionManager conditionManager;

    [Header("Botoes do Trial B")]
    public TrialBButton[] buttons;

    private bool pathAlreadyActivated = false;

    private void Start()
    {
        EnsureConditionManagerRef();
        UpdateInstruction();
        DeactivateAllPaths();

        if (instructionFader != null)
            instructionFader.ShowInstant();
    }

    private void OnValidate()
    {
        UpdateInstruction();
    }

    public bool IsCorrectPath(PathColor pathColor)
    {
        return pathColor == correctPath;
    }

    public void HandleButtonPress(PathColor pressedColor)
    {
        if (IsCorrectPath(pressedColor))
        {
            ActivateCorrectPath();
        }
        else
        {
            if (feedbackUI != null)
                feedbackUI.ShowIncorrectChoice("ESCOLHA INCORRETA");
        }
    }

    public void ActivateCorrectPath()
    {
        if (pathAlreadyActivated) return;

        pathAlreadyActivated = true;

        DeactivateAllPaths();

        switch (correctPath)
        {
            case PathColor.Red:
                ActivatePath(redPathCollider, redPathVisual);
                break;

            case PathColor.Green:
                ActivatePath(greenPathCollider, greenPathVisual);
                break;

            case PathColor.Blue:
                ActivatePath(bluePathCollider, bluePathVisual);
                break;
        }

        if (instructionFader != null)
            instructionFader.HideWithFade();

        Debug.Log("Caminho correto ativado: " + correctPath);
    }

    private void ActivatePath(Collider pathCollider, GameObject pathVisual)
    {
        if (pathCollider != null)
            pathCollider.enabled = true;

        if (pathVisual != null)
            pathVisual.SetActive(true);
    }

    public void DeactivateAllPaths()
    {
        if (redPathCollider != null) redPathCollider.enabled = false;
        if (greenPathCollider != null) greenPathCollider.enabled = false;
        if (bluePathCollider != null) bluePathCollider.enabled = false;

        if (redPathVisual != null) redPathVisual.SetActive(true);
        if (greenPathVisual != null) greenPathVisual.SetActive(true);
        if (bluePathVisual != null) bluePathVisual.SetActive(true);
    }

    public void ResetTrial()
    {
        pathAlreadyActivated = false;
        DeactivateAllPaths();
        UpdateInstruction();

        if (feedbackUI != null)
        {
            feedbackUI.HideImmediately();
        }

        if (buttons == null || buttons.Length == 0)
        {
            buttons = FindObjectsOfType<TrialBButton>(true);
        }

        foreach (TrialBButton button in buttons)
        {
            if (button != null && button.trialManager == this)
            {
                button.ResetButton();
            }
        }

        if (instructionFader != null)
            instructionFader.ShowInstant();
    }

    public void UpdateInstruction()
    {
        EnsureConditionManagerRef();

        if (instructionText != null)
        {
            instructionText.text = "Ative a plataforma " + GetPathLabel(correctPath);
        }
    }

    private string GetPathLabel(PathColor color)
    {
        bool showSymbol = ShouldShowSymbol();

        switch (color)
        {
            case PathColor.Red:
                return showSymbol ? "\u25CF vermelha" : "vermelha";
            case PathColor.Green:
                return showSymbol ? "\u25B2 verde" : "verde";
            case PathColor.Blue:
                return showSymbol ? "\u25A0 azul" : "azul";
            default:
                return "correta";
        }
    }

    private bool ShouldShowSymbol()
    {
        return conditionManager != null &&
               conditionManager.activeCondition == ConditionManager.AccessibilityCondition.Redundancy;
    }

    private void EnsureConditionManagerRef()
    {
        if (conditionManager == null)
        {
            conditionManager = FindObjectOfType<ConditionManager>(true);
        }
    }
}
