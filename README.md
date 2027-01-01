# Fire and Hazard Discipline

![Fire and Hazard Discipline animated preview](Media/Preview.gif)

RimWorld 1.7 mod that rewards sealed power armor, keeps fireproof colonists from dropping drafted fire to beat out flames, and lets them path across burning tiles.

Replaces **Unburned** and **Do Not Avoid Fire**. Requires **Harmony**.

## What it does
- Sealed armor bonuses: Wearing both a sealed body armor and a sealed helmet lowers flammability (25% by default) and, with Odyssey installed, adds vacuum resistance (15% by default). Shows an active sealed-suit line in the pawn inspect pane and includes an **Auto-Detect Modded Gear** button in settings. Clearing a list leaves it empty.
- Auto-beat-fire discipline: Fireproof pawns stop rushing over to beat out adjacent flames while holding position or fighting, while pawns who are actually on fire always extinguish themselves. Includes a drafted **Hold fire discipline** toggle gizmo to override on the fly.
- Fire pathing exemption (toggleable): Lets fireproof pawns walk through burning tiles instead of detouring around fire, with editable flammability threshold sliders in mod settings.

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
