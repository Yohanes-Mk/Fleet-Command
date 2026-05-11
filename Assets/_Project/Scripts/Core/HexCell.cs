using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Represents data for a single hex cell on the grid.
    /// </summary>
    public class HexCell
    {
        /// <summary>
        /// The grid coordinates of this cell.
        /// </summary>
        public Vector2Int Coordinates;

        /// <summary>
        /// The terrain type of this cell.
        /// </summary>
        public TileType TileType;

        /// <summary>
        /// Indicates whether this cell is currently visible.
        /// </summary>
        public bool IsVisible;

        /// <summary>
        /// Indicates whether this cell has been explored.
        /// </summary>
        public bool IsExplored;

        /// <summary>
        /// Initializes a new hex cell with default visibility and exploration values.
        /// </summary>
        /// <param name="coordinates">The coordinates for the new cell.</param>
        public HexCell(Vector2Int coordinates)
        {
            Coordinates = coordinates;
            TileType = TileType.Open;
            IsVisible = false;
            IsExplored = false;
        }
    }
}
