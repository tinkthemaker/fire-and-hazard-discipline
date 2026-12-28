using FireDiscipline.Core;
using RimWorld;
using Verse;

namespace FireDiscipline;

public sealed class FireDisciplineSettings : ModSettings
{
    public readonly FireDisciplineConfig Config = new();

    private List<string>? bodyArmorBuffer;
    private List<string>? helmetBuffer;

    public FireDisciplineSettings()
    {
        Config.EnsureDefaultsInitialized();
    }

    public override void ExposeData()
    {
        base.ExposeData();

        bool enableSealing = Config.EnableApparelSealing;
        float flamOffset = Config.SealingFlammabilityOffset;
        float vacOffset = Config.SealingVacuumOffset;
        bool defaultsInit = Config.DefaultsInitialized;
        bool suppressBeat = Config.SuppressAutoBeatFire;
        bool suppressOnlyDrafted = Config.SuppressAutoBeatFireOnlyDrafted;
        bool suppressNonColonists = Config.SuppressAutoBeatFireNonColonists;
        float ignoreThreshold = Config.FireIgnoreThreshold;
        bool enablePathBypass = Config.EnableFirePathBypass;
        float pathThreshold = Config.FireBypassFlammabilityThreshold;
        bool ignoreFireOnlyDanger = Config.IgnoreFireOnlyDangerCells;

        if (Scribe.mode == LoadSaveMode.Saving)
        {
            bodyArmorBuffer = [.. Config.SealedBodyArmorDefs];
            helmetBuffer = [.. Config.SealedHelmetDefs];
        }

        Scribe_Values.Look(ref enableSealing, "enableApparelSealing", true);
        Scribe_Values.Look(ref flamOffset, "sealingFlammabilityOffset", -0.25f);
        Scribe_Values.Look(ref vacOffset, "sealingVacuumOffset", 0.15f);
        Scribe_Values.Look(ref defaultsInit, "defaultsInitialized", false);
        Scribe_Collections.Look(ref bodyArmorBuffer, "sealedBodyArmorDefs", LookMode.Value);
        Scribe_Collections.Look(ref helmetBuffer, "sealedHelmetDefs", LookMode.Value);

        Scribe_Values.Look(ref suppressBeat, "suppressAutoBeatFire", true);
        Scribe_Values.Look(ref suppressOnlyDrafted, "suppressAutoBeatFireOnlyDrafted", true);
        Scribe_Values.Look(ref suppressNonColonists, "suppressAutoBeatFireNonColonists", true);
        Scribe_Values.Look(ref ignoreThreshold, "fireIgnoreThreshold", 0.01f);

        Scribe_Values.Look(ref enablePathBypass, "enableFirePathBypass", true);
        Scribe_Values.Look(ref pathThreshold, "fireBypassFlammabilityThreshold", 0.01f);
        Scribe_Values.Look(ref ignoreFireOnlyDanger, "ignoreFireOnlyDangerCells", true);

        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            Config.EnableApparelSealing = enableSealing;
            Config.SealingFlammabilityOffset = flamOffset;
            Config.SealingVacuumOffset = vacOffset;
            Config.DefaultsInitialized = defaultsInit;
            Config.SealedBodyArmorDefs = bodyArmorBuffer != null
                ? new HashSet<string>(bodyArmorBuffer, StringComparer.Ordinal)
                : new HashSet<string>(StringComparer.Ordinal);
            Config.SealedHelmetDefs = helmetBuffer != null
                ? new HashSet<string>(helmetBuffer, StringComparer.Ordinal)
                : new HashSet<string>(StringComparer.Ordinal);

            Config.SuppressAutoBeatFire = suppressBeat;
            Config.SuppressAutoBeatFireOnlyDrafted = suppressOnlyDrafted;
            Config.SuppressAutoBeatFireNonColonists = suppressNonColonists;
            Config.FireIgnoreThreshold = ignoreThreshold;

            Config.EnableFirePathBypass = enablePathBypass;
            Config.FireBypassFlammabilityThreshold = pathThreshold;
            Config.IgnoreFireOnlyDangerCells = ignoreFireOnlyDanger;

            Config.EnsureDefaultsInitialized();
            Config.BumpVersion();
        }
    }
}
