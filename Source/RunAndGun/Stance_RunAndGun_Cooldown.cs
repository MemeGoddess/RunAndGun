using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using JetBrains.Annotations;
using Verse;
using Verse.AI;
using RimWorld;
using RunAndGun.Utilities;

namespace RunAndGun
{
    [Obsolete("Run and Gun no longer needs it's own stance type")]
    [PublicAPI]
    class Stance_RunAndGun_Cooldown : Stance_Cooldown
    {
        public Stance_RunAndGun_Cooldown() : base() { }

        public Stance_RunAndGun_Cooldown(int ticks, LocalTargetInfo focusTarg, Verb verb) : base(ticks, focusTarg, verb)
        {
            Log.WarningOnce("Something is setting a new Stance_RunAndGun_Cooldown, this is obsolete, and is not required anymore", 789043250);
        }
    }
}
