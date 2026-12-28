using FireDiscipline.Core;
using RimWorld;
using Verse;

namespace FireDiscipline;

public static class FireDisciplineUtility
{
    public static FireDisciplineConfig Config => FireDisciplineMod.Settings.Config;

    public static bool AllowAutoBeatFire(bool vanillaAllow, Pawn? pawn)
    {
        if (!vanillaAllow || pawn == null)
        {
            return false;
        }

        return !ShouldSuppressAutoBeatFire(pawn);
    }

    public static bool ShouldSuppressAutoBeatFire(Pawn pawn)
    {
        float flammability = pawn.GetStatValue(StatDefOf.Flammability, applyPostProcess: true);
        return AutoBeatFirePolicy.ShouldSuppressAutoBeatFire(
            pawn.FlammableNow,
            flammability,
            pawn.IsColonist,
            pawn.Drafted,
            Config);
    }

    public static bool IsFirePathExempt(Pawn? pawn)
    {
        if (pawn == null || !Config.EnableFirePathBypass)
        {
            return false;
        }

        float flammability = pawn.GetStatValue(StatDefOf.Flammability, applyPostProcess: true);
        return AutoBeatFirePolicy.IsFirePathExempt(pawn.FlammableNow, flammability, Config);
    }
}
