namespace SlipUp
{
    internal enum RacerStatus
    {
        None = 0,
        Racing = 1,
        Finished = 2,
        Eliminated = 3,
    }

    internal sealed class RaceStanding
    {
        internal string Name { get; set; }

        internal int Place { get; set; }

        internal bool IsPlayer { get; set; }

        internal RacerStatus Status { get; set; }

        internal float TimeSeconds { get; set; }

        internal float Progress { get; set; }

        internal Runner Runner { get; set; }
    }
}
