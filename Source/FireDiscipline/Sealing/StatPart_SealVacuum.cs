using FireDiscipline.Core;
using RimWorld;
using Verse;

namespace FireDiscipline.Sealing;

public sealed class StatPart_SealVacuum : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (!ModsConfig.OdysseyActive || req.Thing is not Pawn pawn)
        {
            return;
        }

        bool isSealed = ApparelSealUtility.IsPawnSealed(pawn);
        val = SealBonusCalculator.ApplyVacuumResistance(val, isPawn: true, isSealed, odysseyActive: true, FireDisciplineUtility.Config);
    }

    public override string? ExplanationPart(StatRequest req)
    {
        if (!ModsConfig.OdysseyActive || req.Thing is not Pawn pawn || !FireDisciplineUtility.Config.EnableApparelSealing)
        {
            return null;
        }

        if (!ApparelSealUtility.IsPawnSealed(pawn))
        {
            return null;
        }

        float offset = FireDisciplineUtility.Config.SealingVacuumOffset;
        return $"{"FD_StatPartSealVacuum".Translate()}: {offset.ToStringPercentSigned()}";
    }
}
