using System.Collections.Generic;
using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Generates and stores a runtime hex grid as data.
    /// </summary>
    public class HexGrid : MonoBehaviour
    {
        /// <summary>
        /// The number of columns in the grid.
        /// </summary>
        public int width = 10;

        /// <summary>
        /// The number of rows in the grid.
        /// </summary>
        public int height = 10;

        private readonly Dictionary<Vector2Int, HexCell> cells = new Dictionary<Vector2Int, HexCell>();

        private void Awake()
        {
            GenerateGrid();
        }

        private void GenerateGrid()
        {
            cells.Clear();

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Vector2Int coordinates = new Vector2Int(x, y);
                    HexCell cell = new HexCell(coordinates);
                    cell.TileType = GetRandomTileType();
                    cells[coordinates] = cell;
                }
            }
        }

        private TileType GetRandomTileType()
        {
            float roll = Random.value;

            if (roll < 0.5f)
            {
                return TileType.Open;
            }

            if (roll < 0.7f)
            {
                return TileType.Asteroid;
            }

            if (roll < 0.9f)
            {
                return TileType.Nebula;
            }

            return TileType.DeepSpace;
        }

        /// <summary>
        /// Gets a cell at the specified grid coordinates.
        /// </summary>
        /// <param name="coords">The coordinates to look up.</param>
        /// <returns>The matching cell, or null if none exists.</returns>
        public HexCell GetCell(Vector2Int coords)
        {
            return cells.TryGetValue(coords, out HexCell cell) ? cell : null;
        }

        /// <summary>
        /// Converts grid coordinates to the world-space center position of that hex.
        /// </summary>
        /// <param name="coordinates">The grid coordinates to convert.</param>
        /// <returns>The world-space center position of the requested hex.</returns>
        public Vector3 GetWorldPosition(Vector2Int coordinates)
        {
            float size = 1f;
            HexRenderer hexRenderer = GetComponent<HexRenderer>();
            if (hexRenderer != null)
            {
                size = hexRenderer.hexSize;
            }

            float x = size * 1.5f * coordinates.x;
            float z = size * Mathf.Sqrt(3f) * (coordinates.y + 0.5f * (coordinates.x % 2));
            return new Vector3(x, 0f, z);
        }
    }
}
