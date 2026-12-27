using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using Verse;
using Verse.AI;
using RimWorld;


namespace RunAndGun.Harmony
{
    [HarmonyPatch(typeof(JobDriver), "SetupToils")]
    static class JobDriver_SetupToils
    {
        static void Postfix(JobDriver __instance, List<Toil> ___toils)
        {
            if(!(__instance is JobDriver_Goto jobDriver))
                return;

            if (!___toils.Any()) 
                return;

            var toil = ___toils.ElementAt(0);
            toil.AddPreTickAction(delegate
            {
                if (jobDriver.pawn != null && 
                    jobDriver.pawn.IsHashIntervalTick(10) && 
                    !jobDriver.pawn.IsBurning() && 
                    (jobDriver.pawn.Drafted || !jobDriver.pawn.IsColonist) && !jobDriver.pawn.Downed) 
                    checkForAutoAttack(jobDriver);
            });
        }
        static void checkForAutoAttack(JobDriver_Goto __instance)
        {
            var pawn = __instance.pawn;
            if (pawn == null
                || (__instance.pawn.story is { } tracker &&
                    tracker.DisabledWorkTagsBackstoryAndTraits.HasFlag(WorkTags.Violent))
                || pawn.Faction == null
                || pawn.stances.curStance is Stance_Busy
                || pawn.jobs.curJob.def != JobDefOf.Goto
                || pawn.drafter is { FireAtWill: false })
                return;
                    
            if (!pawn.RunAndGunEnabled())
                return;
            
            var verb = pawn.TryGetAttackVerb(null);
            if (verb == null) 
                return;
            
            var targetScanFlags = TargetScanFlags.NeedLOSToPawns | TargetScanFlags.NeedLOSToNonPawns | TargetScanFlags.NeedThreat | TargetScanFlags.NeedAutoTargetable;
            if (verb.IsIncendiary_Ranged()) 
                targetScanFlags |= TargetScanFlags.NeedNonBurning;
            
            var thing = (Thing)AttackTargetFinder.BestShootTargetFromCurrentPosition(pawn, targetScanFlags, null, 0f, 9999f);
            if (thing != null && !(verb.IsMeleeAttack && pawn.CanReachImmediate(thing, PathEndMode.Touch))) //Don't allow melee attacks, but take into account ranged animals or dual wield users
                pawn.TryStartAttack(thing);
        }

    }

}
