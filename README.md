# Fire and Hazard Discipline

Clean-room RimWorld `1.7` (`net10.0`, C# 14) mod combining sealed-apparel fire/vacuum bonuses, non-flammable auto-beat-fire discipline, and fire-pathfinding exemptions with zero `PathGrid.CalculatedCostAt` transpilers and zero destructive `JobDriver_Wait` prefixes.

## Features
- **Apparel Sealing Bonuses (Additive XML `StatPart`s):** Preserves `Flammability` and `VacuumResistance` InfoCards on all non-Pawn ThingDefs. `VacuumResistance` bonus is strictly gated on `ModsConfig.OdysseyActive`. Persists `DefaultsInitialized` so clearing the armor/helmet lists stays empty.
- **Auto-Beat-Fire Discipline:** Surgical, `IsInvalid`-guarded `CodeMatcher` transpiler on `JobDriver_Wait.CheckForAutoAttack` around `WorkTags.Firefighting` so `Tactical Orders` Drafted Party Hunting, `VEF` MeleeReach, and `MVCF` continue working untouched.
- **Fire & Danger Pathfinding Exemption (Toggleable):** Per-cell fire refcounting and owned `NativeArray<int>` / `NativeBitArray` snapshots integrated via RimWorld 1.7's `CostSource`, `PersistentDangerSource`, `PathFinder.MapGridRequest.For`, and `PathFinderMapData.ParameterizeGridJob` — zero `PathGrid.CalculatedCostAt` transpiler, zero synchronous `handle.Complete()` stalls, deterministic `IDisposable` cleanup.

## Build & Test

```powershell
dotnet build Source/FireDiscipline.slnx -c Release
dotnet test Source/FireDiscipline.slnx -c Release --no-build
```

Opt-in RimWorld deployment:

```powershell
dotnet build Source/FireDiscipline.slnx -c Release -p:SkipRimWorldDeploy=false -p:RimWorldModsDir="D:/SteamLibrary/steamapps/common/RimWorld/Mods"
```
