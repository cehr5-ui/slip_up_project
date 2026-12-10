namespace SlipUp
{
    internal readonly struct BotProfile
    {
        internal BotProfile(
            float speedScale,
            float reactionDelay,
            float mistakeRate,
            float jumpTiming,
            float lookDistance)
        {
            SpeedScale = speedScale;
            ReactionDelay = reactionDelay;
            MistakeRate = mistakeRate;
            JumpTiming = jumpTiming;
            LookDistance = lookDistance;
        }

        internal float SpeedScale { get; }

        internal float ReactionDelay { get; }

        internal float MistakeRate { get; }

        internal float JumpTiming { get; }

        internal float LookDistance { get; }

        internal static BotProfile FromDifficulty(BotDifficulty difficulty, int laneIndex)
        {
            BotProfile baseProfile = CreateBase(difficulty);
            float laneJitter = (laneIndex - 1) * 0.03f;
            return new BotProfile(
                baseProfile.SpeedScale - laneJitter,
                baseProfile.ReactionDelay + laneIndex * 0.02f,
                baseProfile.MistakeRate + laneIndex * 0.015f,
                baseProfile.JumpTiming,
                baseProfile.LookDistance);
        }

        private static BotProfile CreateBase(BotDifficulty difficulty)
        {
            if (difficulty == BotDifficulty.Easy)
            {
                return new BotProfile(0.78f, 0.36f, 0.28f, 0.28f, 5.5f);
            }

            if (difficulty == BotDifficulty.Hard)
            {
                return new BotProfile(1.1f, 0.035f, 0.015f, -0.05f, 12.5f);
            }

            return new BotProfile(0.94f, 0.14f, 0.08f, 0.08f, 8.5f);
        }
    }
}
