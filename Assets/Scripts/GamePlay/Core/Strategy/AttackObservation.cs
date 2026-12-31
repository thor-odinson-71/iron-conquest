namespace IronConquest.Core.Strategy
{
    // One completed scan of attack candidates; chance is the policy's estimate using its reserve.
    // Selected means one attack command (one dice round), not a whole conquest.
    public readonly struct AttackObservation
    {
        public int LegalCandidates { get; }
        public int RiskQualifiedCandidates { get; }
        public int EligibleCandidates { get; }
        public bool Selected { get; }
        public int SelectedChanceBasisPoints { get; }
        public bool SelectedFocused { get; }
        public int? Goal { get; }
        public bool HasCard { get; }

        public AttackObservation(int legal, int riskQualified, int eligible, bool selected,
            int chance, bool focused, int? goal, bool hasCard)
        {
            LegalCandidates = legal; RiskQualifiedCandidates = riskQualified;
            EligibleCandidates = eligible; Selected = selected; SelectedChanceBasisPoints = chance;
            SelectedFocused = focused; Goal = goal; HasCard = hasCard;
        }
    }
}
