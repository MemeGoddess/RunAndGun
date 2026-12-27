using Verse;

namespace RunAndGun;

public static class CompatibilityHelper
{
    public static bool CombatExtendedInstalled = ModLister.AnyModActiveNoSuffix(["CETeam.CombatExtended"]);
}