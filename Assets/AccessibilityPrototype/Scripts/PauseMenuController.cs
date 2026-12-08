using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PauseMenuController : MonoBehaviour
{
    [Header("Paineis")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject accessibilityPanel;

    [Header("Selecao inicial")]
    [SerializeField] private GameObject pauseFirstSelected;
    [SerializeField] private GameObject accessibilityFirstSelected;

    [Header("Gameplay")]
    [SerializeField] private Behaviour[] gameplayBehaviours;
    [SerializeField] private PlayerRespawn playerRespawn;

    private bool isPaused;
    private float previousTimeScale = 1f;
    private bool[] previousBehaviourStates;

    private ConditionManager conditionManager;
    private FilterManager filterManager;
    private CustomHUDManager customHUDManager;
    private TMP_Dropdown conditionDropdown;
    private TMP_Dropdown filterModeDropdown;
    private Slider filterIntensitySlider;
    private Slider customScaleSlider;
    private TMP_Dropdown instructionColorDropdown;
    private TMP_Dropdown feedbackColorDropdown;
    private TMP_Dropdown backgroundColorDropdown;
    private Slider backgroundOpacitySlider;
    private Button backButton;

    private void Awake()
    {
        CacheAccessibilityControls();
        RegisterAccessibilityListeners();
        ConfigureKeyboardNavigation();
        RefreshAccessibilityControls();

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (accessibilityPanel != null)
        {
            accessibilityPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (!isPaused)
        {
            Pause();
            return;
        }

        if (accessibilityPanel != null &&
            accessibilityPanel.activeSelf)
        {
            BackToPause();
            return;
        }

        Resume();
    }

    public void Pause()
    {
        if (isPaused)
            return;

        isPaused = true;

        previousTimeScale =
            Time.timeScale > 0f ? Time.timeScale : 1f;

        DisableGameplayBehaviours();

        Time.timeScale = 0f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }

        if (accessibilityPanel != null)
        {
            accessibilityPanel.SetActive(false);
        }

        SelectUI(pauseFirstSelected);
        Debug.Log("Menu de pausa aberto.", this);
    }

    public void Resume()
    {
        if (!isPaused)
            return;

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (accessibilityPanel != null)
        {
            accessibilityPanel.SetActive(false);
        }

        RestoreGameplayBehaviours();

        Time.timeScale = previousTimeScale;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        isPaused = false;
        Debug.Log("Jogo retomado.", this);
    }

    public void OpenAccessibility()
    {
        if (!isPaused)
            return;

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (accessibilityPanel != null)
        {
            accessibilityPanel.SetActive(true);
        }

        SynchronizeAccessibilityControls();
        RefreshAccessibilityControls();

        SelectUI(accessibilityFirstSelected);
        Debug.Log("Tela de acessibilidade aberta.", this);
    }

    public void BackToPause()
    {
        if (!isPaused)
            return;

        if (accessibilityPanel != null)
        {
            accessibilityPanel.SetActive(false);
        }

        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }

        SelectUI(pauseFirstSelected);
        Debug.Log("Voltou ao menu de pausa.", this);
    }

    public void RestartFromFirstCheckpoint()
    {
        if (playerRespawn == null)
        {
            Debug.LogWarning(
                "PlayerRespawn nao configurado no PauseMenuController.",
                this
            );

            return;
        }

        playerRespawn.RestartFromFirstCheckpoint();
        Resume();
    }

    private void DisableGameplayBehaviours()
    {
        if (gameplayBehaviours == null)
            return;

        previousBehaviourStates =
            new bool[gameplayBehaviours.Length];

        for (int i = 0; i < gameplayBehaviours.Length; i++)
        {
            Behaviour target = gameplayBehaviours[i];

            if (target == null || target == this)
                continue;

            previousBehaviourStates[i] = target.enabled;
            target.enabled = false;
        }
    }

    private void RestoreGameplayBehaviours()
    {
        if (gameplayBehaviours == null ||
            previousBehaviourStates == null)
        {
            return;
        }

        int count = Mathf.Min(
            gameplayBehaviours.Length,
            previousBehaviourStates.Length
        );

        for (int i = 0; i < count; i++)
        {
            Behaviour target = gameplayBehaviours[i];

            if (target != null && target != this)
            {
                target.enabled = previousBehaviourStates[i];
            }
        }
    }

    private static void SelectUI(GameObject target)
    {
        if (EventSystem.current == null)
            return;

        EventSystem.current.SetSelectedGameObject(null);

        if (target != null)
        {
            EventSystem.current.SetSelectedGameObject(target);
        }
    }

    private void ConfigureKeyboardNavigation()
    {
        ConfigureLinearNavigation(
            pausePanel,
            "ResumeButton",
            "RestartButton",
            "AccessibilityButton"
        );

        RefreshAccessibilityNavigation();
    }

    private static void ConfigureLinearNavigation(
        GameObject root,
        params string[] objectNames
    )
    {
        if (root == null || objectNames == null || objectNames.Length == 0)
            return;

        Selectable[] available = root.GetComponentsInChildren<Selectable>(true);
        Selectable[] ordered = new Selectable[objectNames.Length];

        for (int i = 0; i < objectNames.Length; i++)
        {
            for (int j = 0; j < available.Length; j++)
            {
                if (available[j] != null &&
                    available[j].gameObject.name == objectNames[i])
                {
                    ordered[i] = available[j];
                    break;
                }
            }
        }

        for (int i = 0; i < ordered.Length; i++)
        {
            Selectable current = ordered[i];
            if (current == null)
                continue;

            int previousIndex = (i - 1 + ordered.Length) % ordered.Length;
            int nextIndex = (i + 1) % ordered.Length;
            Navigation navigation = current.navigation;
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnUp = ordered[previousIndex];
            navigation.selectOnDown = ordered[nextIndex];
            current.navigation = navigation;
        }
    }

    private void CacheAccessibilityControls()
    {
        conditionManager = FindObjectOfType<ConditionManager>(true);

        if (conditionManager != null)
        {
            filterManager = conditionManager.filterManager;
            customHUDManager = conditionManager.customHUDManager;
        }

        if (filterManager == null)
        {
            filterManager = FindObjectOfType<FilterManager>(true);
        }

        if (customHUDManager == null)
        {
            customHUDManager = FindObjectOfType<CustomHUDManager>(true);
        }

        conditionDropdown = FindAccessibilityControl<TMP_Dropdown>(
            "ConditionDropdown"
        );

        filterModeDropdown = FindAccessibilityControl<TMP_Dropdown>(
            "FilterModeDropdown"
        );

        filterIntensitySlider = FindAccessibilityControl<Slider>(
            "FilterIntensitySlider"
        );

        customScaleSlider = FindAccessibilityControl<Slider>(
            "CustomScaleSlider"
        );

        instructionColorDropdown = FindAccessibilityControl<TMP_Dropdown>(
            "InstructionColorDropdown"
        );

        feedbackColorDropdown = FindAccessibilityControl<TMP_Dropdown>(
            "FeedbackColorDropdown"
        );

        backgroundColorDropdown = FindAccessibilityControl<TMP_Dropdown>(
            "BackgroundColorDropdown"
        );

        backgroundOpacitySlider = FindAccessibilityControl<Slider>(
            "BackgroundOpacitySlider"
        );

        backButton = FindAccessibilityControl<Button>("BackButton");
    }

    private T FindAccessibilityControl<T>(string objectName)
        where T : Component
    {
        if (accessibilityPanel == null)
            return null;

        T[] controls = accessibilityPanel.GetComponentsInChildren<T>(true);

        for (int i = 0; i < controls.Length; i++)
        {
            if (controls[i] != null &&
                controls[i].gameObject.name == objectName)
            {
                return controls[i];
            }
        }

        return null;
    }

    private void RegisterAccessibilityListeners()
    {
        if (conditionDropdown != null)
        {
            conditionDropdown.onValueChanged.AddListener(
                HandleConditionDropdownChanged
            );
        }

        if (filterModeDropdown != null)
        {
            filterModeDropdown.onValueChanged.AddListener(
                HandleFilterModeDropdownChanged
            );
        }
    }

    private void UnregisterAccessibilityListeners()
    {
        if (conditionDropdown != null)
        {
            conditionDropdown.onValueChanged.RemoveListener(
                HandleConditionDropdownChanged
            );
        }

        if (filterModeDropdown != null)
        {
            filterModeDropdown.onValueChanged.RemoveListener(
                HandleFilterModeDropdownChanged
            );
        }
    }

    private void HandleConditionDropdownChanged(int conditionIndex)
    {
        RefreshAccessibilityControls(conditionIndex);
    }

    private void HandleFilterModeDropdownChanged(int filterIndex)
    {
        RefreshAccessibilityControls();
    }

    private void SynchronizeAccessibilityControls()
    {
        if (conditionManager != null && conditionDropdown != null)
        {
            conditionDropdown.SetValueWithoutNotify(
                (int)conditionManager.activeCondition
            );
        }

        if (filterManager != null)
        {
            if (filterModeDropdown != null)
            {
                filterModeDropdown.SetValueWithoutNotify(
                    (int)filterManager.activeFilter
                );
            }

            if (filterIntensitySlider != null)
            {
                filterIntensitySlider.SetValueWithoutNotify(
                    filterManager.intensity
                );
            }
        }

        if (customHUDManager == null)
            return;

        customHUDManager.ClampCustomScaleToBackgrounds();

        if (customScaleSlider != null)
        {
            customScaleSlider.minValue =
                customHUDManager.MinimumCustomScaleMultiplier;

            customScaleSlider.maxValue =
                customHUDManager.GetMaximumCustomScaleMultiplier();

            customScaleSlider.SetValueWithoutNotify(
                customHUDManager.customScaleMultiplier
            );
        }

        if (instructionColorDropdown != null)
        {
            instructionColorDropdown.SetValueWithoutNotify(
                customHUDManager.GetClosestInstructionColorPreset()
            );
        }

        if (feedbackColorDropdown != null)
        {
            feedbackColorDropdown.SetValueWithoutNotify(
                customHUDManager.GetClosestFeedbackColorPreset()
            );
        }

        if (backgroundColorDropdown != null)
        {
            backgroundColorDropdown.SetValueWithoutNotify(
                customHUDManager
                    .GetClosestInstructionBackgroundColorPreset()
            );
        }

        if (backgroundOpacitySlider != null)
        {
            backgroundOpacitySlider.SetValueWithoutNotify(
                customHUDManager.GetInstructionBackgroundOpacity()
            );
        }
    }

    private void RefreshAccessibilityControls()
    {
        int conditionIndex = conditionDropdown != null
            ? conditionDropdown.value
            : conditionManager != null
                ? (int)conditionManager.activeCondition
                : (int)ConditionManager.AccessibilityCondition.Base;

        RefreshAccessibilityControls(conditionIndex);
    }

    private void RefreshAccessibilityControls(int conditionIndex)
    {
        bool filterSelected = conditionIndex ==
            (int)ConditionManager.AccessibilityCondition.Filter;

        bool customSelected = conditionIndex ==
            (int)ConditionManager.AccessibilityCondition.Custom;

        bool filterModeEnabled = filterSelected;
        bool filterIntensityEnabled = filterSelected &&
            filterModeDropdown != null &&
            filterModeDropdown.value != (int)FilterManager.FilterMode.Off;

        SetControlState(
            filterModeDropdown,
            "FilterModeLabel",
            filterModeEnabled
        );

        SetControlState(
            filterIntensitySlider,
            "FilterIntensityLabel",
            filterIntensityEnabled
        );

        SetControlState(customScaleSlider, "CustomScaleLabel", customSelected);
        SetControlState(
            instructionColorDropdown,
            "InstructionColorLabel",
            customSelected
        );

        SetControlState(
            feedbackColorDropdown,
            "FeedbackColorLabel",
            customSelected
        );

        SetControlState(
            backgroundColorDropdown,
            "BackgroundColorLabel",
            customSelected
        );

        SetControlState(
            backgroundOpacitySlider,
            "BackgroundOpacityLabel",
            customSelected
        );

        RefreshAccessibilityNavigation();
    }

    private void SetControlState(
        Selectable control,
        string labelName,
        bool isInteractable
    )
    {
        if (control != null)
        {
            control.interactable = isInteractable;
        }

        TMP_Text label = FindAccessibilityControl<TMP_Text>(labelName);
        if (label != null)
        {
            Color color = label.color;
            color.a = isInteractable ? 1f : 0.35f;
            label.color = color;
        }
    }

    private void RefreshAccessibilityNavigation()
    {
        if (conditionDropdown == null || backButton == null)
            return;

        List<Selectable> ordered = new List<Selectable>
        {
            conditionDropdown
        };

        if (filterModeDropdown != null && filterModeDropdown.interactable)
        {
            ordered.Add(filterModeDropdown);
        }

        if (filterIntensitySlider != null &&
            filterIntensitySlider.interactable)
        {
            ordered.Add(filterIntensitySlider);
        }

        if (customScaleSlider != null && customScaleSlider.interactable)
        {
            ordered.Add(customScaleSlider);
        }

        if (instructionColorDropdown != null &&
            instructionColorDropdown.interactable)
        {
            ordered.Add(instructionColorDropdown);
        }

        if (feedbackColorDropdown != null &&
            feedbackColorDropdown.interactable)
        {
            ordered.Add(feedbackColorDropdown);
        }

        if (backgroundColorDropdown != null &&
            backgroundColorDropdown.interactable)
        {
            ordered.Add(backgroundColorDropdown);
        }

        if (backgroundOpacitySlider != null &&
            backgroundOpacitySlider.interactable)
        {
            ordered.Add(backgroundOpacitySlider);
        }

        ordered.Add(backButton);
        ConfigureLinearNavigation(ordered);
    }

    private static void ConfigureLinearNavigation(
        IList<Selectable> ordered
    )
    {
        if (ordered == null || ordered.Count == 0)
            return;

        for (int i = 0; i < ordered.Count; i++)
        {
            Selectable current = ordered[i];
            if (current == null)
                continue;

            int previousIndex = (i - 1 + ordered.Count) % ordered.Count;
            int nextIndex = (i + 1) % ordered.Count;
            Navigation navigation = current.navigation;
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnUp = ordered[previousIndex];
            navigation.selectOnDown = ordered[nextIndex];
            current.navigation = navigation;
        }
    }

    private void OnDestroy()
    {
        UnregisterAccessibilityListeners();

        if (isPaused)
        {
            RestoreGameplayBehaviours();
            Time.timeScale = previousTimeScale;
        }
    }
}
