namespace FireDiscipline.Core;

/// <summary>
/// Tracks per-cell unattached fire reference counts and derives the exact RimWorld 1.7
/// PathGrid fire traversal cost delta (+1000 on cell, +150 per adjacent burning cell).
/// </summary>
public sealed class FireCellTracker
{
    public const int ImpassableCost = 10000;
    public const int FireCenterCost = 1000;
    public const int FireAdjacentCost = 150;

    private readonly int sizeX;
    private readonly int sizeZ;
    private readonly int[] fireRefCounts;
    private readonly int[] fireCostDeltas;
    private int activeBurningCells;

    public int CellCount => fireRefCounts.Length;
    public int ActiveBurningCells => activeBurningCells;
    public bool HasActiveFires => activeBurningCells > 0;
    public int Revision { get; private set; }

    public FireCellTracker(int sizeX, int sizeZ)
    {
        if (sizeX <= 0 || sizeZ <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sizeX), "Map dimensions must be positive.");
        }

        this.sizeX = sizeX;
        this.sizeZ = sizeZ;
        int count = sizeX * sizeZ;
        fireRefCounts = new int[count];
        fireCostDeltas = new int[count];
    }

    public int CellToIndex(int x, int z) => (z * sizeX) + x;

    public void Clear()
    {
        Array.Clear(fireRefCounts, 0, fireRefCounts.Length);
        Array.Clear(fireCostDeltas, 0, fireCostDeltas.Length);
        activeBurningCells = 0;
        Revision++;
    }

    /// <summary>
    /// Increments the fire count for (x, z). When transitioning 0 -> 1, updates 3x3 cost deltas.
    /// </summary>
    public bool AddFire(int x, int z, Action<int>? onAffectedCell = null)
    {
        if (!InBounds(x, z))
        {
            return false;
        }

        int index = CellToIndex(x, z);
        fireRefCounts[index]++;
        if (fireRefCounts[index] == 1)
        {
            activeBurningCells++;
            ApplyNeighborhoodDelta(x, z, +1, onAffectedCell);
            Revision++;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Decrements the fire count for (x, z). When transitioning 1 -> 0, removes 3x3 cost deltas.
    /// </summary>
    public bool RemoveFire(int x, int z, Action<int>? onAffectedCell = null)
    {
        if (!InBounds(x, z))
        {
            return false;
        }

        int index = CellToIndex(x, z);
        if (fireRefCounts[index] <= 0)
        {
            return false;
        }

        fireRefCounts[index]--;
        if (fireRefCounts[index] == 0)
        {
            activeBurningCells--;
            ApplyNeighborhoodDelta(x, z, -1, onAffectedCell);
            Revision++;
            return true;
        }

        return false;
    }

    public int GetFireCount(int x, int z)
        => InBounds(x, z) ? fireRefCounts[CellToIndex(x, z)] : 0;

    public int GetFireCostDelta(int index)
        => (uint)index < (uint)fireCostDeltas.Length ? fireCostDeltas[index] : 0;

    public int StripFireCost(int index, int rawCost)
    {
        if (rawCost >= ImpassableCost || (uint)index >= (uint)fireCostDeltas.Length)
        {
            return rawCost;
        }

        int delta = fireCostDeltas[index];
        if (delta <= 0)
        {
            return rawCost;
        }

        int stripped = rawCost - delta;
        return stripped < 0 ? 0 : stripped;
    }

    public void BumpMapRevision() => Revision++;

    private void ApplyNeighborhoodDelta(int cx, int cz, int sign, Action<int>? onAffectedCell)
    {
        for (int dz = -1; dz <= 1; dz++)
        {
            int z = cz + dz;
            if ((uint)z >= (uint)sizeZ)
            {
                continue;
            }

            for (int dx = -1; dx <= 1; dx++)
            {
                int x = cx + dx;
                if ((uint)x >= (uint)sizeX)
                {
                    continue;
                }

                int idx = CellToIndex(x, z);
                int amount = (dx == 0 && dz == 0) ? FireCenterCost : FireAdjacentCost;
                int updated = fireCostDeltas[idx] + (sign * amount);
                fireCostDeltas[idx] = updated < 0 ? 0 : updated;
                onAffectedCell?.Invoke(idx);
            }
        }
    }

    private bool InBounds(int x, int z) => (uint)x < (uint)sizeX && (uint)z < (uint)sizeZ;
}
