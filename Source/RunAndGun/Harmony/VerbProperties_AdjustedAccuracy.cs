using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Verse;
using HarmonyLib;
using RimWorld;

namespace RunAndGun.Harmony
{
    [HarmonyPatch(typeof(VerbProperties), "AdjustedAccuracy")]
    static class VerbProperties_AdjustedAccuracy
    {
        static void Postfix(VerbProperties __instance, ref Thing equipment, ref float __result)
        {
            if (equipment?.holdingOwner?.Owner is not Pawn_EquipmentTracker eqt)
                return;

            var pawn = eqt.pawn;
            var stances = pawn?.stances;
            if (stances?.curStance is not Stance_Busy) 
                return;

            if (!pawn.pather.MovingNow || !pawn.RunAndGunEnabled())
                return;
            
            var value = RunAndGun.settings.accuracyPenalty;
            var factor = ((float)(100 - value) / 100);
            __result *= factor;
        }
    }
}
