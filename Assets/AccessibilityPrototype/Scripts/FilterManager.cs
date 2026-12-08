using UnityEngine;
using UnityEngine.Serialization;

public class FilterManager : MonoBehaviour
{
    public enum FilterMode
    {
        Off,
        AssistProtan,
        AssistDeutan,
        AssistTritan
    }

    [Header("Modo ativo")]
    public FilterMode activeFilter = FilterMode.Off;

    [Header("Integracao com condicoes")]
    public bool requireFilterCondition = true;
    public ConditionManager conditionManager;

    [Header("Controller do full screen pass")]
    public FullScreenPassController fullScreenPassController;

    [Header("Material base do filtro (Filter/FilterAssist)")]
    public Material runtimeFilterMaterial;

    [Range(0f, 1f)]
    public float intensity = 0.35f;

    [FormerlySerializedAs("assistProtanMaterial")]
    [SerializeField, HideInInspector] private Material legacyAssistProtanMaterial;
    [FormerlySerializedAs("assistDeutanMaterial")]
    [SerializeField, HideInInspector] private Material legacyAssistDeutanMaterial;
    [FormerlySerializedAs("assistTritanMaterial")]
    [SerializeField, HideInInspector] private Material legacyAssistTritanMaterial;

    private Material runtimeMaterialInstance;

    private void Awake()
    {
        EnsureRuntimeMaterialInstance();
        EnsureConditionManagerRef();
    }

    private void Start()
    {
        ApplyFilter();
    }

    private void OnDestroy()
    {
        if (runtimeMaterialInstance != null)
            Destroy(runtimeMaterialInstance);
    }

    private void OnValidate()
    {
        ApplyFilter();
    }

    public void SetFilterMode(int filterIndex)
    {
        bool isValid = System.Enum.IsDefined(
            typeof(FilterMode),
            filterIndex
        );

        if (!isValid)
        {
            Debug.LogWarning(
                "Indice de filtro invalido: " + filterIndex,
                this
            );

            return;
        }

        activeFilter = (FilterMode)filterIndex;
        ApplyFilter();
    }

    public void SetIntensity(float newIntensity)
    {
        intensity = Mathf.Clamp01(newIntensity);
        ApplyFilter();
    }

    public void ApplyFilter()
    {
        MigrateLegacyMaterialIfNeeded();
        EnsureConditionManagerRef();

        Material material = GetActiveMaterial();
        if (material == null)
            return;

        material.SetFloat("_Intensity", intensity);

        float modeValue = 0f;
        bool filterRequested = activeFilter != FilterMode.Off;
        bool conditionAllowsFilter = IsFilterConditionAllowed();
        bool enableFeature = filterRequested && conditionAllowsFilter;

        switch (activeFilter)
        {
            case FilterMode.Off:
                modeValue = 0f;
                break;

            case FilterMode.AssistProtan:
                modeValue = 1f;
                break;

            case FilterMode.AssistDeutan:
                modeValue = 2f;
                break;

            case FilterMode.AssistTritan:
                modeValue = 3f;
                break;
        }

        if (!conditionAllowsFilter)
        {
            modeValue = 0f;
        }

        material.SetFloat("_Mode", modeValue);

        if (fullScreenPassController != null)
        {
            fullScreenPassController.SetPassMaterial(material);
            fullScreenPassController.SetFilterEnabled(enableFeature);
        }
    }

    private bool IsFilterConditionAllowed()
    {
        if (!requireFilterCondition)
            return true;

        if (conditionManager == null)
            return false;

        return conditionManager.activeCondition == ConditionManager.AccessibilityCondition.Filter;
    }

    private void EnsureConditionManagerRef()
    {
        if (conditionManager == null)
        {
            conditionManager = FindObjectOfType<ConditionManager>(true);
        }
    }

    private Material GetActiveMaterial()
    {
        if (Application.isPlaying)
        {
            EnsureRuntimeMaterialInstance();
            return runtimeMaterialInstance;
        }

        return runtimeFilterMaterial;
    }

    private void EnsureRuntimeMaterialInstance()
    {
        if (!Application.isPlaying)
            return;

        if (runtimeFilterMaterial == null || runtimeMaterialInstance != null)
            return;

        runtimeMaterialInstance = new Material(runtimeFilterMaterial)
        {
            name = runtimeFilterMaterial.name + " (Runtime)"
        };
    }

    private void MigrateLegacyMaterialIfNeeded()
    {
        if (runtimeFilterMaterial != null)
            return;

        if (legacyAssistProtanMaterial != null)
            runtimeFilterMaterial = legacyAssistProtanMaterial;
        else if (legacyAssistDeutanMaterial != null)
            runtimeFilterMaterial = legacyAssistDeutanMaterial;
        else if (legacyAssistTritanMaterial != null)
            runtimeFilterMaterial = legacyAssistTritanMaterial;
    }
}
