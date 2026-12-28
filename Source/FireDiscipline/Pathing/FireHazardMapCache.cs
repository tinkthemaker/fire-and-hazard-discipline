using FireDiscipline.Core;
using LudeonTK;
using RimWorld;
using Unity.Collections;
using Verse;

namespace FireDiscipline.Pathing;

/// <summary>
/// Per-map fire-cost &amp; non-fire danger snapshot owner.
/// All NativeArray / NativeBitArray allocations are deterministically disposed on MapRemoved / Dispose.
/// Zero static MapComponent references are ever retained.
/// </summary>
public sealed class FireHazardMapCache : MapComponent, IDisposable
{
    private readonly FireCellTracker tracker;
    private readonly FireExemptGridCustomizer customizer = new();
    private NativeArray<int> fireFreeNormal;
    private NativeArray<int> fireFreeFenceBlocked;
    private NativeBitArray nonFireDanger;
    private bool disposed;

    public bool HasActiveFires => !disposed && tracker.HasActiveFires;
    public int Revision => tracker.Revision;
    public FireExemptGridCustomizer FireExemptMarker => customizer;

    public FireHazardMapCache(Map map) : base(map)
    {
        tracker = new FireCellTracker(map.Size.x, map.Size.z);
        int cellCount = map.cellIndices.NumGridCells;
        fireFreeNormal = new NativeArray<int>(cellCount, Allocator.Persistent);
        fireFreeFenceBlocked = new NativeArray<int>(cellCount, Allocator.Persistent);
        nonFireDanger = new NativeBitArray(cellCount, Allocator.Persistent);
    }

    public override void FinalizeInit()
    {
        base.FinalizeInit();
        if (disposed)
        {
            return;
        }

        // Mid-save safety: seed tracker with any unattached fires already spawned on the map.
        tracker.Clear();
        List<Thing> fires = map.listerThings.ThingsOfDef(ThingDefOf.Fire);
        for (int i = 0; i < fires.Count; i++)
        {
            if (fires[i] is Fire fire && fire.parent == null && fire.Spawned)
            {
                tracker.AddFire(fire.Position.x, fire.Position.z);
            }
        }

        RebuildFireFreeGrid(isFenceBlocked: false, map.pathing.Normal.pathGrid.Grid_Unsafe);
        RebuildFireFreeGrid(isFenceBlocked: true, map.pathing.FenceBlocked.pathGrid.Grid_Unsafe);
        RebuildAllNonFireDanger();

        map.events.BuildingSpawned += OnMapGeometryChanged;
        map.events.BuildingDespawned += OnMapGeometryChanged;
        map.events.TerrainChanged += OnCellGeometryChanged;
        map.events.PathCostRecalculate += OnCellGeometryChanged;
    }

    public override void MapRemoved()
    {
        Dispose();
        base.MapRemoved();
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        if (map?.events != null)
        {
            map.events.BuildingSpawned -= OnMapGeometryChanged;
            map.events.BuildingDespawned -= OnMapGeometryChanged;
            map.events.TerrainChanged -= OnCellGeometryChanged;
            map.events.PathCostRecalculate -= OnCellGeometryChanged;
        }

        NativeArrayUtility.EnsureDisposed(ref fireFreeNormal);
        NativeArrayUtility.EnsureDisposed(ref fireFreeFenceBlocked);
        nonFireDanger.EnsureDisposed();
        tracker.Clear();
    }

    public void NotifyFireSpawned(Fire fire)
    {
        if (disposed || fire.parent != null)
        {
            return;
        }

        bool transitioned = tracker.AddFire(fire.Position.x, fire.Position.z, UpdateAffectedCell);
        if (transitioned)
        {
            UpdateNonFireDangerAt(fire.Position);
        }
    }

    public void NotifyFireDespawned(Fire fire)
    {
        if (disposed || fire.parent != null)
        {
            return;
        }

        bool transitioned = tracker.RemoveFire(fire.Position.x, fire.Position.z, UpdateAffectedCell);
        if (transitioned)
        {
            UpdateNonFireDangerAt(fire.Position);
        }
    }

    public void SyncCostAll(bool isFenceBlocked, NativeArray<int> rawSource)
    {
        if (disposed)
        {
            return;
        }

        RebuildFireFreeGrid(isFenceBlocked, rawSource);
    }

    public void SyncCostCells(bool isFenceBlocked, NativeArray<int> rawSource, List<IntVec3> cellDeltas)
    {
        if (disposed)
        {
            return;
        }

        NativeArray<int> target = isFenceBlocked ? fireFreeFenceBlocked : fireFreeNormal;
        if (!target.IsCreated || !rawSource.IsCreated)
        {
            return;
        }

        CellIndices indices = map.cellIndices;
        for (int i = 0; i < cellDeltas.Count; i++)
        {
            int idx = indices.CellToIndex(cellDeltas[i]);
            if ((uint)idx < (uint)target.Length)
            {
                target[idx] = tracker.StripFireCost(idx, rawSource[idx]);
            }
        }
    }

    public void SyncNonFireDangerAll()
    {
        if (!disposed)
        {
            RebuildAllNonFireDanger();
        }
    }

    public void SyncNonFireDangerCells(List<IntVec3> cellDeltas)
    {
        if (disposed || !nonFireDanger.IsCreated)
        {
            return;
        }

        for (int i = 0; i < cellDeltas.Count; i++)
        {
            UpdateNonFireDangerAt(cellDeltas[i]);
        }
    }

    public NativeArray<int>.ReadOnly GetFireFreePathGrid(bool isFenceBlocked)
    {
        NativeArray<int> target = isFenceBlocked ? fireFreeFenceBlocked : fireFreeNormal;
        return target.AsReadOnly();
    }

    public NativeBitArray.ReadOnly NonFireDanger => nonFireDanger.AsReadOnly();

    private void RebuildFireFreeGrid(bool isFenceBlocked, NativeArray<int> rawSource)
    {
        NativeArray<int> target = isFenceBlocked ? fireFreeFenceBlocked : fireFreeNormal;
        if (!target.IsCreated || !rawSource.IsCreated || target.Length != rawSource.Length)
        {
            return;
        }

        if (!tracker.HasActiveFires)
        {
            target.CopyFrom(rawSource);
            return;
        }

        int len = target.Length;
        for (int i = 0; i < len; i++)
        {
            target[i] = tracker.StripFireCost(i, rawSource[i]);
        }
    }

    private void UpdateAffectedCell(int idx)
    {
        NativeArray<int> normalRaw = map.pathing.Normal.pathGrid.Grid_Unsafe;
        NativeArray<int> fencedRaw = map.pathing.FenceBlocked.pathGrid.Grid_Unsafe;
        if (fireFreeNormal.IsCreated && normalRaw.IsCreated && (uint)idx < (uint)fireFreeNormal.Length)
        {
            fireFreeNormal[idx] = tracker.StripFireCost(idx, normalRaw[idx]);
        }

        if (fireFreeFenceBlocked.IsCreated && fencedRaw.IsCreated && (uint)idx < (uint)fireFreeFenceBlocked.Length)
        {
            fireFreeFenceBlocked[idx] = tracker.StripFireCost(idx, fencedRaw[idx]);
        }
    }

    private void RebuildAllNonFireDanger()
    {
        if (!nonFireDanger.IsCreated)
        {
            return;
        }

        nonFireDanger.Clear();
        int count = map.cellIndices.NumGridCells;
        for (int i = 0; i < count; i++)
        {
            IntVec3 cell = map.cellIndices.IndexToCell(i);
            if (HasNonFireDanger(cell))
            {
                nonFireDanger.Set(i, true);
            }
        }
    }

    private void UpdateNonFireDangerAt(IntVec3 cell)
    {
        if (!nonFireDanger.IsCreated || !cell.InBounds(map))
        {
            return;
        }

        int idx = map.cellIndices.CellToIndex(cell);
        nonFireDanger.Set(idx, HasNonFireDanger(cell));
    }

    private bool HasNonFireDanger(IntVec3 cell)
    {
        TerrainDef? terrain = cell.GetTerrain(map);
        if (terrain != null && terrain.dangerous)
        {
            return true;
        }

        List<Thing> things = cell.GetThingList(map);
        for (int i = 0; i < things.Count; i++)
        {
            Thing thing = things[i];
            if (thing is not Pawn && thing is not Fire && thing.def.pathfinderDangerous)
            {
                return true;
            }
        }

        return false;
    }

    private void OnMapGeometryChanged(Building building)
    {
        tracker.BumpMapRevision();
    }

    private void OnCellGeometryChanged(IntVec3 cell)
    {
        tracker.BumpMapRevision();
    }
}
