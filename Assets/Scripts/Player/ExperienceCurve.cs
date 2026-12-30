public static class ExperienceCurve
{
    public const int FirstThreshold = 600;

    // Calibrated against SampleScene's 30 waves, excluding optional reinforcements.
    public static int RequiredForNextLevel(int currentLevel)
    {
        int gained = currentLevel - 1;
        return FirstThreshold + 150 * gained + 11 * gained * gained;
    }

    // Fractional XP is discarded per kill, before adding it to the voyage total.
    public static int Reward(int baseXp, float multiplier) => (int)(baseXp * multiplier);
}
