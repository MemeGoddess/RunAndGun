using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using JetBrains.Annotations;
using Verse;
using Verse.AI;
using RimWorld;

namespace RunAndGun
{
    [Obsolete]
    [PublicAPI]
    class Stance_RunAndGun : Stance_Warmup
    {
        public Stance_RunAndGun() { }
        public Stance_RunAndGun(int ticks, LocalTargetInfo focusTarg, Verb verb) : base(ticks, focusTarg, verb)
        {
            Log.WarningOnce("Something is setting a new Stance_RunAndGun, this is obsolete, and is not required anymore", 789043251);
        }
    }

}
