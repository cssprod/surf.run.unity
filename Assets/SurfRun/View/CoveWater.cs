using SurfRun.Game;
using UnityEngine;

namespace SurfRun.View
{
    internal sealed class CoveWater
    {
        const int Columns = 41, Rows = 55;
        readonly Vector3[] vertices = new Vector3[Rows * Columns];
        readonly Mesh mesh = new Mesh { name = "Cove surface" };
        readonly Material water;

        public CoveWater(Transform parent, Material material)
        {
            water = material;
            water.SetFloat("_Ocean", 1);
            var obj = new GameObject("Wave");
            obj.transform.SetParent(parent, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = water;
            var uv = new Vector2[vertices.Length];
            var indices = new int[(Columns - 1) * (Rows - 1) * 6];
            int j = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                int col = i % Columns, row = i / Columns;
                uv[i] = new Vector2(col / 20f - 1, row * 3 - 15);
                if (col == Columns - 1 || row == Rows - 1) continue;
                indices[j++] = i; indices[j++] = i + Columns; indices[j++] = i + 1;
                indices[j++] = i + 1; indices[j++] = i + Columns; indices[j++] = i + Columns + 1;
            }
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = indices;
        }

        public void Draw(CampaignRide ride, double s)
        {
            water.SetFloat("_Travel", (float)s);
            for (int i = 0; i < vertices.Length; i++)
            {
                float z = i / Columns * 3 - 15;
                var p = ride.Surface(s + z, (i % Columns / 20.0 - 1) * ride.HalfWidth);
                vertices[i] = new Vector3((float)p.X, (float)p.Y, z);
            }
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
        }

        public void Dispose() => Object.Destroy(mesh);
    }
}
