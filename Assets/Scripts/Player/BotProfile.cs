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
            float laneJitter = (laneIndex - 1) * 0.02f;
            float mistakeJitter = baseProfile.MistakeRate < 0.03f
                ? laneIndex * 0.003f
                : laneIndex * 0.02f;
            return new BotProfile(
                baseProfile.SpeedScale - laneJitter,
                baseProfile.ReactionDelay + laneIndex * 0.015f,
                baseProfile.MistakeRate + mistakeJitter,
                baseProfile.JumpTiming,
                baseProfile.LookDistance);
        }

        private static BotProfile CreateBase(BotDifficulty difficulty)
        {
            if (difficulty == BotDifficulty.Easy)
            {
                return new BotProfile(0.76f, 0.4f, 0.34f, 0.32f, 5f);
            }

            if (difficulty == BotDifficulty.Hard)
            {
                return new BotProfile(1.04f, 0.02f, 0.006f, -0.02f, 14f);
            }

            return new BotProfile(0.9f, 0.12f, 0.07f, 0.06f, 9.5f);
        }
    }
}
