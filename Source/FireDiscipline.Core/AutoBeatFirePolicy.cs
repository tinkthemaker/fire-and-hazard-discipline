namespace FireDiscipline.Core;

public static class AutoBeatFirePolicy
{
    public static bool ShouldSuppressAutoBeatFire(
        bool isFlammableNow,
        float flammability,
        bool isColonist,
        bool isDrafted,
        FireDisciplineConfig config)
    {
        if (!config.SuppressAutoBeatFire)
        {
            return false;
        }

        bool isFireproof = !isFlammableNow || flammability <= config.FireIgnoreThreshold;
        if (!isFireproof)
        {
            return false;
        }

        if (!isColonist)
        {
            return config.SuppressAutoBeatFireNonColonists;
        }

        return !config.SuppressAutoBeatFireOnlyDrafted || isDrafted;
    }

    public static bool IsFirePathExempt(bool isFlammableNow, float flammability, FireDisciplineConfig config)
    {
        if (!config.EnableFirePathBypass)
        {
            return false;
        }

        return !isFlammableNow || flammability <= config.FireBypassFlammabilityThreshold;
    }
}
