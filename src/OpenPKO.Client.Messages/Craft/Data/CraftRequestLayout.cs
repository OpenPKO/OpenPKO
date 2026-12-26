namespace OpenPKO.Client.Messages.Craft.Data
{
    public record CraftRequestLayout(int SlotCount, CraftAnswerKind AnswerKind, int? StartAnswer)
    {
        public const int BigBet = 1;

        public const int SmallBet = 0;

        public const int FullPercent = 100;

        private const int FullSlotCount = 6;

        private const int AnalyzeSlotCount = 4;

        private const int CraftingStartAnswer = 1;

        private const int CookingStartAnswer = 0;

        public static CraftRequestLayout Of(CraftSkill skill)
        {
            return skill switch
            {
                CraftSkill.Analyze => new CraftRequestLayout(AnalyzeSlotCount, CraftAnswerKind.None, null),
                CraftSkill.Crafting => new CraftRequestLayout(FullSlotCount, CraftAnswerKind.Bet, CraftingStartAnswer),
                CraftSkill.Cooking => new CraftRequestLayout(FullSlotCount, CraftAnswerKind.Percent,
                    CookingStartAnswer),
                _ => new CraftRequestLayout(FullSlotCount, CraftAnswerKind.None, null),
            };
        }
    }
}
