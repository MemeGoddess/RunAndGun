using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RunAndGun.Harmony
{
    [HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.StartJob))]
    public static class Pawn_JobTracker_StartJob_AllowRunAndGun
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var matcher = new CodeMatcher(instructions);

            matcher.MatchStartForward(
                    new CodeMatch(OpCodes.Ldarg_S),
                    new CodeMatch(OpCodes.Brfalse_S),
                    new CodeMatch(OpCodes.Ldarg_0),
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Pawn_JobTracker), "pawn")),
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Pawn), "stances")),
                    new CodeMatch(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(Pawn_StanceTracker), nameof(Pawn_StanceTracker.FullBodyBusy))),
                    new CodeMatch(OpCodes.Brfalse_S), // 6
                    new CodeMatch(OpCodes.Ldarg_0),
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Pawn_JobTracker), "pawn")),
                    new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Pawn), "stances")),
                    new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(Pawn_StanceTracker), "CancelBusyStanceHard")))
                .ThrowIfInvalid("Could not find the busy stance cancellation check in Pawn_JobTracker.StartJob.");
            
            matcher.Advance(6);
            var continuation = matcher.Instruction.operand;
            var cancelBusyStance = generator.DefineLabel();
            matcher.Advance(1).AddLabels(new[] { cancelBusyStance }).Insert(
                new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Brfalse_S, cancelBusyStance),
                new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(Job), "def")),
                new CodeInstruction(OpCodes.Ldsfld, AccessTools.Field(typeof(JobDefOf), nameof(JobDefOf.Goto))),
                new CodeInstruction(OpCodes.Bne_Un_S, cancelBusyStance),
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(Pawn_JobTracker), "pawn")),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Extensions), "RunAndGunEnabled")),
                new CodeInstruction(OpCodes.Brtrue_S, continuation));

            return matcher.Instructions();
        }
    }
}
