using UnityEngine;

public enum TraversalAbility
{
    Dash,
    WallJump,
    LedgeGrab,
    Vault,
    Slide,
    CombatEvade
}

[DisallowMultipleComponent]
public class TraversalAbilities : MonoBehaviour
{
    [Header("Traversal Unlocks")]
    public bool Dash = true;
    public bool WallJump = true;
    public bool LedgeGrab = true;
    public bool Vault = true;
    public bool Slide = true;
    public bool CombatEvade = true;

    public bool HasAbility(TraversalAbility ability)
    {
        switch (ability)
        {
            case TraversalAbility.Dash:
                return Dash;
            case TraversalAbility.WallJump:
                return WallJump;
            case TraversalAbility.LedgeGrab:
                return LedgeGrab;
            case TraversalAbility.Vault:
                return Vault;
            case TraversalAbility.Slide:
                return Slide;
            case TraversalAbility.CombatEvade:
                return CombatEvade;
            default:
                return true;
        }
    }
}
