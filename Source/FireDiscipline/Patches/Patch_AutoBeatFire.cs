using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;
using Verse.AI;

namespace FireDiscipline.Patches;

/// <summary>
/// Surgical, IsInvalid-guarded transpiler on JobDriver_Wait.CheckForAutoAttack.
/// Never uses return false, preserving Tactical Orders Party Hunting, VEF MeleeReach, and MVCF.
/// </summary>
[HarmonyPatch(typeof(JobDriver_Wait), nameof(JobDriver_Wait.CheckForAutoAttack))]
public static class Patch_AutoBeatFire
{
    private static readonly MethodInfo WorkTagIsDisabledMethod =
        AccessTools.Method(typeof(Pawn), nameof(Pawn.WorkTagIsDisabled));
    private static readonly FieldInfo JobDriverPawnField =
        AccessTools.Field(typeof(JobDriver), nameof(JobDriver.pawn));
    private static readonly MethodInfo AllowAutoBeatFireMethod =
        AccessTools.Method(typeof(FireDisciplineUtility), nameof(FireDisciplineUtility.AllowAutoBeatFire));

    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var codes = new List<CodeInstruction>(instructions);
        var matcher = new CodeMatcher(codes);

        matcher.MatchEndForward(
            new CodeMatch(OpCodes.Ldc_I4, (int)WorkTags.Firefighting),
            new CodeMatch(OpCodes.Callvirt, WorkTagIsDisabledMethod),
            new CodeMatch(OpCodes.Ldc_I4_0),
            new CodeMatch(OpCodes.Ceq));

        if (matcher.IsInvalid)
        {
            Log.Warning("[Fire and Hazard Discipline] CheckForAutoAttack IL anchor not found; auto-beat-fire suppression skipped.");
            return codes;
        }

        // Stack immediately after ceq holds bool (!WorkTagIsDisabled(Firefighting)).
        // Evaluate AllowAutoBeatFire(vanillaFlag, this.pawn) before br.s joins into stloc.1.
        matcher.Advance(1).Insert(
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Ldfld, JobDriverPawnField),
            new CodeInstruction(OpCodes.Call, AllowAutoBeatFireMethod));

        return matcher.InstructionEnumeration();
    }
}
