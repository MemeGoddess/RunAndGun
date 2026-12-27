using RimWorld;
using Verse;

namespace RunAndGun.Harmony
{
    static class Verb_TryStartCastOn
    {
        static bool Prefix(Verb __instance)
        {
            // Combat Extended's compatibility transpiler locates this type test and its brtrue.
            // Keep the marker while allowing vanilla's TryStartCastOn to run unchanged.
            
            // This is written exactly like this so CE thinks it's still patching it, even when it doesn't need to anymore.
            var stance = __instance.CasterPawn?.stances?.curStance;
            // ReSharper disable once ConditionIsAlwaysTrueOrFalse
            return stance is Stance_RunAndGun || !(stance is Stance_RunAndGun);
        }
    }
}
