using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;
using Verse.AI;

namespace RunAndGun.Harmony
{
    [HarmonyPatch(typeof(Pawn_PathFollower), nameof(Pawn_PathFollower.PatherTick))]
    public static class Pawn_PatherFollower_AllowRunAndGun
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            CodeInstruction[] codeInstructions = [.. instructions];
            var matcher = new CodeMatcher(codeInstructions);

            MethodInfo[] potentialMethodCalls =
            [ 
                AccessTools.PropertyGetter(typeof(Pawn_StanceTracker), nameof(Pawn_StanceTracker.FullBodyBusy)),
                AccessTools.Method("CombatMotion.MeleeFootwork:PathBusy"),
                AccessTools.Method("CombatMotion.MovingFire:PathBusy"),
                AccessTools.Method("CombatMotion.SideFireDash:PathBusy")
            ];

            MethodInfo[] methodCalls = [.. potentialMethodCalls.Where(x => x != null)];

            matcher.MatchStartForward(
                new CodeMatch(OpCodes.Ldarg_0),
                new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Pawn_PathFollower), "pawn")),
                new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Pawn), "stances")),
                new CodeMatch(inst => methodCalls.Any(inst.Calls)),
                new CodeMatch(OpCodes.Brfalse_S));

            if (matcher.IsInvalid)
            {
                Log.Error("Unable to find the FullBodyBusy check in Pawn_PathFollower.PatherTick.");
                return codeInstructions;
            }

            // Insert after the original FullBodyBusy check
            matcher.Advance(4);
            var continuation = matcher.Instruction.operand;
            matcher.Advance(1).Insert(
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(Pawn_PathFollower), "pawn")),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Extensions), nameof(Extensions.CanRunAndGunNow))),
                new CodeInstruction(OpCodes.Brtrue_S, continuation));

            return matcher.Instructions();
        }
    }
}
