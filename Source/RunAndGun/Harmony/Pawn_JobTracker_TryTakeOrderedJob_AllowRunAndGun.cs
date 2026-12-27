using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RunAndGun.Harmony
{
    [HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.TryTakeOrderedJob))]
    public static class Pawn_JobTracker_TryTakeOrderedJob_AllowRunAndGun
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var codeInstructions = instructions.ToList();
            var matcher = new CodeMatcher(codeInstructions);

            matcher.MatchStartForward(
                new CodeMatch(OpCodes.Ldarg_0),
                new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Pawn_JobTracker), "pawn")),
                new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Pawn), "stances")),
                new CodeMatch(OpCodes.Callvirt,
                    AccessTools.Method(typeof(Pawn_StanceTracker), "CancelBusyStanceSoft")));
            if (matcher.IsInvalid)
            {
                Log.Error("Unable to find the soft busy stance cancellation in Pawn_JobTracker.TryTakeOrderedJob.");
                return codeInstructions;
            }

            // New job
            var continuationIndex = matcher.Pos + 4;
            if (continuationIndex >= matcher.Instructions().Count)
            {
                Log.Error("Unable to find the continuation after CancelBusyStanceSoft in Pawn_JobTracker.TryTakeOrderedJob.");
                return codeInstructions;
            }
            
            var continuation = matcher.Instructions()[continuationIndex];
            var skipCancellation = generator.DefineLabel();
            var cancelBusyStance = generator.DefineLabel();
            continuation.labels.Add(skipCancellation);
            matcher.AddLabels(new[] { cancelBusyStance });

            matcher.Insert(
                new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Brfalse_S, cancelBusyStance),
                new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(Job), "def")),
                new CodeInstruction(OpCodes.Ldsfld, AccessTools.Field(typeof(JobDefOf), nameof(JobDefOf.Goto))),
                new CodeInstruction(OpCodes.Bne_Un_S, cancelBusyStance),
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(Pawn_JobTracker), "pawn")),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Extensions), "RunAndGunEnabled")),
                new CodeInstruction(OpCodes.Brtrue_S, skipCancellation));

            if (matcher.IsInvalid)
            {
                Log.Error("Invalid state after inserting SkipBusyStance call");
                return codeInstructions;
            }

            return matcher.Instructions();
        }
    }
}
