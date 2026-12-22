using System.Collections.Generic;
using SurfRun.Game;
using UnityEngine;

namespace SurfRun.View
{
    internal sealed class CoveVisuals
    {
        readonly Transform root, rider, body, board, horizon;
        readonly Camera camera;
        readonly Transform[] legs = new Transform[4], arms = new Transform[4];
        readonly CoveWake wake;
        bool cameraReady;
        public bool ReducedMotion { get; set; }
        readonly CoveWater water;
        readonly Shader shader = Resources.Load<Shader>("Cove/Surf");
        readonly Dictionary<string, Material> paints = new Dictionary<string, Material>();
        readonly List<Transform> slots = new List<Transform>();
        readonly Dictionary<string, int> styles = new Dictionary<string, int>
        {
            ["dollar"] = 0, ["rock"] = 1, ["pearl"] = 2, ["jetski"] = 3,
            ["kelp"] = 4, ["magnet"] = 5, ["wax"] = 6, ["ramp"] = 7,
            ["coral"] = 8, ["foil"] = 9, ["jelly"] = 10, ["nitro"] = 11,
            ["surfer"] = 12, ["gust"] = 13, ["bolt"] = 14, ["ice"] = 15,
            ["berg"] = 16, ["vent"] = 17
        };
        readonly string[] art = { "coin", "rock", "gem", "fin", "crate", "magnet", "#54E8FF", "#FFB331",
            "buoy", "#46FFBD", "#FF54AD", "rocket", "#EC5238", "#FFCB69",
            "#FFE847", "#BCEFFF", "#83DEF9", "#FF6D17" };
        readonly float[] widths = { .8f, 1.75f, .8f, 1.3f, 1.3f, .82f, .85f, 3.6f, 1.6f, .95f, 2, 1, 1.6f, 2, 1, 2, 2, 3.6f };
        readonly float[] heights = { .82f, 1.82f, .75f, 1.57f, 1.38f, .85f, .45f, 1.4f, 2.2f, 1, 2, 1.1f, 2, 1, 2, 1.7f, 1, 1.4f };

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
            camera.gameObject.AddComponent<AudioListener>();
            wake = new CoveWake(root, Paint("#E0FCFF"));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(246, 162, 107, 255);
            camera.farClipPlane = 350;
            camera.nearClipPlane = .1f;
            water = new CoveWater(root, Paint("#FFFFFF"));
            horizon = Part(root, PrimitiveType.Quad, "cove-horizon", new Vector3(0, 40, 155), new Vector3(207,130,1));
            rider = new GameObject("Longboard").transform;
            rider.SetParent(root, false);
            board = Part(rider, PrimitiveType.Quad, "board", Vector3.zero, new Vector3(.91f,3,1));
            board.localRotation = Quaternion.Euler(90,0,0);
            body = new GameObject("Surfer").transform;
            body.SetParent(rider, false);
            const string skin = "#C77545", suit = "#172B59";
            for (int i=0; i<4; i++)
            {
                legs[i] = Part(rider,PrimitiveType.Capsule,i%2 == 0 ? skin : suit,Vector3.zero,Vector3.one);
                arms[i] = Part(body,PrimitiveType.Capsule,i%2 == 0 ? suit : skin,Vector3.zero,Vector3.one);
            }
            Part(body, PrimitiveType.Sphere,"#FF653D",new Vector3(0,1,0),new Vector3(.54f,.82f,.44f));
            Part(body, PrimitiveType.Sphere,skin,new Vector3(0,1.57f,0),Vector3.one*.43f);
            Part(body, PrimitiveType.Sphere,"#362344",new Vector3(0,1.69f,-.035f),new Vector3(.51f,.34f,.49f));
        }

        public void SetBreak(CampaignRoute.Break stage, int index)
        {
            ColorUtility.TryParseHtmlString(stage.Sky,out var sky);
            ColorUtility.TryParseHtmlString(stage.Water,out var sea);
            camera.backgroundColor = sky;
            horizon.gameObject.SetActive(index == 0);
            var channel = Paint("#FFFFFF");
            channel.SetColor("_Sea",sea);
            channel.SetColor("_Sky",sky);
            channel.SetFloat("_Biome",index);
        }

        public void Reset()
        {
            wake.Clear();
            cameraReady = false;
        }

        public void Step(CampaignRide ride, RideFeedback feedback)
        {
            if (!ReducedMotion) wake.Emit(ride,feedback);
        }

        static void Limb(Transform limb, Vector3 a, Vector3 b, float radius)
        {
            limb.localPosition = (a+b)*.5f;
            limb.localScale = new Vector3(radius,(b-a).magnitude*.5f+radius*.3f,radius);
            limb.localRotation = Quaternion.FromToRotation(Vector3.up,b-a);
        }

        void Pose(float bank, float tuck, bool grab, bool wiped)
        {
            body.localPosition = new Vector3(.12f*bank,-.31f*tuck,0);
            body.localRotation = Quaternion.Euler(8+18*tuck,0,wiped ? 75 : -bank*19);
            for (int i=0; i<2; i++)
            {
                int side = 2*i-1;
                var foot = new Vector3(0,.08f,side*.47f);
                var hip = body.localPosition + body.localRotation * new Vector3(0,.75f,side*.12f);
                var knee = (foot+hip)*.5f + new Vector3(.17f+.13f*tuck,.04f,side*.055f);
                Limb(legs[i*2],foot,knee,.17f);
                Limb(legs[i*2+1],knee,hip,.24f);
                var shoulder = new Vector3(side*.16f,1.25f,0);
                var elbow = new Vector3(side*(.54f-.12f*tuck),1.17f-.14f*tuck,side*.16f);
                var hand = new Vector3(side*.82f,1.02f+.22f*bank*side,.23f);
                if (grab && i == 0)
                {
                    hand = Quaternion.Inverse(body.localRotation)*(new Vector3(-.38f,.04f,0)-body.localPosition);
                    elbow = (shoulder+hand)*.5f + new Vector3(-.1f,0,-.08f);
                }
                Limb(arms[2*i],shoulder,elbow,.16f);
                Limb(arms[2*i+1],elbow,hand,.13f);
            }
        }

        public void Draw(CampaignRide ride, RideFeedback feedback)
        {
            ride.Position(out double s, out double x, out double h);
            var state = ride.Run.State;
            var p = ride.Surface(s,x);
            water.Draw(ride,s);
            rider.localPosition = new Vector3((float)p.X,(float)(p.Y+h)+.09f,0);
            float bank = (float)feedback.Bank;
            rider.localRotation = Quaternion.AngleAxis((float)p.Tilt*Mathf.Rad2Deg,Vector3.forward)
                * Quaternion.Euler((float)state.flip,(float)state.spin+bank*12,-bank*5);
            Pose(bank,(float)feedback.Tuck,state.mode == "air" && state.grabTicks > 0,state.mode == "wiped");
            wake.Draw(state.tick,s);
            float follow = (float)p.X*.77f;
            float motion = ReducedMotion ? 0 : 1;
            float ease = cameraReady ? 1-Mathf.Exp(-12*Mathf.Min(.1f,Time.unscaledDeltaTime)) : 1;
            float fov = (camera.aspect < .8f ? 76 : 58) + motion*(float)feedback.Speed*5;
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView,fov,ease);
            var target = new Vector3(follow,5.3f+(float)(p.Y*.68+h*.5)-motion*(float)feedback.Impact*.18f,-9);
            camera.transform.localPosition = Vector3.Lerp(camera.transform.localPosition,target,ease);
            Vector3 ahead = new Vector3(follow+motion*bank*.8f,1.1f+(float)(p.Y*.35+h*.4),8);
            var look = Quaternion.LookRotation(ahead-camera.transform.localPosition);
            camera.transform.localRotation = Quaternion.Slerp(camera.transform.localRotation,look,ease);
            cameraReady = true;

            int used = 0;
            for (int i = state.nextItem; i < ride.ItemCount; i++)
            {
                var item = ride.ItemAt(i);
                if (item.s > s + 115) break;
                if (item.sub || !styles.TryGetValue(item.t,out int style)) continue;
                bool ramp = item.t == "ramp" || item.t == "vent";
                if (used == slots.Count)
                    slots.Add(Part(root,PrimitiveType.Quad,art[style],Vector3.zero,Vector3.one));
                var slot = slots[used++];
                slot.gameObject.SetActive(true);
                slot.GetComponent<Renderer>().sharedMaterial = Paint(art[style]);
                var point = ride.Surface(item.s,ride.ItemAcross(i));
                float lift = item.t == "jelly" ? 2.2f : item.air ? (float)item.h : heights[style]*.5f + (style == 0 || style == 2 ? .45f : 0);
                if (style >= 9 && style != 11) Paint(art[style]).SetFloat("_Symbol",style);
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
            wake.Dispose();
            foreach (var mat in paints.Values) Object.Destroy(mat);
        }
    }
}
