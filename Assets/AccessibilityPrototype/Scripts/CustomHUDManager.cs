using UnityEngine;
using TMPro;

public class CustomHUDManager : MonoBehaviour
{
    [Header("Textos das instrucoes")]
    public TMP_Text trialAInstructionText;
    public TMP_Text trialBInstructionText;

    [Header("Fundos das instrucoes")]
    public Renderer trialABackgroundRenderer;
    public Renderer trialBBackgroundRenderer;

    [Header("Feedback UI")]
    public TMP_Text feedbackText;

    [Header("Customizacao - Escala")]
    [Min(0.01f)]
    public float customScaleMultiplier = 0.90f;

    [SerializeField, Min(0.01f)]
    private float standardScaleMultiplier = 0.90f;

    public Vector3 trialATextScale = Vector3.one;
    public Vector3 trialBTextScale = Vector3.one;
    public Vector3 feedbackScale = Vector3.one;

    [SerializeField, Min(0.01f)]
    private float minimumCustomScaleMultiplier = 0.90f;

    [SerializeField, Min(0.01f)]
    private float maximumCustomScaleFallback = 1.5f;

    [Header("Customizacao - Cores")]
    public Color instructionTextColor = Color.white;
    public Color feedbackTextColor = Color.white;

    [Header("Customizacao - Fundos")]
    public Color trialABackgroundColor = Color.black;
    public Color trialBBackgroundColor = Color.black;

    [Range(0f, 1f)] public float trialABackgroundAlpha = 0.85f;
    [Range(0f, 1f)] public float trialBBackgroundAlpha = 0.85f;

    [Header("Base (capturado automaticamente)")]
    [SerializeField] private Vector3 trialATextDefaultScale = Vector3.one;
    [SerializeField] private Vector3 trialBTextDefaultScale = Vector3.one;
    [SerializeField] private Vector3 feedbackDefaultScale = Vector3.one;

    [SerializeField] private Color trialATextDefaultColor = Color.white;
    [SerializeField] private Color trialBTextDefaultColor = Color.white;
    [SerializeField] private Color feedbackDefaultColor = Color.white;

    [SerializeField] private Color trialABgDefaultColor = Color.black;
    [SerializeField] private Color trialBBgDefaultColor = Color.black;

    [SerializeField] private bool defaultsCaptured = false;
    [SerializeField] private bool autoPreviewWhenCustom = true;

    private WorldInstructionFader trialAInstructionFader;
    private WorldInstructionFader trialBInstructionFader;
    private Material trialABackgroundRuntimeMaterial;
    private Material trialBBackgroundRuntimeMaterial;

    public bool HasCapturedDefaults => defaultsCaptured;

    public float MinimumCustomScaleMultiplier
    {
        get
        {
            return Mathf.Min(
                minimumCustomScaleMultiplier,
                GetMaximumCustomScaleMultiplier()
            );
        }
    }

    private void Awake()
    {
        ClearEditorPreviewPropertyBlock(trialABackgroundRenderer);
        ClearEditorPreviewPropertyBlock(trialBBackgroundRenderer);

        // O estado base deve ser capturado antes de fades e interacoes
        // alterarem temporariamente o HUD durante a partida.
        CaptureDefaultsIfNeeded();
        ClampCustomScaleToBackgrounds();
        UpdateCustomScaleValues();
    }

    private void OnValidate()
    {
        if (!autoPreviewWhenCustom)
            return;

        ConditionManager conditionManager = FindObjectOfType<ConditionManager>(true);
        if (conditionManager == null)
            return;

        if (conditionManager.customHUDManager != this)
            return;

        if (conditionManager.activeCondition == ConditionManager.AccessibilityCondition.Custom)
        {
            conditionManager.ApplyCondition();
        }
    }

    public void SetCustomScale(float scaleMultiplier)
    {
        CaptureDefaultsIfNeeded();

        float maximumScale = GetMaximumCustomScaleMultiplier();
        float minimumScale = Mathf.Min(
            minimumCustomScaleMultiplier,
            maximumScale
        );

        customScaleMultiplier = Mathf.Clamp(
            scaleMultiplier,
            minimumScale,
            maximumScale
        );

        UpdateCustomScaleValues();

        ApplyCustomPreviewIfActive();
    }

    public float GetMaximumCustomScaleMultiplier()
    {
        CaptureDefaultsIfNeeded();

        float maximumScale = float.PositiveInfinity;
        bool foundValidLimit = false;

        if (TryCalculateScaleLimit(
            trialAInstructionText,
            trialATextDefaultScale,
            trialABackgroundRenderer,
            out float trialALimit
        ))
        {
            maximumScale = Mathf.Min(maximumScale, trialALimit);
            foundValidLimit = true;
        }

        if (TryCalculateScaleLimit(
            trialBInstructionText,
            trialBTextDefaultScale,
            trialBBackgroundRenderer,
            out float trialBLimit
        ))
        {
            maximumScale = Mathf.Min(maximumScale, trialBLimit);
            foundValidLimit = true;
        }

        if (!foundValidLimit ||
            float.IsNaN(maximumScale) ||
            float.IsInfinity(maximumScale))
        {
            return Mathf.Max(0.01f, maximumCustomScaleFallback);
        }

        return Mathf.Max(0.01f, maximumScale);
    }

    public void ClampCustomScaleToBackgrounds()
    {
        float maximumScale = GetMaximumCustomScaleMultiplier();
        float minimumScale = Mathf.Min(
            minimumCustomScaleMultiplier,
            maximumScale
        );

        customScaleMultiplier = Mathf.Clamp(
            customScaleMultiplier,
            minimumScale,
            maximumScale
        );

        UpdateCustomScaleValues();
    }

    private void UpdateCustomScaleValues()
    {
        trialATextScale = trialATextDefaultScale * customScaleMultiplier;
        trialBTextScale = trialBTextDefaultScale * customScaleMultiplier;
        feedbackScale = feedbackDefaultScale * customScaleMultiplier;
    }

    public void SetInstructionColorPreset(int colorIndex)
    {
        if (!TryGetColorPreset(colorIndex, out Color selectedColor))
        {
            Debug.LogWarning(
                "Indice de cor da instrucao invalido: " + colorIndex,
                this
            );

            return;
        }

        instructionTextColor = selectedColor;
        ApplyCustomPreviewIfActive();
    }

    public void SetFeedbackColorPreset(int colorIndex)
    {
        if (!TryGetColorPreset(colorIndex, out Color selectedColor))
        {
            Debug.LogWarning(
                "Indice de cor do feedback invalido: " + colorIndex,
                this
            );

            return;
        }

        feedbackTextColor = selectedColor;
        ApplyCustomPreviewIfActive();
    }

    public int GetClosestInstructionColorPreset()
    {
        return GetClosestColorPreset(instructionTextColor);
    }

    public int GetClosestFeedbackColorPreset()
    {
        return GetClosestColorPreset(feedbackTextColor);
    }

    public void SetInstructionBackgroundColorPreset(int colorIndex)
    {
        if (!TryGetBackgroundColorPreset(
            colorIndex,
            out Color selectedColor
        ))
        {
            Debug.LogWarning(
                "Indice de cor do fundo invalido: " + colorIndex,
                this
            );

            return;
        }

        trialABackgroundColor = selectedColor;
        trialBBackgroundColor = selectedColor;
        ApplyCustomPreviewIfActive();
    }

    public void SetInstructionBackgroundOpacity(float opacity)
    {
        float clampedOpacity = Mathf.Clamp01(opacity);
        trialABackgroundAlpha = clampedOpacity;
        trialBBackgroundAlpha = clampedOpacity;
        ApplyCustomPreviewIfActive();
    }

    public int GetClosestInstructionBackgroundColorPreset()
    {
        Color currentColor = Color.Lerp(
            trialABackgroundColor,
            trialBBackgroundColor,
            0.5f
        );

        currentColor.a = 1f;

        int closestIndex = 0;
        float closestDistance = float.PositiveInfinity;

        for (int i = 0; i < 4; i++)
        {
            TryGetBackgroundColorPreset(i, out Color presetColor);

            Vector3 difference = new Vector3(
                currentColor.r - presetColor.r,
                currentColor.g - presetColor.g,
                currentColor.b - presetColor.b
            );

            float distance = difference.sqrMagnitude;
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestIndex = i;
            }
        }

        return closestIndex;
    }

    public float GetInstructionBackgroundOpacity()
    {
        return Mathf.Clamp01(
            (trialABackgroundAlpha + trialBBackgroundAlpha) * 0.5f
        );
    }

    private void ApplyCustomPreviewIfActive()
    {
        ConditionManager conditionManager =
            FindObjectOfType<ConditionManager>(true);

        if (conditionManager == null)
            return;

        if (conditionManager.activeCondition ==
            ConditionManager.AccessibilityCondition.Custom)
        {
            ApplyCustomHUD();
        }
    }

    private static bool TryGetColorPreset(
        int colorIndex,
        out Color selectedColor
    )
    {
        switch (colorIndex)
        {
            case 0:
                selectedColor = Color.white;
                return true;

            case 1:
                selectedColor = new Color(1f, 0.72f, 0f, 1f);
                return true;

            case 2:
                selectedColor = new Color(0f, 0.9f, 1f, 1f);
                return true;

            case 3:
                selectedColor = new Color(1f, 0.2f, 0.8f, 1f);
                return true;

            default:
                selectedColor = Color.white;
                return false;
        }
    }

    private static int GetClosestColorPreset(Color currentColor)
    {
        int closestIndex = 0;
        float closestDistance = float.PositiveInfinity;

        for (int i = 0; i < 4; i++)
        {
            TryGetColorPreset(i, out Color presetColor);

            Vector3 difference = new Vector3(
                currentColor.r - presetColor.r,
                currentColor.g - presetColor.g,
                currentColor.b - presetColor.b
            );

            float distance = difference.sqrMagnitude;
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestIndex = i;
            }
        }

        return closestIndex;
    }

    private static bool TryGetBackgroundColorPreset(
        int colorIndex,
        out Color selectedColor
    )
    {
        switch (colorIndex)
        {
            case 0:
                selectedColor = new Color(0.02f, 0.02f, 0.02f, 1f);
                return true;

            case 1:
                selectedColor = new Color(0.1f, 0.1f, 0.1f, 1f);
                return true;

            case 2:
                selectedColor = new Color(0.03f, 0.08f, 0.16f, 1f);
                return true;

            case 3:
                selectedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
                return true;

            default:
                selectedColor = Color.black;
                return false;
        }
    }

    [ContextMenu("Capture Current As Base Defaults")]
    public void CaptureCurrentAsDefaults()
    {
        CaptureDefaults(force: true);
        Debug.Log("CUSTOM_HUD base capturado com sucesso.");
    }

    public void CaptureDefaultsIfNeeded()
    {
        CaptureDefaults(force: false);
    }

    private void CaptureDefaults(bool force)
    {
        if (defaultsCaptured && !force)
            return;

        if (trialAInstructionText != null)
        {
            trialATextDefaultScale = trialAInstructionText.transform.localScale;
            trialATextDefaultColor = trialAInstructionText.color;
        }

        if (trialBInstructionText != null)
        {
            trialBTextDefaultScale = trialBInstructionText.transform.localScale;
            trialBTextDefaultColor = trialBInstructionText.color;
        }

        if (feedbackText != null)
        {
            feedbackDefaultScale = feedbackText.transform.localScale;
            feedbackDefaultColor = feedbackText.color;
        }

        Material trialAMaterial = GetBackgroundMaterial(
            trialABackgroundRenderer,
            ref trialABackgroundRuntimeMaterial
        );

        if (trialAMaterial != null)
        {
            trialABgDefaultColor = trialAMaterial.color;
        }

        Material trialBMaterial = GetBackgroundMaterial(
            trialBBackgroundRenderer,
            ref trialBBackgroundRuntimeMaterial
        );

        if (trialBMaterial != null)
        {
            trialBBgDefaultColor = trialBMaterial.color;
        }

        defaultsCaptured = true;
    }

    public void ApplyCustomHUD()
    {
        if (!defaultsCaptured)
        {
            Debug.LogWarning("CUSTOM_HUD: defaults de base nao capturados. Capturando estado atual como fallback.");
            CaptureDefaults(force: false);
        }

        if (trialAInstructionText != null)
        {
            trialAInstructionText.transform.localScale = trialATextScale;
            trialAInstructionText.color = instructionTextColor;
        }

        if (trialBInstructionText != null)
        {
            trialBInstructionText.transform.localScale = trialBTextScale;
            trialBInstructionText.color = instructionTextColor;
        }

        if (feedbackText != null)
        {
            feedbackText.transform.localScale = feedbackScale;
            feedbackText.color = feedbackTextColor;
        }

        ApplyRendererColor(
            trialABackgroundRenderer,
            trialABackgroundColor,
            trialABackgroundAlpha,
            ref trialABackgroundRuntimeMaterial
        );

        ApplyRendererColor(
            trialBBackgroundRenderer,
            trialBBackgroundColor,
            trialBBackgroundAlpha,
            ref trialBBackgroundRuntimeMaterial
        );

        SyncInstructionFaderColors(
            trialAInstructionText,
            trialABackgroundRenderer,
            instructionTextColor,
            WithAlpha(trialABackgroundColor, trialABackgroundAlpha),
            ref trialAInstructionFader
        );

        SyncInstructionFaderColors(
            trialBInstructionText,
            trialBBackgroundRenderer,
            instructionTextColor,
            WithAlpha(trialBBackgroundColor, trialBBackgroundAlpha),
            ref trialBInstructionFader
        );

        Debug.Log("CUSTOM_HUD aplicado.");
    }

    public void RestoreDefaults()
    {
        if (!defaultsCaptured)
        {
            Debug.LogWarning("CUSTOM_HUD: nao foi possivel restaurar. Defaults de base ainda nao foram capturados.");
            return;
        }

        if (trialAInstructionText != null)
        {
            trialAInstructionText.transform.localScale =
                trialATextDefaultScale * standardScaleMultiplier;
            trialAInstructionText.color = trialATextDefaultColor;
        }

        if (trialBInstructionText != null)
        {
            trialBInstructionText.transform.localScale =
                trialBTextDefaultScale * standardScaleMultiplier;
            trialBInstructionText.color = trialBTextDefaultColor;
        }

        if (feedbackText != null)
        {
            feedbackText.transform.localScale =
                feedbackDefaultScale * standardScaleMultiplier;
            feedbackText.color = feedbackDefaultColor;
        }

        ApplyRendererColor(
            trialABackgroundRenderer,
            trialABgDefaultColor,
            trialABgDefaultColor.a,
            ref trialABackgroundRuntimeMaterial
        );

        ApplyRendererColor(
            trialBBackgroundRenderer,
            trialBBgDefaultColor,
            trialBBgDefaultColor.a,
            ref trialBBackgroundRuntimeMaterial
        );

        SyncInstructionFaderColors(
            trialAInstructionText,
            trialABackgroundRenderer,
            trialATextDefaultColor,
            trialABgDefaultColor,
            ref trialAInstructionFader
        );

        SyncInstructionFaderColors(
            trialBInstructionText,
            trialBBackgroundRenderer,
            trialBTextDefaultColor,
            trialBBgDefaultColor,
            ref trialBInstructionFader
        );

        Debug.Log("CUSTOM_HUD restaurado para o padrao.");
    }

    private static void ApplyRendererColor(
        Renderer targetRenderer,
        Color baseColor,
        float alpha,
        ref Material runtimeMaterial
    )
    {
        if (targetRenderer == null)
            return;

        Color finalColor = baseColor;
        finalColor.a = alpha;

        if (Application.isPlaying)
        {
            Material material = GetBackgroundMaterial(
                targetRenderer,
                ref runtimeMaterial
            );

            if (material != null)
            {
                material.color = finalColor;
            }

            return;
        }

        Material sharedMaterial = targetRenderer.sharedMaterial;
        if (sharedMaterial == null)
            return;

        string colorProperty = sharedMaterial.HasProperty("_BaseColor")
            ? "_BaseColor"
            : sharedMaterial.HasProperty("_Color")
                ? "_Color"
                : null;

        if (colorProperty == null)
            return;

        MaterialPropertyBlock propertyBlock = new MaterialPropertyBlock();
        targetRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(colorProperty, finalColor);
        targetRenderer.SetPropertyBlock(propertyBlock);
    }

    private static Material GetBackgroundMaterial(
        Renderer targetRenderer,
        ref Material runtimeMaterial
    )
    {
        if (targetRenderer == null)
            return null;

        if (!Application.isPlaying)
            return targetRenderer.sharedMaterial;

        if (runtimeMaterial == null)
        {
            runtimeMaterial = targetRenderer.material;
        }

        return runtimeMaterial;
    }

    private static void ClearEditorPreviewPropertyBlock(Renderer targetRenderer)
    {
        if (Application.isPlaying && targetRenderer != null)
        {
            targetRenderer.SetPropertyBlock(null);
        }
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = Mathf.Clamp01(alpha);
        return color;
    }

    private static void SyncInstructionFaderColors(
        TMP_Text instructionText,
        Renderer backgroundRenderer,
        Color textColor,
        Color backgroundColor,
        ref WorldInstructionFader cachedFader
    )
    {
        if (backgroundRenderer == null)
            return;

        if (cachedFader == null ||
            cachedFader.backgroundRenderer != backgroundRenderer)
        {
            cachedFader = null;

            WorldInstructionFader[] faders =
                FindObjectsOfType<WorldInstructionFader>(true);

            for (int i = 0; i < faders.Length; i++)
            {
                if (faders[i] != null &&
                    faders[i].backgroundRenderer == backgroundRenderer)
                {
                    cachedFader = faders[i];
                    break;
                }
            }
        }

        if (cachedFader != null)
        {
            cachedFader.SetVisibleColors(textColor, backgroundColor);
        }
    }

    private static bool TryCalculateScaleLimit(
        TMP_Text instructionText,
        Vector3 defaultLocalScale,
        Renderer backgroundRenderer,
        out float scaleLimit
    )
    {
        scaleLimit = 0f;

        if (instructionText == null || backgroundRenderer == null)
            return false;

        RectTransform textRectTransform = instructionText.rectTransform;
        if (textRectTransform == null ||
            Mathf.Approximately(defaultLocalScale.x, 0f) ||
            Mathf.Approximately(defaultLocalScale.y, 0f) ||
            Mathf.Approximately(defaultLocalScale.z, 0f))
        {
            return false;
        }

        Matrix4x4 defaultTextLocalToWorld = Matrix4x4.TRS(
            textRectTransform.localPosition,
            textRectTransform.localRotation,
            defaultLocalScale
        );

        if (textRectTransform.parent != null)
        {
            defaultTextLocalToWorld =
                textRectTransform.parent.localToWorldMatrix *
                defaultTextLocalToWorld;
        }

        Matrix4x4 backgroundLocalToDefaultTextLocal =
            defaultTextLocalToWorld.inverse *
            backgroundRenderer.transform.localToWorldMatrix;

        Bounds backgroundBounds = backgroundRenderer.localBounds;
        Vector3 minimum = backgroundBounds.min;
        Vector3 maximum = backgroundBounds.max;
        float backgroundMinX = float.PositiveInfinity;
        float backgroundMaxX = float.NegativeInfinity;
        float backgroundMinY = float.PositiveInfinity;
        float backgroundMaxY = float.NegativeInfinity;

        for (int x = 0; x < 2; x++)
        {
            for (int y = 0; y < 2; y++)
            {
                for (int z = 0; z < 2; z++)
                {
                    Vector3 corner = new Vector3(
                        x == 0 ? minimum.x : maximum.x,
                        y == 0 ? minimum.y : maximum.y,
                        z == 0 ? minimum.z : maximum.z
                    );

                    Vector3 projectedCorner =
                        backgroundLocalToDefaultTextLocal.MultiplyPoint3x4(
                            corner
                        );

                    backgroundMinX = Mathf.Min(
                        backgroundMinX,
                        projectedCorner.x
                    );

                    backgroundMaxX = Mathf.Max(
                        backgroundMaxX,
                        projectedCorner.x
                    );

                    backgroundMinY = Mathf.Min(
                        backgroundMinY,
                        projectedCorner.y
                    );

                    backgroundMaxY = Mathf.Max(
                        backgroundMaxY,
                        projectedCorner.y
                    );
                }
            }
        }

        Rect textRect = textRectTransform.rect;
        instructionText.ForceMeshUpdate(true, true);

        Bounds renderedTextBounds = instructionText.textBounds;
        if (IsFinite(renderedTextBounds.min) &&
            IsFinite(renderedTextBounds.max))
        {
            textRect.xMin = Mathf.Min(
                textRect.xMin,
                renderedTextBounds.min.x
            );

            textRect.xMax = Mathf.Max(
                textRect.xMax,
                renderedTextBounds.max.x
            );

            textRect.yMin = Mathf.Min(
                textRect.yMin,
                renderedTextBounds.min.y
            );

            textRect.yMax = Mathf.Max(
                textRect.yMax,
                renderedTextBounds.max.y
            );
        }

        float candidateLimit = float.PositiveInfinity;

        if (!TryAddEdgeLimit(
            textRect.xMin,
            backgroundMinX,
            ref candidateLimit
        ) ||
            !TryAddEdgeLimit(
                textRect.xMax,
                backgroundMaxX,
                ref candidateLimit
            ) ||
            !TryAddEdgeLimit(
                textRect.yMin,
                backgroundMinY,
                ref candidateLimit
            ) ||
            !TryAddEdgeLimit(
                textRect.yMax,
                backgroundMaxY,
                ref candidateLimit
            ))
        {
            return false;
        }

        if (float.IsInfinity(candidateLimit) ||
            float.IsNaN(candidateLimit) ||
            candidateLimit <= 0f)
        {
            return false;
        }

        scaleLimit = candidateLimit;
        return true;
    }

    private static bool IsFinite(Vector3 value)
    {
        return !float.IsNaN(value.x) &&
            !float.IsInfinity(value.x) &&
            !float.IsNaN(value.y) &&
            !float.IsInfinity(value.y) &&
            !float.IsNaN(value.z) &&
            !float.IsInfinity(value.z);
    }

    private static bool TryAddEdgeLimit(
        float textEdge,
        float backgroundEdge,
        ref float currentLimit
    )
    {
        if (Mathf.Abs(textEdge) <= Mathf.Epsilon)
            return true;

        float edgeLimit = backgroundEdge / textEdge;
        if (edgeLimit <= 0f ||
            float.IsNaN(edgeLimit) ||
            float.IsInfinity(edgeLimit))
        {
            return false;
        }

        currentLimit = Mathf.Min(currentLimit, edgeLimit);
        return true;
    }
}
