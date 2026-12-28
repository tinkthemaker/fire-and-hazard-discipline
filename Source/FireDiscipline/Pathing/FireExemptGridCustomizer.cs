using LudeonTK;
using Unity.Collections;
using Verse;

namespace FireDiscipline.Pathing;

/// <summary>
/// Stable per-map cache-key marker distinguishing fire-exempt PathGridJob entries inside RimWorld's
/// native PathFinder.gridJobLookup dictionary without copying or stalling the main thread.
/// </summary>
public sealed class FireExemptGridCustomizer : PathRequest.IPathGridCustomizer
{
    public NativeArray<ushort> GetOffsetGrid() => NativeArrayUtility.EmptyArray<ushort>();
}
