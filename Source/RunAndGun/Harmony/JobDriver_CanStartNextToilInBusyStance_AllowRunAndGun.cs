using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using Verse.AI;

namespace RunAndGun.Harmony
{
    [HarmonyPatch(typeof(JobDriver), "CanStartNextToilInBusyStance", MethodType.Getter)]
    public static class JobDriver_CanStartNextToilInBusyStance_AllowRunAndGun
    {
        [HarmonyPostfix]
        public static void Postfix(JobDriver __instance, List<Toil> ___toils, ref bool __result)
        {
            if (__result)
                return;

            var hasNextToil = ___toils != null && __instance.CurToilIndex + 1 < ___toils.Count;
            if (!hasNextToil || __instance.job?.def != JobDefOf.Goto)
                return;

            __result = __instance.pawn.RunAndGunEnabled();
        }
    }
}
