namespace PowerOfFire.DrawToPlay.Tests
{
    /// <summary>A Level node's data that may be a visit: its level's name and its own manifest.</summary>
    internal sealed class LevelVisitStubLevel : StateTreeTaskAsset, IStateTreeLevelVisit, IStateTreeSideTripEntry
    {
        public string level = "";

        public LevelObjectRegistry manifest;

        public bool trip;

        public bool sideTrip => trip;

        /// <summary>Whether the step that sends her in is done; none: no such step.</summary>
        public System.Func<StateTreeContextHost, bool> sentIn;

        public bool SentIn(StateTreeContextHost episode) => sentIn != null && sentIn(episode);

        public string levelName => level;

        public LevelObjectRegistry visitManifest
        {
            get => manifest;
            set => manifest = value;
        }
    }
}
