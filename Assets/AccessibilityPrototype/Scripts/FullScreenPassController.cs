using UnityEngine;
using UnityEngine.Rendering.Universal;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class FullScreenPassController : MonoBehaviour
{
    [Header("Renderer URP")]
    public UniversalRendererData rendererData;

    [Header("Indice da feature")]
    public int featureIndex = 0;

    public void SetFilterEnabled(bool enabled)
    {
        if (!TryGetFeature(out FullScreenPassRendererFeature feature))
            return;

        feature.SetActive(enabled);
        MarkRendererDataDirty();
    }

    public void SetPassMaterial(Material newMaterial)
    {
        if (newMaterial == null)
            return;
        if (!TryGetFeature(out FullScreenPassRendererFeature feature))
            return;

        feature.passMaterial = newMaterial;
        MarkRendererDataDirty();
    }

    private bool TryGetFeature(out FullScreenPassRendererFeature feature)
    {
        feature = null;

        if (rendererData == null)
            return false;
        if (featureIndex < 0 || featureIndex >= rendererData.rendererFeatures.Count)
            return false;

        feature = rendererData.rendererFeatures[featureIndex] as FullScreenPassRendererFeature;
        return feature != null;
    }

    private void MarkRendererDataDirty()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying && rendererData != null)
            EditorUtility.SetDirty(rendererData);
#endif
    }
}
