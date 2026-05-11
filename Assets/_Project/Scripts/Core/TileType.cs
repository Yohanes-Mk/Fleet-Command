namespace FleetCommand.Core
{
    /// <summary>
    /// Represents the type of terrain a hex cell can have.
    /// </summary>
    public enum TileType
    {
        /// <summary>
        /// A standard traversable tile.
        /// </summary>
        Open,

        /// <summary>
        /// A dense asteroid field tile.
        /// </summary>
        Asteroid,

        /// <summary>
        /// A nebula tile.
        /// </summary>
        Nebula,

        /// <summary>
        /// A deep space tile.
        /// </summary>
        DeepSpace
    }
}
