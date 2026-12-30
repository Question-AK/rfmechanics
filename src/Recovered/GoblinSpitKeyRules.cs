using System;

namespace rfmechanics;

public static class GoblinSpitKeyRules
{
    public static GoblinSpitAction Decide(bool inClamberStance, bool clutterInAim, bool heldIsMeleeWeapon, bool coatEnabled)
    {
        if (inClamberStance)
        {
            return GoblinSpitAction.None;
        }
        if (clutterInAim)
        {
            return GoblinSpitAction.Repair;
        }
        if (heldIsMeleeWeapon & coatEnabled)
        {
            return GoblinSpitAction.Coat;
        }
        return GoblinSpitAction.None;
    }

    public static bool ModifiersMatch(bool mapCtrl, bool mapShift, bool mapAlt, bool heldCtrl, bool heldShift, bool heldAlt)
    {
        if (mapCtrl == heldCtrl && mapShift == heldShift)
        {
            return mapAlt == heldAlt;
        }
        return false;
    }

    public static bool IsMeleeWeapon(string toolName, bool matchesDaggerCodes)
    {
        if (matchesDaggerCodes)
        {
            return true;
        }
        if (string.IsNullOrEmpty(toolName))
        {
            return false;
        }
        string[] array = new string[6] { "sword", "spear", "axe", "knife", "club", "mace" };
        for (int i = 0; i < array.Length; i++)
        {
            if (string.Equals(toolName, array[i], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
