# Fire and Hazard Discipline

RimWorld 1.7 mod that rewards sealed power armor, keeps fireproof colonists from dropping drafted fire to beat out flames, and lets them path across burning tiles.

Replaces **Unburned** and **Do Not Avoid Fire**. Requires **Harmony**.

## What it does
- Sealed armor bonuses: Wearing both a sealed body armor and a sealed helmet lowers flammability (25% by default) and, with Odyssey installed, adds vacuum resistance (15% by default). Edit the armor and helmet lists in mod settings; if you clear a list, it stays empty.
- Auto-beat-fire discipline: Fireproof pawns stop rushing over to beat out adjacent flames while holding position or fighting. Leaves drafted hunting and melee/ranged combat mods intact.
- Fire pathing exemption (toggleable): Lets fireproof pawns walk through burning tiles instead of detouring around fire.

## Build & Test

```powershell
dotnet build Source/FireDiscipline.slnx -c Release
dotnet test Source/FireDiscipline.slnx -c Release --no-build
```

Opt-in RimWorld deployment:

```powershell
dotnet build Source/FireDiscipline.slnx -c Release -p:SkipRimWorldDeploy=false -p:RimWorldModsDir="D:/SteamLibrary/steamapps/common/RimWorld/Mods"
```

## License
MIT
