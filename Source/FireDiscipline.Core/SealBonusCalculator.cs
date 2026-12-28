namespace FireDiscipline.Core;

public static class SealBonusCalculator
{
    public static float ApplyFlammability(float currentValue, bool isPawn, bool isSealed, FireDisciplineConfig config)
    {
        if (!config.EnableApparelSealing || !isPawn || !isSealed)
        {
            return currentValue;
        }

        return Math.Max(0f, currentValue + config.SealingFlammabilityOffset);
    }

    public static float ApplyVacuumResistance(float currentValue, bool isPawn, bool isSealed, bool odysseyActive, FireDisciplineConfig config)
    {
        if (!odysseyActive || !config.EnableApparelSealing || !isPawn || !isSealed)
        {
            return currentValue;
        }

        return Math.Clamp(currentValue + config.SealingVacuumOffset, 0f, 1f);
    }

    public static bool MatchesSearch(string? label, string? defName, string? modName, string? packageId, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        string trimmed = query.Trim();
        if (trimmed.StartsWith('@') || trimmed.StartsWith('#'))
        {
            string modTerm = trimmed[1..].Trim();
            if (modTerm.Length == 0)
            {
                return true;
            }

            return ContainsIgnoreCase(modName, modTerm) || ContainsIgnoreCase(packageId, modTerm);
        }

        return ContainsIgnoreCase(label, trimmed)
            || ContainsIgnoreCase(defName, trimmed)
            || ContainsIgnoreCase(modName, trimmed);
    }

    private static bool ContainsIgnoreCase(string? haystack, string needle)
        => !string.IsNullOrEmpty(haystack) && haystack.Contains(needle, StringComparison.OrdinalIgnoreCase);
}
