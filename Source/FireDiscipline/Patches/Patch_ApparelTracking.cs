using FireDiscipline.Sealing;
using HarmonyLib;
using RimWorld;
using Verse;

namespace FireDiscipline.Patches;

[HarmonyPatch(typeof(Pawn_ApparelTracker))]
public static class Patch_ApparelTracking
{
    [HarmonyPostfix]
    [HarmonyPatch(nameof(Pawn_ApparelTracker.Notify_ApparelAdded))]
    public static void Notify_ApparelAdded_Postfix(Pawn_ApparelTracker __instance)
        => ApparelSealUtility.InvalidatePawn(__instance?.pawn);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(Pawn_ApparelTracker.Notify_ApparelRemoved))]
    public static void Notify_ApparelRemoved_Postfix(Pawn_ApparelTracker __instance)
        => ApparelSealUtility.InvalidatePawn(__instance?.pawn);
}
