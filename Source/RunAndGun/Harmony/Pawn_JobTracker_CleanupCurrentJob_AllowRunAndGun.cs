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
    [HarmonyPatch(typeof(Pawn_JobTracker), "CleanupCurrentJob")]
    public static class Pawn_JobTracker_CleanupCurrentJob_AllowRunAndGun
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var code = new List<CodeInstruction>(instructions);
            var matcher = new CodeMatcher(code);
            var curJobField = AccessTools.Field(typeof(Pawn_JobTracker), "curJob");

            matcher.MatchStartForward(new(OpCodes.Ldarg_0),
                new(OpCodes.Ldfld, AccessTools.Field(typeof(Pawn_JobTracker), "pawn")),
                new(OpCodes.Ldfld, AccessTools.Field(typeof(Pawn), "stances")),
                new(OpCodes.Callvirt, AccessTools.Method(typeof(Pawn_StanceTracker), "CancelBusyStanceSoft")));
            
            if (matcher.IsInvalid)
            {
                Log.Error("Unable to find the soft busy stance cancellation in Pawn_JobTracker.CleanupCurrentJob.");
                return code;
            }

            // Switch from curJob to local Job
            CodeInstruction savedJobStore = null;
            for (var index = matcher.Pos - 1; index >= 2; index--)
            {
                if (!code[index].IsStloc() ||
                    !code[index - 1].LoadsField(curJobField) ||
                    code[index - 2].opcode != OpCodes.Ldarg_0) 
                    continue;
                
                savedJobStore = code[index];
                break;
            }

            if (savedJobStore == null)
            {
                Log.Error("Unable to find local Job being set to curJob");
                return code;
            }
            
            var cancelBusyStance = generator.DefineLabel();
            matcher.AddLabels([cancelBusyStance]);
            var skipCancellation = generator.DefineLabel();
            matcher.InstructionAt(4).labels.Add(skipCancellation);
            
            var loadSavedJob = CodeInstruction.LoadLocal(savedJobStore.LocalIndex());

            matcher.Insert(
                loadSavedJob,
                new CodeInstruction(OpCodes.Brfalse_S, cancelBusyStance),
                loadSavedJob,
                new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(Job), "def")),
                new CodeInstruction(OpCodes.Ldsfld, AccessTools.Field(typeof(JobDefOf), nameof(JobDefOf.Goto))),
                new CodeInstruction(OpCodes.Bne_Un_S, cancelBusyStance),
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(Pawn_JobTracker), "pawn")),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Extensions), "RunAndGunEnabled")),
                new CodeInstruction(OpCodes.Brtrue_S, skipCancellation));

            return matcher.Instructions();
        }
    }
}
