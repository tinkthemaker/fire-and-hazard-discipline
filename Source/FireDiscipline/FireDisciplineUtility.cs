using FireDiscipline.Core;
using RimWorld;
using Verse;

namespace FireDiscipline;

public static class FireDisciplineUtility
{
    private static readonly HashSet<int> ManualAllowBeatFireIds = new();

    public static FireDisciplineConfig Config => FireDisciplineMod.Settings.Config;

    public static bool IsBeatFireOverrideActive(Pawn? pawn)
        => pawn != null && ManualAllowBeatFireIds.Contains(pawn.thingIDNumber);

    public static void SetBeatFireOverride(Pawn? pawn, bool allowBeatFire)
    {
        if (pawn == null)
        {
            return;
        }

        if (allowBeatFire)
        {
            ManualAllowBeatFireIds.Add(pawn.thingIDNumber);
        }
        else
        {
            ManualAllowBeatFireIds.Remove(pawn.thingIDNumber);
        }
    }

    public static void ClearBeatFireOverride(Pawn? pawn)
    {
        if (pawn != null)
        {
            ManualAllowBeatFireIds.Remove(pawn.thingIDNumber);
        }
    }

    public static bool IsFireproofCandidate(Pawn? pawn)
    {
        if (pawn == null)
        {
            return false;
        }

        float flammability = pawn.GetStatValue(StatDefOf.Flammability, applyPostProcess: true);
        return !pawn.FlammableNow || flammability <= Config.FireIgnoreThreshold;
    }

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
            Config,
            isSelfBurning: pawn.IsBurning(),
            manualAllowBeatFireOverride: IsBeatFireOverrideActive(pawn));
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

    public static (int AddedBodies, int AddedHelmets) AutoDetectModdedSealedApparel()
    {
        int addedBodies = 0;
        int addedHelmets = 0;
        StatDef? vacStat = DefDatabase<StatDef>.GetNamedSilentFail("VacuumResistance");

        List<ThingDef> allDefs = DefDatabase<ThingDef>.AllDefsListForReading;
        for (int i = 0; i < allDefs.Count; i++)
        {
            ThingDef def = allDefs[i];
            if (!def.IsApparel || def.apparel?.bodyPartGroups == null)
            {
                continue;
            }

            var groups = def.apparel.bodyPartGroups;
            bool coversTorso = groups.Contains(BodyPartGroupDefOf.Torso);
            bool coversFullHead = groups.Contains(BodyPartGroupDefOf.FullHead);
            float vac = vacStat != null ? def.GetStatValueAbstract(vacStat) : 0f;
            float sharp = def.GetStatValueAbstract(StatDefOf.ArmorRating_Sharp);

            var info = new ApparelCandidateInfo(
                def.defName,
                def.label,
                coversTorso,
                coversFullHead,
                (int)def.techLevel,
                vac,
                sharp);

            SealedSlot slot = SealedApparelDetector.DetectSlot(info);
            if (slot == SealedSlot.Body && Config.SealedBodyArmorDefs.Add(def.defName))
            {
                addedBodies++;
            }
            else if (slot == SealedSlot.Helmet && Config.SealedHelmetDefs.Add(def.defName))
            {
                addedHelmets++;
            }
        }

        if (addedBodies > 0 || addedHelmets > 0)
        {
            Config.BumpVersion();
        }

        return (addedBodies, addedHelmets);
    }
}
