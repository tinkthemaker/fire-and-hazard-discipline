namespace FireDiscipline.Core;

/// <summary>
/// Pure configuration state and default-list management shared between RimWorld settings and unit tests.
/// </summary>
public sealed class FireDisciplineConfig
{
    public static readonly string[] DefaultBodyArmorDefNames =
    [
        "Apparel_PowerArmor",
        "Apparel_ArmorRecon",
        "Apparel_ArmorCataphract",
        "Apparel_ArmorLocust",
        "Apparel_ArmorPhoenix",
        "Apparel_ArmorGrenadier",
        "Apparel_ArmorPrestige",
        "Apparel_ArmorMarinePrestige",
        "Apparel_ArmorCataphractPrestige",
        "Apparel_MechlordSuit",
        "Apparel_Vacsuit",
        "Apparel_VacsuitChildren"
    ];

    public static readonly string[] DefaultHelmetDefNames =
    [
        "Apparel_PowerArmorHelmet",
        "Apparel_ArmorHelmetRecon",
        "Apparel_ArmorHelmetCataphract",
        "Apparel_ArmorHelmetPrestige",
        "Apparel_ArmorHelmetMarinePrestige",
        "Apparel_ArmorHelmetCataphractPrestige",
        "Apparel_ArmorHelmetMechlord",
        "Apparel_VacsuitHelmet"
    ];

    public bool EnableApparelSealing { get; set; } = true;
    public float SealingFlammabilityOffset { get; set; } = -0.25f;
    public float SealingVacuumOffset { get; set; } = 0.15f;
    public bool DefaultsInitialized { get; set; }
    public HashSet<string> SealedBodyArmorDefs { get; set; } = new(StringComparer.Ordinal);
    public HashSet<string> SealedHelmetDefs { get; set; } = new(StringComparer.Ordinal);

    public bool SuppressAutoBeatFire { get; set; } = true;
    public bool SuppressAutoBeatFireOnlyDrafted { get; set; } = true;
    public bool SuppressAutoBeatFireNonColonists { get; set; } = true;
    public float FireIgnoreThreshold { get; set; } = 0.01f;

    public bool EnableFirePathBypass { get; set; } = true;
    public float FireBypassFlammabilityThreshold { get; set; } = 0.01f;
    public bool IgnoreFireOnlyDangerCells { get; set; } = true;

    public int SettingsVersion { get; set; }

    /// <summary>
    /// Populates default sealed apparel sets strictly once. Intentionally emptied sets remain empty.
    /// </summary>
    public void EnsureDefaultsInitialized()
    {
        if (DefaultsInitialized)
        {
            return;
        }

        ResetDefaults();
    }

    public void ResetDefaults()
    {
        SealedBodyArmorDefs = new HashSet<string>(DefaultBodyArmorDefNames, StringComparer.Ordinal);
        SealedHelmetDefs = new HashSet<string>(DefaultHelmetDefNames, StringComparer.Ordinal);
        DefaultsInitialized = true;
        BumpVersion();
    }

    public void BumpVersion() => SettingsVersion++;
}
