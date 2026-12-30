using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using FireDiscipline.Core;
using Xunit;

namespace FireDiscipline.Tests;

public sealed class FireDisciplineTests
{
    private static string RepoRoot => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));

    [Fact]
    public void EnsureDefaultsInitialized_DoesNotResurrectIntentionallyClearedSets()
    {
        var cfg = new FireDisciplineConfig();
        cfg.EnsureDefaultsInitialized();
        Assert.True(cfg.DefaultsInitialized);
        Assert.NotEmpty(cfg.SealedBodyArmorDefs);
        Assert.NotEmpty(cfg.SealedHelmetDefs);

        cfg.SealedBodyArmorDefs.Clear();
        cfg.SealedHelmetDefs.Clear();
        cfg.EnsureDefaultsInitialized();

        Assert.Empty(cfg.SealedBodyArmorDefs);
        Assert.Empty(cfg.SealedHelmetDefs);
    }

    [Fact]
    public void SealBonusCalculator_ClampsAndRespectsPawnAndOdysseyGates()
    {
        var cfg = new FireDisciplineConfig
        {
            EnableApparelSealing = true,
            SealingFlammabilityOffset = -0.25f,
            SealingVacuumOffset = 0.15f
        };

        Assert.Equal(0f, SealBonusCalculator.ApplyFlammability(0.10f, isPawn: true, isSealed: true, cfg), 4);
        Assert.Equal(0.75f, SealBonusCalculator.ApplyFlammability(1.0f, isPawn: true, isSealed: true, cfg), 4);
        // Non-pawns are always untouched.
        Assert.Equal(1.0f, SealBonusCalculator.ApplyFlammability(1.0f, isPawn: false, isSealed: true, cfg), 4);

        // Vacuum resistance is strictly gated on Odyssey.
        Assert.Equal(0.80f, SealBonusCalculator.ApplyVacuumResistance(0.80f, isPawn: true, isSealed: true, odysseyActive: false, cfg), 4);
        Assert.Equal(0.95f, SealBonusCalculator.ApplyVacuumResistance(0.80f, isPawn: true, isSealed: true, odysseyActive: true, cfg), 4);
        Assert.Equal(1.0f, SealBonusCalculator.ApplyVacuumResistance(0.95f, isPawn: true, isSealed: true, odysseyActive: true, cfg), 4);
        Assert.Equal(0.80f, SealBonusCalculator.ApplyVacuumResistance(0.80f, isPawn: false, isSealed: true, odysseyActive: true, cfg), 4);
    }

    [Fact]
    public void MatchesSearch_SupportsModPrefixes()
    {
        Assert.True(SealBonusCalculator.MatchesSearch("Marine armor", "Apparel_PowerArmor", "Core", "ludeon.rimworld", "@core"));
        Assert.True(SealBonusCalculator.MatchesSearch("Vacsuit", "Apparel_Vacsuit", "Odyssey", "ludeon.rimworld.odyssey", "#odyssey"));
        Assert.False(SealBonusCalculator.MatchesSearch("Parka", "Apparel_Parka", "Core", "ludeon.rimworld", "@odyssey"));
    }

    [Fact]
    public void AutoBeatFirePolicy_HandlesDraftedAndNonColonistRules()
    {
        var cfg = new FireDisciplineConfig
        {
            SuppressAutoBeatFire = true,
            SuppressAutoBeatFireOnlyDrafted = true,
            SuppressAutoBeatFireNonColonists = true,
            FireIgnoreThreshold = 0.01f
        };

        Assert.False(AutoBeatFirePolicy.ShouldSuppressAutoBeatFire(isFlammableNow: true, 0.5f, isColonist: true, isDrafted: true, cfg));
        Assert.False(AutoBeatFirePolicy.ShouldSuppressAutoBeatFire(isFlammableNow: true, 0.0f, isColonist: true, isDrafted: false, cfg));
        Assert.True(AutoBeatFirePolicy.ShouldSuppressAutoBeatFire(isFlammableNow: true, 0.0f, isColonist: true, isDrafted: true, cfg));
        Assert.True(AutoBeatFirePolicy.ShouldSuppressAutoBeatFire(isFlammableNow: false, 0.5f, isColonist: false, isDrafted: false, cfg));
    }

    [Fact]
    public void FireCellTracker_OverlappingRefcountsAndCostStripping()
    {
        var tracker = new FireCellTracker(10, 10);
        int center = tracker.CellToIndex(5, 5);
        int adj = tracker.CellToIndex(5, 6);

        Assert.True(tracker.AddFire(5, 5));
        Assert.False(tracker.AddFire(5, 5));
        Assert.False(tracker.AddFire(5, 5));
        Assert.Equal(3, tracker.GetFireCount(5, 5));
        Assert.Equal(1, tracker.ActiveBurningCells);
        Assert.Equal(FireCellTracker.FireCenterCost, tracker.GetFireCostDelta(center));
        Assert.Equal(FireCellTracker.FireAdjacentCost, tracker.GetFireCostDelta(adj));

        // Removing 1 leaves 2 overlapping fires active.
        Assert.False(tracker.RemoveFire(5, 5));
        Assert.Equal(2, tracker.GetFireCount(5, 5));
        Assert.True(tracker.HasActiveFires);

        // Strip fire delta while preserving impassable 10000 cells verbatim.
        Assert.Equal(13, tracker.StripFireCost(center, 1013));
        Assert.Equal(0, tracker.StripFireCost(adj, 150));
        Assert.Equal(FireCellTracker.ImpassableCost, tracker.StripFireCost(center, FireCellTracker.ImpassableCost));

        Assert.False(tracker.RemoveFire(5, 5));
        Assert.True(tracker.RemoveFire(5, 5));
        Assert.False(tracker.HasActiveFires);
        Assert.Equal(0, tracker.GetFireCostDelta(center));
        Assert.Equal(0, tracker.GetFireCostDelta(adj));
    }

    [Fact]
    public void FireCellTracker_BumpMapRevisionAdvancesMonotonically()
    {
        var tracker = new FireCellTracker(8, 8);
        int before = tracker.Revision;
        tracker.BumpMapRevision();
        Assert.True(tracker.Revision > before);
    }

    [Fact]
    public void CompiledAssembly_CleanDependenciesAndExpectedTypes()
    {
        string assembliesDir = Path.Combine(RepoRoot, "1.7", "Assemblies");
        string dllPath = Path.Combine(assembliesDir, "FireDiscipline.dll");
        Assert.True(File.Exists(dllPath), $"Expected compiled DLL at {dllPath}");
        Assert.False(File.Exists(Path.Combine(assembliesDir, "0Harmony.dll")), "0Harmony.dll must not be shipped inside mod folder.");

        using var stream = File.OpenRead(dllPath);
        using var pe = new PEReader(stream);
        MetadataReader reader = pe.GetMetadataReader();

        var refs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (AssemblyReferenceHandle handle in reader.AssemblyReferences)
        {
            refs.Add(reader.GetString(reader.GetAssemblyReference(handle).Name));
        }

        Assert.DoesNotContain("HugsLib", refs);
        Assert.DoesNotContain("VEF", refs);
        Assert.DoesNotContain("PipeSystem", refs);

        var types = new HashSet<string>(StringComparer.Ordinal);
        foreach (TypeDefinitionHandle handle in reader.TypeDefinitions)
        {
            TypeDefinition td = reader.GetTypeDefinition(handle);
            string ns = reader.GetString(td.Namespace);
            string name = reader.GetString(td.Name);
            types.Add(string.IsNullOrEmpty(ns) ? name : $"{ns}.{name}");
        }

        Assert.Contains("FireDiscipline.Sealing.StatPart_SealFlammability", types);
        Assert.Contains("FireDiscipline.Sealing.StatPart_SealVacuum", types);
        Assert.Contains("FireDiscipline.Pathing.FireHazardMapCache", types);
        Assert.Contains("FireDiscipline.Patches.Patch_AutoBeatFire", types);
        Assert.Contains("FireDiscipline.Patches.Patch_FirePathBypass", types);
    }

    [Fact]
    public void XmlPatches_DoNotOverrideWorkerClassAndGateVacuumOnOdyssey()
    {
        string flamXml = File.ReadAllText(Path.Combine(RepoRoot, "Patches", "StatParts_Flammability.xml"));
        string vacXml = File.ReadAllText(Path.Combine(RepoRoot, "Patches", "StatParts_Vacuum.xml"));

        Assert.DoesNotContain("workerClass", flamXml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("StatPart_SealFlammability", flamXml);
        Assert.Contains("Odyssey", vacXml);
        Assert.Contains("StatPart_SealVacuum", vacXml);
    }

    [Fact]
    public void AutoBeatFirePolicy_NeverBlocksSelfBurningOrManualOverride()
    {
        var cfg = new FireDisciplineConfig
        {
            SuppressAutoBeatFire = true,
            SuppressAutoBeatFireOnlyDrafted = true,
            SuppressAutoBeatFireNonColonists = true,
            FireIgnoreThreshold = 0.01f
        };

        Assert.True(AutoBeatFirePolicy.ShouldSuppressAutoBeatFire(true, 0.0f, true, true, cfg));
        Assert.False(AutoBeatFirePolicy.ShouldSuppressAutoBeatFire(true, 0.0f, true, true, cfg, isSelfBurning: true));
        Assert.False(AutoBeatFirePolicy.ShouldSuppressAutoBeatFire(true, 0.0f, true, true, cfg, manualAllowBeatFireOverride: true));
    }

    [Fact]
    public void SealedApparelDetector_ClassifiesHighTechAndVacGearWhileIgnoringCloth()
    {
        Assert.Equal(SealedSlot.Body, SealedApparelDetector.DetectSlot(new("VAE_Apparel_HeavyMarine", "Heavy marine armor", true, false, 5, 0f, 1.15f)));
        Assert.Equal(SealedSlot.Helmet, SealedApparelDetector.DetectSlot(new("Mod_VacHelmet", "EVA Helmet", false, true, 4, 0.45f, 0.30f)));
        Assert.Equal(SealedSlot.None, SealedApparelDetector.DetectSlot(new("Apparel_Parka", "Parka", true, false, 2, 0f, 0.05f)));
        Assert.Equal(SealedSlot.None, SealedApparelDetector.DetectSlot(new("Apparel_FlakVest", "Flak vest", true, false, 4, 0f, 1.0f)));
    }
}
