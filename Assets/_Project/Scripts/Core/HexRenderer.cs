using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Renders runtime hex meshes for each cell in a HexGrid.
    /// </summary>
    public class HexRenderer : MonoBehaviour
    {
        /// <summary>
        /// The radius used when generating each hex mesh.
        /// </summary>
        public float hexSize = 1f;

        /// <summary>
        /// Reference to the HexGrid component on this GameObject.
        /// </summary>
        public HexGrid Grid { get; private set; }

        /// <summary>
        /// The material used for open tiles.
        /// </summary>
        public Material matOpen;

        /// <summary>
        /// The material used for asteroid tiles.
        /// </summary>
        public Material matAsteroid;

        /// <summary>
        /// The material used for nebula tiles.
        /// </summary>
        public Material matNebula;

        /// <summary>
        /// The material used for deep space tiles.
        /// </summary>
        public Material matDeepSpace;

        private Mesh sharedHexMesh;

        private void Awake()
        {
            Grid = GetComponent<HexGrid>();
            if (Grid == null)
            {
                Debug.LogError("HexRenderer requires a HexGrid component on the same GameObject.", this);
            }
        }

        private void Start()
        {
            if (Grid == null)
            {
                return;
            }

            if (Grid.width <= 0 || Grid.height <= 0)
            {
                return;
            }

            sharedHexMesh = CreateHexMesh();
            RenderGrid();
        }

        private void RenderGrid()
        {
            float rowOffset = Mathf.Sqrt(3f);

            for (int col = 0; col < Grid.width; col++)
            {
                for (int row = 0; row < Grid.height; row++)
                {
                    Vector2Int coords = new Vector2Int(col, row);
                    HexCell cell = Grid.GetCell(coords);
                    if (cell == null)
                    {
                        continue;
                    }

                    GameObject hexObject = new GameObject($"Hex_{col}_{row}");
                    hexObject.transform.SetParent(transform, false);

                    float x = hexSize * 1.5f * col;
                    float z = hexSize * rowOffset * (row + 0.5f * (col % 2));
                    hexObject.transform.localPosition = new Vector3(x, 0f, z);
                    hexObject.transform.localRotation = Quaternion.identity;
                    hexObject.transform.localScale = Vector3.one;

                    MeshFilter meshFilter = hexObject.AddComponent<MeshFilter>();
                    meshFilter.sharedMesh = sharedHexMesh;

                    MeshRenderer meshRenderer = hexObject.AddComponent<MeshRenderer>();
                    Material tileMaterial = GetMaterialForTileType(cell.TileType);
                    if (tileMaterial != null)
                    {
                        meshRenderer.sharedMaterial = tileMaterial;
                    }
                    else
                    {
                        Debug.LogWarning($"No material assigned for tile type: {cell.TileType}", hexObject);
                    }
                }
            }
        }

        private Mesh CreateHexMesh()
        {
            Mesh mesh = new Mesh
            {
                name = "ProceduralHex"
            };

            Vector3[] vertices = new Vector3[7];
            vertices[0] = Vector3.zero;

            for (int i = 0; i < 6; i++)
            {
                float angleDeg = 60f * i;
                float angleRad = Mathf.Deg2Rad * angleDeg;
                float x = hexSize * Mathf.Cos(angleRad);
                float z = hexSize * Mathf.Sin(angleRad);
                vertices[i + 1] = new Vector3(x, 0f, z);
            }

            int[] triangles = new int[36];
            for (int i = 0; i < 6; i++)
            {
                int triIndex = i * 3;
                int current = i + 1;
                int next = i == 5 ? 1 : i + 2;

                // Front face (counter-clockwise from above) for upward normals.
                triangles[triIndex] = 0;
                triangles[triIndex + 1] = next;
                triangles[triIndex + 2] = current;

                // Back face (reverse winding) to make the hex double-sided.
                int backTriIndex = 18 + triIndex;
                triangles[backTriIndex] = 0;
                triangles[backTriIndex + 1] = current;
                triangles[backTriIndex + 2] = next;
            }

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private Material GetMaterialForTileType(TileType tileType)
        {
            switch (tileType)
            {
                case TileType.Open:
                    return matOpen;
                case TileType.Asteroid:
                    return matAsteroid;
                case TileType.Nebula:
                    return matNebula;
                case TileType.DeepSpace:
                    return matDeepSpace;
                default:
                    return null;
            }
        }
    }
}
