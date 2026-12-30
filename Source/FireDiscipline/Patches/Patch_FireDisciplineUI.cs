using FireDiscipline.Sealing;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace FireDiscipline.Patches;

[HarmonyPatch(typeof(Pawn), nameof(Pawn.GetInspectString))]
public static class Patch_PawnInspectSealed
{
    [HarmonyPostfix]
    public static void Postfix(Pawn __instance, ref string __result)
    {
        if (__instance == null || !ApparelSealUtility.IsPawnSealed(__instance))
        {
            return;
        }

        string line = "FD_InspectSealedActive".Translate();
        __result = string.IsNullOrEmpty(__result) ? line : $"{__result}\n{line}";
    }
}

[HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
public static class Patch_PawnFireDisciplineGizmo
{
    [HarmonyPostfix]
    public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
    {
        if (__result != null)
        {
            foreach (Gizmo g in __result)
            {
                yield return g;
            }
        }

        if (__instance == null || !__instance.Drafted || __instance.Faction != Faction.OfPlayer || !__instance.IsColonistPlayerControlled)
        {
            yield break;
        }

        if (!FireDisciplineUtility.Config.SuppressAutoBeatFire || !FireDisciplineUtility.IsFireproofCandidate(__instance))
        {
            yield break;
        }

        bool holdDiscipline = !FireDisciplineUtility.IsBeatFireOverrideActive(__instance);
        yield return new Command_Toggle
        {
            defaultLabel = "FD_GizmoHoldDiscipline".Translate(),
            defaultDesc = "FD_GizmoHoldDisciplineDesc".Translate(),
            icon = ContentFinder<Texture2D>.Get("UI/FireDiscipline/FireDisciplineToggle", reportFailure: false)
                   ?? ContentFinder<Texture2D>.Get("UI/Commands/Draft", reportFailure: false),
            isActive = () => holdDiscipline,
            toggleAction = () => FireDisciplineUtility.SetBeatFireOverride(__instance, allowBeatFire: holdDiscipline)
        };
    }
}

[HarmonyPatch(typeof(Pawn_DraftController), nameof(Pawn_DraftController.Drafted), MethodType.Setter)]
public static class Patch_DraftedClearOverride
{
    [HarmonyPostfix]
    public static void Postfix(Pawn_DraftController __instance, bool value)
    {
        if (!value)
        {
            FireDisciplineUtility.ClearBeatFireOverride(__instance?.pawn);
        }
    }
}
