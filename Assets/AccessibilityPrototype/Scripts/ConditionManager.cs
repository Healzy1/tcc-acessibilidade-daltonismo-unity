using UnityEngine;

public class ConditionManager : MonoBehaviour
{
    public enum AccessibilityCondition
    {
        Base,
        Redundancy,
        Custom,
        Filter
    }

    [Header("Condicao Ativa")]
    public AccessibilityCondition activeCondition = AccessibilityCondition.Base;

    [Header("Managers opcionais")]
    public CustomHUDManager customHUDManager;
    public FilterManager filterManager;

    private void Start()
    {
        ApplyCondition();
    }

    private void OnValidate()
    {
        ApplyCondition();
    }

    // Chamado pelo Dropdown da tela de acessibilidade.
    public void SetCondition(int conditionIndex)
    {
        bool isValid = System.Enum.IsDefined(
            typeof(AccessibilityCondition),
            conditionIndex
        );

        if (!isValid)
        {
            Debug.LogWarning(
                "Indice de condicao invalido: " + conditionIndex,
                this
            );

            return;
        }

        activeCondition = (AccessibilityCondition)conditionIndex;
        ApplyCondition();
    }

    public void SetBase()
    {
        SetCondition((int)AccessibilityCondition.Base);
    }

    public void SetRedundancy()
    {
        SetCondition((int)AccessibilityCondition.Redundancy);
    }

    public void SetCustom()
    {
        SetCondition((int)AccessibilityCondition.Custom);
    }

    public void SetFilter()
    {
        SetCondition((int)AccessibilityCondition.Filter);
    }

    public void ApplyCondition()
    {
        if (filterManager == null)
        {
            filterManager = FindObjectOfType<FilterManager>(true);
        }

        ConditionVisibility[] conditionObjects = FindObjectsOfType<ConditionVisibility>(true);

        foreach (ConditionVisibility obj in conditionObjects)
        {
            obj.UpdateVisibility(activeCondition);
        }

        if (customHUDManager != null)
        {
            customHUDManager.CaptureDefaultsIfNeeded();

            if (activeCondition == AccessibilityCondition.Base)
            {
                customHUDManager.RestoreDefaults();
            }
            else if (activeCondition == AccessibilityCondition.Custom)
            {
                customHUDManager.ApplyCustomHUD();
            }
            else
            {
                customHUDManager.RestoreDefaults();
            }
        }

        if (filterManager != null)
        {
            filterManager.ApplyFilter();
        }

        TrialAManager trialAManager = FindObjectOfType<TrialAManager>(true);
        if (trialAManager != null)
        {
            trialAManager.UpdateInstruction();
        }

        TrialBManager trialBManager = FindObjectOfType<TrialBManager>(true);
        if (trialBManager != null)
        {
            trialBManager.UpdateInstruction();
        }

        Debug.Log("Condicao aplicada: " + activeCondition);
    }
}
