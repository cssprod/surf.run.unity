using System.Collections.Generic;
using SurfRun.Game;
using UnityEngine;

namespace SurfRun.View
{
    internal sealed class CoveVisuals
    {
        readonly Transform root, rider, body, board;
        readonly Camera camera;
        readonly CoveWater water;
        readonly Shader shader = Resources.Load<Shader>("Cove/Surf");
        readonly Dictionary<string, Material> paints = new Dictionary<string, Material>();
        readonly List<Transform> slots = new List<Transform>();
        readonly Dictionary<string, int> styles = new Dictionary<string, int>
        {
            ["dollar"] = 0, ["rock"] = 1, ["pearl"] = 2, ["jetski"] = 3,
            ["kelp"] = 4, ["magnet"] = 5, ["wax"] = 6, ["ramp"] = 7
        };
        readonly string[] art = { "coin", "rock", "gem", "fin", "crate", "magnet", "#54E8FF", "#FFB331" };
        readonly float[] widths = { .8f, 1.75f, .8f, 1.3f, 1.3f, .82f, .85f, 3.6f };
        readonly float[] heights = { .82f, 1.82f, .75f, 1.57f, 1.38f, .85f, .45f, 1.4f };

        Material Paint(string key)
        {
            if (paints.TryGetValue(key, out var existing)) return existing;
            var mat = new Material(shader);
            if (ColorUtility.TryParseHtmlString(key, out var tint)) mat.color = tint;
            else mat.mainTexture = Resources.Load<Texture2D>("Cove/" + key);
            paints.Add(key, mat);
            return mat;
        }

        Transform Part(Transform parent, PrimitiveType shape, string key, Vector3 at, Vector3 size)
        {
            var obj = GameObject.CreatePrimitive(shape);
            obj.name = key;
            Object.Destroy(obj.GetComponent<Collider>());
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = at;
            obj.transform.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = Paint(key);
            return obj.transform;
        }

        public CoveVisuals(Transform root)
        {
            this.root = root;
            camera = new GameObject("Follow").AddComponent<Camera>();
            camera.transform.SetParent(root, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(246, 162, 107, 255);
            camera.farClipPlane = 350;
            camera.nearClipPlane = .1f;
            water = new CoveWater(root, Paint("#FFFFFF"));
            Part(root, PrimitiveType.Quad, "cove-horizon", new Vector3(0, 40, 155), new Vector3(207,130,1));
            rider = new GameObject("Longboard").transform;
            rider.SetParent(root, false);
            board = Part(rider, PrimitiveType.Quad, "board", Vector3.zero, new Vector3(.91f,3,1));
            board.localRotation = Quaternion.Euler(90,0,0);
            body = new GameObject("Surfer").transform;
            body.SetParent(rider, false);
            const string skin = "#C77545", suit = "#172B59";
            void Limb(Vector3 a, Vector3 b, float radius, string color)
            {
                var limb = Part(body, PrimitiveType.Capsule, color, (a+b)*.5f,
                    new Vector3(radius,(b-a).magnitude*.5f+radius*.3f,radius));
                limb.localRotation = Quaternion.FromToRotation(Vector3.up,b-a);
            }
            foreach (int side in new[] {-1,1})
            {
                var knee = new Vector3(.23f,.39f,side*.34f);
                Limb(new Vector3(0,.08f,side*.47f),knee,.17f,skin);
                Limb(knee,new Vector3(0,.75f,side*.12f),.24f,suit);
                var elbow = new Vector3(side*.54f,1.17f,side*.16f);
                Limb(new Vector3(side*.16f,1.25f,0),elbow,.16f,suit);
                Limb(elbow,new Vector3(side*.82f,1.02f,.23f),.13f,skin);
            }
            Part(body, PrimitiveType.Sphere,"#FF653D",new Vector3(0,1,0),new Vector3(.54f,.82f,.44f));
            Part(body, PrimitiveType.Sphere,skin,new Vector3(0,1.57f,0),Vector3.one*.43f);
            Part(body, PrimitiveType.Sphere,"#362344",new Vector3(0,1.69f,-.035f),new Vector3(.51f,.34f,.49f));
        }

        public void Draw(CampaignRide ride)
        {
            ride.Position(out double s, out double x, out double h);
            var state = ride.Run.State;
            var p = ride.Surface(s,x);
            water.Draw(ride,s);
            rider.localPosition = new Vector3((float)p.X,(float)(p.Y+h)+.09f,0);
            float lean = Mathf.Clamp((float)state.vx * -1.8f,-30,30);
            rider.localRotation = Quaternion.AngleAxis((float)p.Tilt*Mathf.Rad2Deg,Vector3.forward)
                * Quaternion.Euler((float)state.flip, (float)state.spin - lean*.45f,0);
            body.localRotation = Quaternion.Euler(state.crouch ? 29 : 9,0,state.mode == "wiped" ? 75 : lean);
            body.localScale = new Vector3(1,state.crouch || state.grabTicks > 0 ? .67f : 1,1);
            float follow = (float)p.X;
            camera.fieldOfView = camera.aspect < .8f ? 76 : 58;
            camera.transform.localPosition = new Vector3(follow*.77f,5.3f+(float)(p.Y*.68+h*.5),-9);
            camera.transform.LookAt(root.TransformPoint(new Vector3(follow*.77f,1.1f+(float)(p.Y*.35+h*.4),8)));

            int used = 0;
            for (int i = state.nextItem; i < ride.ItemCount; i++)
            {
                var item = ride.ItemAt(i);
                if (item.s > s + 115) break;
                if (item.sub || !styles.TryGetValue(item.t,out int style)) continue;
                bool ramp = item.t == "ramp";
                if (used == slots.Count)
                    slots.Add(Part(root,PrimitiveType.Quad,art[style],Vector3.zero,Vector3.one));
                var slot = slots[used++];
                slot.gameObject.SetActive(true);
                slot.GetComponent<Renderer>().sharedMaterial = Paint(art[style]);
                var point = ride.Surface(item.s,ride.ItemAcross(i));
                float lift = item.air ? (float)item.h : heights[style]*.5f + (style == 0 || style == 2 ? .45f : 0);
                slot.localPosition = new Vector3((float)(point.X+lift*point.NormalX),
                    (float)(point.Y+lift*point.NormalY),(float)(item.s-s) - (ramp ? 1.5f : 0));
                slot.localRotation = Quaternion.AngleAxis((float)point.Tilt*Mathf.Rad2Deg,Vector3.forward)
                    * Quaternion.Euler(ramp ? 65 : 0,0,0);
                slot.localScale = new Vector3(widths[style],ramp ? 3.3f : heights[style],1);
            }
            for (int i = used; i < slots.Count; i++) slots[i].gameObject.SetActive(false);
        }

        public void Dispose()
        {
            water.Dispose();
            foreach (var mat in paints.Values) Object.Destroy(mat);
        }
    }
}
