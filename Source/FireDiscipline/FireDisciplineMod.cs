using FireDiscipline.Core;
using FireDiscipline.Patches;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace FireDiscipline;

public sealed class FireDisciplineMod : Mod
{
    public const string HarmonyId = "tinkthemaker.fireandhazarddiscipline";

    public static FireDisciplineSettings Settings { get; private set; } = new();

    private string bodySearch = string.Empty;
    private string helmetSearch = string.Empty;
    private bool showAllApparel;
    private Vector2 bodyScroll;
    private Vector2 helmetScroll;
    private List<ThingDef>? cachedApparelDefs;

    public FireDisciplineMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<FireDisciplineSettings>();
        Settings.Config.EnsureDefaultsInitialized();

        var harmony = new Harmony(HarmonyId);
        // Toggle-gated, assembly-scoped class processors (never zero-arg PatchAll).
        harmony.CreateClassProcessor(typeof(Patch_AutoBeatFire)).Patch();
        harmony.CreateClassProcessor(typeof(Patch_ApparelTracking)).Patch();
        harmony.CreateClassProcessor(typeof(Patch_PawnInspectSealed)).Patch();
        harmony.CreateClassProcessor(typeof(Patch_PawnFireDisciplineGizmo)).Patch();
        harmony.CreateClassProcessor(typeof(Patch_DraftedClearOverride)).Patch();
        if (Settings.Config.EnableFirePathBypass)
        {
            harmony.CreateClassProcessor(typeof(Patch_FirePathBypass)).Patch();
        }
    }

    public override string SettingsCategory() => "FD_SettingsCategory".Translate();

    public override void WriteSettings()
    {
        Settings.Config.BumpVersion();
        base.WriteSettings();
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        FireDisciplineConfig cfg = Settings.Config;
        Listing_Standard listing = new();
        Rect topRect = new(inRect.x, inRect.y, inRect.width, 344f);
        listing.Begin(topRect);

        listing.Label("FD_SectionSealing".Translate());
        bool enableSealing = cfg.EnableApparelSealing;
        listing.CheckboxLabeled("FD_EnableApparelSealing".Translate(), ref enableSealing);
        cfg.EnableApparelSealing = enableSealing;

        listing.Label("FD_SealingFlammabilityOffset".Translate(cfg.SealingFlammabilityOffset.ToStringPercent()));
        cfg.SealingFlammabilityOffset = listing.Slider(cfg.SealingFlammabilityOffset, -1f, 0f);

        if (ModsConfig.OdysseyActive)
        {
            listing.Label("FD_SealingVacuumOffset".Translate(cfg.SealingVacuumOffset.ToStringPercent()));
            cfg.SealingVacuumOffset = listing.Slider(cfg.SealingVacuumOffset, 0f, 1f);
        }
        else
        {
            listing.Label("FD_OdysseyInactiveNote".Translate());
        }

        listing.GapLine();
        listing.Label("FD_SectionAutoBeat".Translate());
        bool suppress = cfg.SuppressAutoBeatFire;
        listing.CheckboxLabeled("FD_SuppressAutoBeatFire".Translate(), ref suppress);
        cfg.SuppressAutoBeatFire = suppress;

        bool onlyDrafted = cfg.SuppressAutoBeatFireOnlyDrafted;
        listing.CheckboxLabeled("FD_SuppressAutoBeatFireOnlyDrafted".Translate(), ref onlyDrafted);
        cfg.SuppressAutoBeatFireOnlyDrafted = onlyDrafted;

        bool nonColonists = cfg.SuppressAutoBeatFireNonColonists;
        listing.CheckboxLabeled("FD_SuppressAutoBeatFireNonColonists".Translate(), ref nonColonists);
        cfg.SuppressAutoBeatFireNonColonists = nonColonists;

        listing.Label("FD_FireIgnoreThreshold".Translate(cfg.FireIgnoreThreshold.ToStringPercent()));
        cfg.FireIgnoreThreshold = listing.Slider(cfg.FireIgnoreThreshold, 0f, 0.5f);

        listing.GapLine();
        listing.Label("FD_SectionPathing".Translate());
        bool pathBypass = cfg.EnableFirePathBypass;
        listing.CheckboxLabeled("FD_EnableFirePathBypass".Translate(), ref pathBypass);
        cfg.EnableFirePathBypass = pathBypass;

        bool ignoreFireOnlyDanger = cfg.IgnoreFireOnlyDangerCells;
        listing.CheckboxLabeled("FD_IgnoreFireOnlyDangerCells".Translate(), ref ignoreFireOnlyDanger);
        cfg.IgnoreFireOnlyDangerCells = ignoreFireOnlyDanger;

        listing.Label("FD_FireBypassThreshold".Translate(cfg.FireBypassFlammabilityThreshold.ToStringPercent()));
        cfg.FireBypassFlammabilityThreshold = listing.Slider(cfg.FireBypassFlammabilityThreshold, 0f, 0.5f);

        listing.End();

        float listTop = inRect.y + 350f;
        float toolbarHeight = 28f;
        Rect toolbarRect = new(inRect.x, listTop, inRect.width, toolbarHeight);
        Rect toggleRect = new(toolbarRect.x, toolbarRect.y, 200f, toolbarRect.height);
        Widgets.CheckboxLabeled(toggleRect, "FD_ShowAllApparel".Translate(), ref showAllApparel);
        Rect detectRect = new(toolbarRect.xMax - 370f, toolbarRect.y, 210f, toolbarRect.height);
        if (Widgets.ButtonText(detectRect, "FD_AutoDetectGear".Translate()))
        {
            var (addedBodies, addedHelmets) = FireDisciplineUtility.AutoDetectModdedSealedApparel();
            Messages.Message("FD_AutoDetectResult".Translate(addedBodies, addedHelmets), MessageTypeDefOf.TaskCompletion, historical: false);
        }
        Rect resetRect = new(toolbarRect.xMax - 150f, toolbarRect.y, 150f, toolbarRect.height);
        if (Widgets.ButtonText(resetRect, "FD_ResetDefaults".Translate()))
        {
            cfg.ResetDefaults();
        }

        float colGap = 12f;
        float colWidth = (inRect.width - colGap) * 0.5f;
        float colTop = listTop + toolbarHeight + 6f;
        float colHeight = Mathf.Max(80f, inRect.yMax - colTop);

        DrawApparelColumn(
            new Rect(inRect.x, colTop, colWidth, colHeight),
            "FD_SealedBodyArmor".Translate(cfg.SealedBodyArmorDefs.Count),
            ref bodySearch,
            ref bodyScroll,
            cfg.SealedBodyArmorDefs,
            isHelmet: false);

        DrawApparelColumn(
            new Rect(inRect.x + colWidth + colGap, colTop, colWidth, colHeight),
            "FD_SealedHelmets".Translate(cfg.SealedHelmetDefs.Count),
            ref helmetSearch,
            ref helmetScroll,
            cfg.SealedHelmetDefs,
            isHelmet: true);
    }

    private void DrawApparelColumn(
        Rect rect,
        string header,
        ref string search,
        ref Vector2 scrollPos,
        HashSet<string> selectedDefs,
        bool isHelmet)
    {
        Widgets.Label(new Rect(rect.x, rect.y, rect.width, 22f), header);
        search = Widgets.TextField(new Rect(rect.x, rect.y + 24f, rect.width, 24f), search);

        List<ThingDef> candidates = GetCandidateApparel(selectedDefs, isHelmet, search);
        Rect outRect = new(rect.x, rect.y + 52f, rect.width, Mathf.Max(20f, rect.height - 52f));
        const float rowHeight = 24f;
        Rect viewRect = new(0f, 0f, outRect.width - 16f, candidates.Count * rowHeight);

        Widgets.BeginScrollView(outRect, ref scrollPos, viewRect);
        for (int i = 0; i < candidates.Count; i++)
        {
            ThingDef def = candidates[i];
            Rect row = new(0f, i * rowHeight, viewRect.width, rowHeight);
            bool active = selectedDefs.Contains(def.defName);
            bool next = active;
            string modSuffix = def.modContentPack != null ? $" ({def.modContentPack.Name})" : string.Empty;
            Widgets.CheckboxLabeled(row, $"{def.LabelCap}{modSuffix}", ref next);
            if (next != active)
            {
                if (next)
                {
                    selectedDefs.Add(def.defName);
                }
                else
                {
                    selectedDefs.Remove(def.defName);
                }

                Settings.Config.BumpVersion();
            }
        }
        Widgets.EndScrollView();
    }

    private List<ThingDef> GetCandidateApparel(HashSet<string> selectedDefs, bool isHelmet, string search)
    {
        cachedApparelDefs ??= DefDatabase<ThingDef>.AllDefsListForReading
            .Where(d => d.IsApparel)
            .OrderBy(d => d.label ?? d.defName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        List<ThingDef> result = new();
        for (int i = 0; i < cachedApparelDefs.Count; i++)
        {
            ThingDef def = cachedApparelDefs[i];
            if (!showAllApparel && !selectedDefs.Contains(def.defName) && !MatchesSlot(def, isHelmet))
            {
                continue;
            }

            string? modName = def.modContentPack?.Name;
            string? packageId = def.modContentPack?.PackageId;
            if (SealBonusCalculator.MatchesSearch(def.label, def.defName, modName, packageId, search))
            {
                result.Add(def);
            }
        }

        return result;
    }

    private static bool MatchesSlot(ThingDef def, bool isHelmet)
    {
        var groups = def.apparel?.bodyPartGroups;
        if (groups == null)
        {
            return false;
        }

        bool coversHead = groups.Contains(BodyPartGroupDefOf.FullHead)
            || groups.Contains(BodyPartGroupDefOf.UpperHead)
            || groups.Contains(BodyPartGroupDefOf.Eyes);
        bool coversTorso = groups.Contains(BodyPartGroupDefOf.Torso);
        return isHelmet ? coversHead : coversTorso;
    }
}
