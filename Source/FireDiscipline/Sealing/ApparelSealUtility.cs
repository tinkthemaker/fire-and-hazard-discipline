using System.Runtime.CompilerServices;
using FireDiscipline.Core;
using RimWorld;
using Verse;

namespace FireDiscipline.Sealing;

/// <summary>
/// Weak-referenced pawn seal-state cache (zero dead-pawn leaks across long saves or reloads).
/// </summary>
public static class ApparelSealUtility
{
    private sealed class SealCacheEntry
    {
        public int SettingsVersion = -1;
        public bool IsSealed;
    }

    private static readonly ConditionalWeakTable<Pawn, SealCacheEntry> Cache = new();

    public static void InvalidatePawn(Pawn? pawn)
    {
        if (pawn != null)
        {
            Cache.Remove(pawn);
        }
    }

    public static bool IsPawnSealed(Pawn? pawn)
    {
        if (pawn == null)
        {
            return false;
        }

        FireDisciplineConfig cfg = FireDisciplineUtility.Config;
        if (!cfg.EnableApparelSealing || cfg.SealedBodyArmorDefs.Count == 0 || cfg.SealedHelmetDefs.Count == 0)
        {
            return false;
        }

        if (pawn.apparel == null)
        {
            return false;
        }

        SealCacheEntry entry = Cache.GetOrCreateValue(pawn);
        if (entry.SettingsVersion == cfg.SettingsVersion)
        {
            return entry.IsSealed;
        }

        bool hasBody = false;
        bool hasHelmet = false;
        List<Apparel> worn = pawn.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            string? defName = worn[i]?.def?.defName;
            if (defName == null)
            {
                continue;
            }

            if (!hasBody && cfg.SealedBodyArmorDefs.Contains(defName))
            {
                hasBody = true;
            }

            if (!hasHelmet && cfg.SealedHelmetDefs.Contains(defName))
            {
                hasHelmet = true;
            }

            if (hasBody && hasHelmet)
            {
                break;
            }
        }

        entry.IsSealed = hasBody && hasHelmet;
        entry.SettingsVersion = cfg.SettingsVersion;
        return entry.IsSealed;
    }
}
