using FireDiscipline.Pathing;
using HarmonyLib;
using RimWorld;
using Verse;

namespace FireDiscipline.Patches;

/// <summary>
/// Toggle-gated fire-pathfinding exemption hooks.
/// Deliberately avoids transpiling PathGrid.CalculatedCostAt (zero conflict with VFESecurity)
/// and never calls JobHandle.Complete() synchronously on the main thread.
/// </summary>
[HarmonyPatch]
public static class Patch_FirePathBypass
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Fire), nameof(Fire.SpawnSetup))]
    public static void Fire_SpawnSetup_Postfix(Fire __instance, Map map)
    {
        map?.GetComponent<FireHazardMapCache>()?.NotifyFireSpawned(__instance);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Fire), nameof(Fire.DeSpawn))]
    public static void Fire_DeSpawn_Prefix(Fire __instance)
    {
        __instance.Map?.GetComponent<FireHazardMapCache>()?.NotifyFireDespawned(__instance);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(CostSource), nameof(CostSource.ComputeAll))]
    public static void CostSource_ComputeAll_Postfix(CostSource __instance)
    {
        Map? map = __instance.map;
        if (map == null)
        {
            return;
        }

        if (__instance.context != map.pathing.Normal && __instance.context != map.pathing.FenceBlocked)
        {
            return;
        }

        bool isFenceBlocked = __instance.context == map.pathing.FenceBlocked;
        map.GetComponent<FireHazardMapCache>()?.SyncCostAll(isFenceBlocked, __instance.data);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(CostSource), nameof(CostSource.UpdateIncrementally))]
    public static void CostSource_UpdateIncrementally_Postfix(CostSource __instance, List<IntVec3> cellDeltas)
    {
        Map? map = __instance.map;
        if (map == null || cellDeltas == null || cellDeltas.Count == 0)
        {
            return;
        }

        if (__instance.context != map.pathing.Normal && __instance.context != map.pathing.FenceBlocked)
        {
            return;
        }

        bool isFenceBlocked = __instance.context == map.pathing.FenceBlocked;
        map.GetComponent<FireHazardMapCache>()?.SyncCostCells(isFenceBlocked, __instance.data, cellDeltas);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PersistentDangerSource), nameof(PersistentDangerSource.ComputeAll))]
    public static void PersistentDangerSource_ComputeAll_Postfix(PersistentDangerSource __instance)
    {
        __instance.map?.GetComponent<FireHazardMapCache>()?.SyncNonFireDangerAll();
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PersistentDangerSource), nameof(PersistentDangerSource.UpdateIncrementally))]
    public static void PersistentDangerSource_UpdateIncrementally_Postfix(PersistentDangerSource __instance, List<IntVec3> cellDeltas)
    {
        if (cellDeltas == null || cellDeltas.Count == 0)
        {
            return;
        }

        __instance.map?.GetComponent<FireHazardMapCache>()?.SyncNonFireDangerCells(cellDeltas);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PathFinder.MapGridRequest), nameof(PathFinder.MapGridRequest.For))]
    public static void MapGridRequest_For_Postfix(PathRequest request, ref PathFinder.MapGridRequest __result)
    {
        if (__result.customizer != null || request.pawn == null || request.map == null)
        {
            return;
        }

        FireHazardMapCache? cache = request.map.GetComponent<FireHazardMapCache>();
        if (cache == null || !cache.HasActiveFires)
        {
            return;
        }

        if (FireDisciplineUtility.IsFirePathExempt(request.pawn))
        {
            __result.customizer = cache.FireExemptMarker;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PathFinderMapData), nameof(PathFinderMapData.ParameterizeGridJob))]
    public static void ParameterizeGridJob_Postfix(PathFinderMapData __instance, PathRequest request, ref PathGridJob job)
    {
        if (request.pawn == null || __instance.map == null)
        {
            return;
        }

        FireHazardMapCache? cache = __instance.map.GetComponent<FireHazardMapCache>();
        if (cache == null || !cache.HasActiveFires)
        {
            return;
        }

        if (!FireDisciplineUtility.IsFirePathExempt(request.pawn))
        {
            return;
        }

        job.pathGridDirect = cache.GetFireFreePathGrid(request.TraverseParms.fenceBlocked);
        if (FireDisciplineUtility.Config.IgnoreFireOnlyDangerCells)
        {
            job.persistentDanger = cache.NonFireDanger;
        }
    }
}
