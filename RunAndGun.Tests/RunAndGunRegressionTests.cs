using System.Reflection;
using DevTools.Testing;
using DevTools.Testing.Utils;
using RimWorld;
using Verse;
using Verse.AI;

namespace RunAndGun.Tests;

[TestFixture(TestType.Playing)]
public class RunAndGunRegressionTests
{
    private const string TestWeaponDefName = "Gun_AssaultRifle";
    private const BindingFlags StaticNonPublic = BindingFlags.Static | BindingFlags.NonPublic;
    private const BindingFlags InstanceNonPublic = BindingFlags.Instance | BindingFlags.NonPublic;

    [Test]
    public void GotoAutoAttackDoesNotReplaceVanillaWarmupStance()
    {
        Map map = Find.CurrentMap;
        Pawn pawn = SpawnColonist(map, map.Center);
        Pawn warmupTarget = PawnKindDefOf.Colonist.AsBuilder()
            .WithFaction(Faction.OfPlayer)
            .WithMap(map)
            .WithLocation(map.Center + new IntVec3(7, 0, 0))
            .Spawn();
        Pawn newTarget = PawnKindDefOf.Colonist.AsBuilder()
            .WithFaction(Faction.OfAncientsHostile)
            .WithGear(ThingDef.Named(TestWeaponDefName))
            .WithMap(map)
            .WithLocation(map.Center + new IntVec3(3, 0, 0))
            .Spawn();

        try
        {
            pawn.drafter.Drafted = true;
            pawn.drafter.FireAtWill = true;
            pawn.TryGetComp<CompRunAndGun>()!.isEnabled = true;
            pawn.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Goto, map.Center + new IntVec3(0, 0, 2)), JobCondition.InterruptForced);

            Verb verb = pawn.TryGetAttackVerb(null)!;
            var targetScanFlags = TargetScanFlags.NeedLOSToPawns | TargetScanFlags.NeedLOSToNonPawns |
                                  TargetScanFlags.NeedThreat | TargetScanFlags.NeedAutoTargetable;
            IAttackTarget? attackTarget = AttackTargetFinder.BestShootTargetFromCurrentPosition(pawn, targetScanFlags, null, 0f, 9999f);
            Expect.AreEqual(JobDefOf.Goto, pawn.jobs.curJob.def, "The pawn must still be doing Goto when the retry runs.");
            Expect.IsTrue(pawn.TryGetComp<CompRunAndGun>()!.isEnabled, "The test pawn must have RunAndGun enabled.");
            Expect.IsNotNull(attackTarget, "The retry must find an attack target.");
            Expect.IsTrue(ReferenceEquals(newTarget, attackTarget), "The retry must find a target different from the current warmup target.");
            var originalWarmup = new Stance_Warmup(1000, warmupTarget, verb);
            pawn.stances.SetStance(originalWarmup);
            Expect.IsTrue(pawn.stances.FullBodyBusy,
                "Vanilla warmup must be busy so Pawn.TryStartAttack rejects another Goto auto-attack attempt.");

            MethodInfo checkForAutoAttack = typeof(CompRunAndGun).Assembly
                .GetType("RunAndGun.Harmony.JobDriver_SetupToils", throwOnError: true)!
                .GetMethod("checkForAutoAttack", StaticNonPublic)!;
            checkForAutoAttack.Invoke(null, [pawn.jobs.curDriver]);

            Expect.IsTrue(ReferenceEquals(originalWarmup, pawn.stances.curStance),
                "A Goto auto-attack retry must leave an active vanilla warmup untouched.");
        }
        finally
        {
            newTarget.Destroy();
            warmupTarget.Destroy();
            pawn.Destroy();
        }
    }

    [Test]
    public void StunnedRunAndGunPawnDoesNotAdvanceAlongPath()
    {
        Map map = Find.CurrentMap;
        IntVec3 start = GenRadial.RadialCellsAround(map.Center, 1f, 8f)
            .First(cell => IsOpenCell(map, cell));
        Pawn pawn = SpawnColonist(map, start);

        try
        {
            pawn.TryGetComp<CompRunAndGun>()!.isEnabled = true;
            IntVec3 nextCell = default;
            IntVec3 destination = default;
            bool foundRoute = false;
            foreach (IntVec3 direction in new[] { IntVec3.East, IntVec3.West, IntVec3.North, IntVec3.South })
            {
                IntVec3 candidateNextCell = start + direction;
                IntVec3 candidateDestination = candidateNextCell + direction;
                if (!IsOpenCell(map, candidateNextCell) || !IsOpenCell(map, candidateDestination))
                    continue;

                nextCell = candidateNextCell;
                destination = candidateDestination;
                foundRoute = true;
                break;
            }

            Expect.IsTrue(foundRoute, "The test requires two open cells in a straight path from the pawn.");
            pawn.pather.StartPath(destination, PathEndMode.OnCell);
            Expect.IsTrue(pawn.pather.Moving, "The pawn must have an active path before testing the busy-stance guard.");

            // Avoid relying on the asynchronous pathfinder in this regression test. Give the pather a
            // minimal ready path and force it to be at the point where it would enter the next cell.
            pawn.pather.DisposeAndClearCurPathRequest();
            pawn.pather.curPath = new PawnPath();
            pawn.pather.nextCell = nextCell;
            pawn.pather.nextCellCostLeft = 0f;
            pawn.pather.nextCellCostTotal = 1f;
            typeof(Pawn_PathFollower).GetField("cachedWillCollideNextCell", InstanceNonPublic)!
                .SetValue(pawn.pather, false);

            pawn.stances.stunner.StunFor(300, pawn);
            Expect.IsTrue(pawn.stances.FullBodyBusy, "The stun must engage the full-body busy guard.");
            pawn.pather.PatherTick();

            Expect.AreEqual(start, pawn.Position,
                "RunAndGun must not bypass the path follower's FullBodyBusy guard while its pawn is stunned.");
        }
        finally
        {
            pawn.Destroy();
        }
    }

    [Test]
    public void VanillaWarmupReceivesRunAndGunMovementPenalty()
    {
        AssertMovementPenaltyInVanillaStance(useWarmup: true);
    }

    [Test]
    public void VanillaCooldownReceivesRunAndGunMovementPenalty()
    {
        AssertMovementPenaltyInVanillaStance(useWarmup: false);
    }

    [Test]
    public void VanillaWarmupReceivesRunAndGunAccuracyPenalty()
    {
        AssertAccuracyPenaltyInVanillaStance(useWarmup: true);
    }

    [Test]
    public void VanillaCooldownReceivesRunAndGunAccuracyPenalty()
    {
        AssertAccuracyPenaltyInVanillaStance(useWarmup: false);
    }

    private static Pawn SpawnColonist(Map map, IntVec3 location) => PawnKindDefOf.Colonist.AsBuilder()
        .WithGear(ThingDef.Named(TestWeaponDefName))
        .WithWorkMaxed(WorkTypeDefOf.Hunting)
        .WithMap(map)
        .WithLocation(location)
        .Spawn();

    private static bool IsOpenCell(Map map, IntVec3 cell) =>
        cell.InBounds(map) && cell.Walkable(map) && !cell.GetThingList(map).Any(thing => thing is Pawn);

    private static void AssertMovementPenaltyInVanillaStance(bool useWarmup)
    {
        Pawn pawn = SpawnColonist(Find.CurrentMap, Find.CurrentMap.Center);
        int originalHeavyPenalty = RunAndGun.settings.movementPenaltyHeavy;
        int originalLightPenalty = RunAndGun.settings.movementPenaltyLight;

        try
        {
            pawn.TryGetComp<CompRunAndGun>()!.isEnabled = true;
            RunAndGun.settings.movementPenaltyHeavy = 50;
            RunAndGun.settings.movementPenaltyLight = 50;
            SetVanillaCombatStance(pawn, useWarmup);
            pawn.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Goto, pawn.Position + IntVec3.East), JobCondition.InterruptForced);
            Expect.IsTrue(useWarmup ? pawn.stances.curStance is Stance_Warmup : pawn.stances.curStance is Stance_Cooldown,
                "The test must retain the requested vanilla combat stance.");

            object?[] arguments = [pawn, 10f];
            typeof(CompRunAndGun).Assembly
                .GetType("RunAndGun.Harmony.Pawn_TicksPerMove", throwOnError: true)!
                .GetMethod("Postfix", StaticNonPublic)!
                .Invoke(null, arguments);

            Expect.AreEqual(15f, (float)arguments[1]!,
                $"The movement penalty should apply during vanilla {(useWarmup ? "warmup" : "cooldown")}.");
        }
        finally
        {
            RunAndGun.settings.movementPenaltyHeavy = originalHeavyPenalty;
            RunAndGun.settings.movementPenaltyLight = originalLightPenalty;
            pawn.Destroy();
        }
    }

    private static void AssertAccuracyPenaltyInVanillaStance(bool useWarmup)
    {
        Pawn pawn = SpawnColonist(Find.CurrentMap, Find.CurrentMap.Center);
        int originalPenalty = RunAndGun.settings.accuracyPenalty;

        try
        {
            pawn.TryGetComp<CompRunAndGun>()!.isEnabled = true;
            RunAndGun.settings.accuracyPenalty = 25;
            SetVanillaCombatStance(pawn, useWarmup);
            pawn.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Goto, pawn.Position + IntVec3.East), JobCondition.InterruptForced);

            ThingWithComps weapon = pawn.equipment.Primary!;
            Expect.IsTrue(weapon.holdingOwner?.Owner is Pawn_EquipmentTracker,
                "The weapon must be owned by the pawn's equipment tracker for accuracy adjustment.");
            Expect.IsTrue(useWarmup ? pawn.stances.curStance is Stance_Warmup : pawn.stances.curStance is Stance_Cooldown,
                "The test must retain the requested vanilla combat stance.");
            VerbProperties verbProperties = weapon.def.Verbs.First();
            object?[] arguments = [verbProperties, weapon, 1f];
            typeof(CompRunAndGun).Assembly
                .GetType("RunAndGun.Harmony.VerbProperties_AdjustedAccuracy", throwOnError: true)!
                .GetMethod("Postfix", StaticNonPublic)!
                .Invoke(null, arguments);

            Expect.AreEqual(0.75f, (float)arguments[2]!,
                $"The accuracy penalty should apply during vanilla {(useWarmup ? "warmup" : "cooldown")}.");
        }
        finally
        {
            RunAndGun.settings.accuracyPenalty = originalPenalty;
            pawn.Destroy();
        }
    }

    private static void SetVanillaCombatStance(Pawn pawn, bool useWarmup)
    {
        Verb verb = pawn.TryGetAttackVerb(null)!;
        var target = new LocalTargetInfo(pawn.Position + IntVec3.East);
        Stance stance = useWarmup
            ? new Stance_Warmup(100, target, verb)
            : new Stance_Cooldown(100, target, verb);
        pawn.stances.SetStance(stance);
    }
}
