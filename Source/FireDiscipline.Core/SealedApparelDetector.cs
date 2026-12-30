namespace FireDiscipline.Core;

public enum SealedSlot
{
    None = 0,
    Body = 1,
    Helmet = 2
}

public readonly record struct ApparelCandidateInfo(
    string DefName,
    string? Label,
    bool CoversTorso,
    bool CoversFullHead,
    int TechLevelValue,
    float VacuumResistance,
    float ArmorRatingSharp);

/// <summary>
/// Heuristic detector for modded sealed armor and helmets across any active modlist.
/// Keeps low-tech cloth, tribal, and standard flak apparel out of the sealed lists.
/// </summary>
public static class SealedApparelDetector
{
    public const int SpacerTechLevel = 5; // RimWorld.TechLevel.Spacer

    private static readonly string[] SealedKeywords =
    [
        "vacsuit",
        "spacesuit",
        "voidsuit",
        "eva suit",
        "eva helmet",
        "sealed",
        "hazmat",
        "envirosuit",
        "cataphract",
        "marine armor",
        "marine helmet",
        "recon armor",
        "recon helmet",
        "mechlord",
        "phoenix armor"
    ];

    public static SealedSlot DetectSlot(ApparelCandidateInfo info)
    {
        if (string.IsNullOrWhiteSpace(info.DefName))
        {
            return SealedSlot.None;
        }

        // High-confidence Odyssey vacuum resistance gear qualifies regardless of tech level label.
        bool hasVacSeal = info.VacuumResistance >= 0.20f;
        // Spacer/Ultratech armor with real protective plating.
        bool isHighTechArmor = info.TechLevelValue >= SpacerTechLevel && info.ArmorRatingSharp >= 0.50f;
        bool hasKeyword = MatchesKeyword(info.DefName) || MatchesKeyword(info.Label);

        if (!hasVacSeal && !isHighTechArmor && !(hasKeyword && info.TechLevelValue >= 4))
        {
            return SealedSlot.None;
        }

        // Prefer helmet when strictly full-head without torso coverage.
        if (info.CoversFullHead && !info.CoversTorso)
        {
            return SealedSlot.Helmet;
        }

        if (info.CoversTorso)
        {
            return SealedSlot.Body;
        }

        return SealedSlot.None;
    }

    private static bool MatchesKeyword(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        for (int i = 0; i < SealedKeywords.Length; i++)
        {
            if (value.Contains(SealedKeywords[i], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
