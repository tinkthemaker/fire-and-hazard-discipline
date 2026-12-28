using FireDiscipline.Core;
using RimWorld;
using Verse;

namespace FireDiscipline.Sealing;

public sealed class StatPart_SealFlammability : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing is not Pawn pawn)
        {
            return;
        }

        bool isSealed = ApparelSealUtility.IsPawnSealed(pawn);
        val = SealBonusCalculator.ApplyFlammability(val, isPawn: true, isSealed, FireDisciplineUtility.Config);
    }

    public override string? ExplanationPart(StatRequest req)
    {
        if (req.Thing is not Pawn pawn || !FireDisciplineUtility.Config.EnableApparelSealing)
        {
            return null;
        }

        if (!ApparelSealUtility.IsPawnSealed(pawn))
        {
            return null;
        }

        float offset = FireDisciplineUtility.Config.SealingFlammabilityOffset;
        return $"{"FD_StatPartSealFlammability".Translate()}: {offset.ToStringPercentSigned()}";
    }
}
