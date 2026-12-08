using UnityEngine;
using TMPro;

public class TrialAManager : MonoBehaviour
{
    public enum DoorColor
    {
        Red,
        Green,
        Blue
    }

    [Header("Configuração do Trial A")]
    public DoorColor correctDoor = DoorColor.Red;

    [Header("Texto da instrução")]
    public TMP_Text instructionText;

    [Header("Feedback UI")]
    public SimpleTrialFeedback feedbackUI;

    [Header("Integracao com condicoes")]
    public ConditionManager conditionManager;

    [Header("Portas do Trial A")]
    public TrialADoor[] doors;

    private void Awake()
    {
        if (feedbackUI == null)
        {
            feedbackUI = FindFeedbackUIInScene();
        }

        EnsureConditionManagerRef();
    }

    private void Start()
    {
        UpdateInstruction();
    }

    private void OnValidate()
    {
        UpdateInstruction();
    }

    public bool IsCorrectDoor(DoorColor doorColor)
    {
        return doorColor == correctDoor;
    }

    public void ShowIncorrectDoorFeedback(string message = "PORTA INCORRETA")
    {
        if (feedbackUI != null)
        {
            feedbackUI.ShowIncorrectChoice(message);
        }
    }

    public void ResetTrial()
    {
        if (feedbackUI != null)
        {
            feedbackUI.HideImmediately();
        }

        if (doors != null)
        {
            foreach (TrialADoor door in doors)
            {
                if (door != null)
                {
                    door.ResetDoor();
                }
            }
        }

        UpdateInstruction();
    }

    private static SimpleTrialFeedback FindFeedbackUIInScene()
    {
        SimpleTrialFeedback[] all = Resources.FindObjectsOfTypeAll<SimpleTrialFeedback>();
        for (int i = 0; i < all.Length; i++)
        {
            SimpleTrialFeedback candidate = all[i];
            if (candidate == null)
            {
                continue;
            }

            if (candidate.hideFlags != HideFlags.None)
            {
                continue;
            }

            if (!candidate.gameObject.scene.IsValid() || !candidate.gameObject.scene.isLoaded)
            {
                continue;
            }

            return candidate;
        }

        return null;
    }

    public void UpdateInstruction()
    {
        EnsureConditionManagerRef();

        if (instructionText != null)
        {
            instructionText.text = "Abra a porta " + GetDoorLabel(correctDoor);
        }
    }

    private string GetDoorLabel(DoorColor color)
    {
        bool showSymbol = ShouldShowSymbol();

        switch (color)
        {
            case DoorColor.Red:
                return showSymbol ? "\u25CF vermelha" : "vermelha";
            case DoorColor.Green:
                return showSymbol ? "\u25B2 verde" : "verde";
            case DoorColor.Blue:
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
