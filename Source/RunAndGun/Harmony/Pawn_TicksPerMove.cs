using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Verse;
using HarmonyLib;
using RimWorld;

namespace RunAndGun.Harmony
{
    [HarmonyPatch(typeof(Pawn), "TicksPerMove")]
    static class Pawn_TicksPerMove
    {
        static void Postfix(Pawn __instance, ref float __result)
        {
            var stances = __instance?.stances;
            if (stances?.curStance is not Stance_Busy) 
                return;

            if (!__instance.pather.MovingNow || !__instance.RunAndGunEnabled())
                return;

            var penalty = HasLightWeapon(__instance) 
                ? RunAndGun.settings.movementPenaltyLight 
                : RunAndGun.settings.movementPenaltyHeavy;
            
            var factor = (float)(100 + penalty) / 100;
            __result = (int)Math.Floor(__result * factor);
        }

        private static bool HasLightWeapon(Pawn pawn)
        {
            if (pawn.equipment?.Primary == null) 
                return false;
            
            var found = RunAndGun.settings.selectedWeapons.TryGetValue(pawn.equipment.Primary.def.defName, out var value);
            return found && !value.isSelected;
        }
    }
}
