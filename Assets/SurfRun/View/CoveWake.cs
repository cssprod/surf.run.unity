using SurfRun.Game;
using SurfRun.Sim.V4;
using UnityEngine;

namespace SurfRun.View
{
    // Two lines of foam and ballistic spray share one bounded, reusable mesh.
    internal sealed class CoveWake
    {
        const int Capacity = 96;
        struct Drop
        {
            public Vector3 start, velocity;
            public double distance;
            public int tick;
            public float size;
        }

        readonly Drop[] drops = new Drop[Capacity];
        readonly Vector3[] points = new Vector3[Capacity*3];
        readonly Mesh mesh = new Mesh { name = "Foam and spray" };
        int cursor;

        public CoveWake(Transform root, Material foam)
        {
            var obj = new GameObject("Wake");
            obj.transform.SetParent(root,false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = foam;
            int[] indices = new int[points.Length];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            mesh.MarkDynamic();
            mesh.vertices = points;
            mesh.triangles = indices;
        }

        public void Clear()
        {
            System.Array.Clear(drops,0,Capacity);
            cursor = 0;
        }

        public void Emit(CampaignRide ride, RideFeedback feedback)
        {
            var st = ride.Run.State;
            if (st.mode != "ride") return;
            var p = ride.Surface(st.s,st.x);
            var normal = new Vector3((float)p.NormalX,(float)p.NormalY,0);
            var tangent = new Vector3(normal.y,-normal.x,0);
            var origin = new Vector3((float)p.X,(float)p.Y,-.85f);
            float force = (float)feedback.Spray;
            int count = (st.ev & EV.LAND) != 0 ? 18 : 2 + (int)(force*3);
            for (int i = 0; i < count; i++)
            {
                bool foam = i < 2;
                float side = (i & 1) == 0 ? -1 : 1;
                float scatter = ((st.tick*37 + i*19) % 53) / 53f;
                drops[cursor] = new Drop {
                    start = origin + normal*.13f + tangent*(side*.24f),
                    velocity = tangent*(side*(foam ? 1.3f : 2+scatter*4) - (float)feedback.Bank)
                        + normal*(foam ? 1.2f : 2+force*5*scatter),
                    distance = st.s, tick = st.tick,
                    size = foam ? .26f : .055f + .08f*scatter
                };
                cursor = (cursor+1)%Capacity;
            }
        }

        public void Draw(int tick, double distance)
        {
            for (int i=0; i<Capacity; i++)
            {
                var d = drops[i];
                float age = (tick-d.tick)/60f;
                int j = 3*i;
                if (age >= .42f || d.size == 0)
                {
                    points[j] = points[j+1] = points[j+2] = Vector3.zero;
                    continue;
                }
                float r = d.size*(1-age/.42f);
                Vector3 p = d.start + d.velocity*age + new Vector3(0,-5*age*age,(float)(d.distance-distance));
                points[j] = p - Vector3.right*r;
                points[j+1] = p + Vector3.right*r;
                points[j+2] = p + new Vector3(0,r,-r*2);
            }
            mesh.vertices = points;
            mesh.RecalculateBounds();
        }

        public void Dispose() => Object.Destroy(mesh);
    }
}
