using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Utility methods for hex grid calculations using odd-Q vertical offset coordinates.
    /// </summary>
    public static class HexUtils
    {
        /// <summary>
        /// Computes the hex distance between two odd-Q offset coordinates by converting
        /// each to cube coordinates first.
        /// </summary>
        /// <param name="a">First grid position (col, row).</param>
        /// <param name="b">Second grid position (col, row).</param>
        /// <returns>The minimum number of hex steps between the two positions.</returns>
        public static int HexDistance(Vector2Int a, Vector2Int b)
        {
            int ax = a.x;
            int az = a.y - (a.x - (a.x & 1)) / 2;
            int ay = -ax - az;

            int bx = b.x;
            int bz = b.y - (b.x - (b.x & 1)) / 2;
            int by = -bx - bz;

            return Mathf.Max(Mathf.Abs(ax - bx), Mathf.Abs(ay - by), Mathf.Abs(az - bz));
        }
    }
}
