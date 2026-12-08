using UnityEngine;

public class ConditionVisibility : MonoBehaviour
{
    public ConditionManager.AccessibilityCondition visibleInCondition =
        ConditionManager.AccessibilityCondition.Redundancy;

    public void UpdateVisibility(ConditionManager.AccessibilityCondition currentCondition)
    {
        gameObject.SetActive(currentCondition == visibleInCondition);
    }
}