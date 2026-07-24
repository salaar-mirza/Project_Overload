namespace ProjectOverload.Core.Events
{
    public struct LevelCompleteEvent
    {
        public int[] StarThresholds;

        public LevelCompleteEvent(int[] starThresholds)
        {
            StarThresholds = starThresholds;
        }
    }
}