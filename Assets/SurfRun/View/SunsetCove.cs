using SurfRun.Game;
using SurfRun.Sim.V4;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using FingerTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace SurfRun.View
{
    public sealed class SunsetCove : MonoBehaviour
    {
        CampaignRide ride;
        readonly CampaignRoute route = new CampaignRoute();
        int? flipping;
        Rect flip;
        int flipDirection;
        CoveVisuals visuals;
        Tuning tuning;
        RideFeedback feedback;
        CoveAudio sound;
        Rect mute, vibration, motion;
        bool ready = true;
        int? jumping, stalling;
        Rect jump, stall, action, pause;
        float scale;

        bool Ended => ride.Run.State.mode == "wiped" || ride.Run.State.mode == "done";
        bool Menu => ready || ride.Clock.Paused || Ended;

        void OnEnable() => EnhancedTouchSupport.Enable();
        void OnDisable() => EnhancedTouchSupport.Disable();
        void OnDestroy()
        {
            if (ride != null) ride.Clock.Stepped -= OnStep;
            sound?.Dispose();
            visuals?.Dispose();
        }

        void OnStep(SimState state)
        {
            feedback.Step(state);
            visuals.Step(ride,feedback);
            sound.Step(feedback,state.tick,Ended);
        }

        CampaignRide LoadBreak()
        {
            var stage = route.Current;
            var data = Resources.Load<TextAsset>("Cove/" + stage.Id);
            if (data == null) throw new System.InvalidOperationException("Missing course " + stage.Id);
            var result = new CampaignRide(data.text,tuning,stage.Par);
            visuals.SetBreak(stage,route.Index);
            return result;
        }

        void Start()
        {
            tuning = Loadout.Stock(new Tuning(), new Board { id = "longboard", turn = .9, land = 1.3, pop = 1 });
            visuals = new CoveVisuals(transform);
            ride = LoadBreak();
            sound = new CoveAudio(gameObject);
            feedback = new RideFeedback();
            ride.Clock.Stepped += OnStep;
            Layout();
            visuals.Draw(ride,feedback);
        }

        void Layout()
        {
            var safe = Screen.safeArea;
            scale = Mathf.Max(.7f, Mathf.Min(safe.width/320f,safe.height/320f));
            float top = Screen.height-safe.yMax, bottom = Screen.height-safe.yMin;
            jump = new Rect(safe.xMax-90*scale,bottom-66*scale,80*scale,54*scale);
            stall = new Rect(safe.xMin+10*scale,jump.y,jump.width,jump.height);
            flip = new Rect(safe.center.x-52*scale,jump.y,104*scale,jump.height);
            pause = new Rect(safe.xMax-66*scale,top+4*scale,62*scale,44*scale);
            action = new Rect(safe.center.x-94*scale, Screen.height-safe.center.y+12*scale,188*scale,52*scale);
            mute = new Rect(action.center.x-153*scale,action.yMax+7*scale,100*scale,46*scale);
            vibration = new Rect(action.center.x-50*scale,mute.y,mute.width,mute.height);
            motion = new Rect(action.center.x+53*scale,mute.y,mute.width,mute.height);
        }

        void Pause()
        {
            if (ride == null || Menu) return;
            ride.Pause(true);
            sound.Stop();
            jumping = stalling = flipping = null;
        }

        void OnApplicationPause(bool value) { if (value) Pause(); }
        void OnApplicationFocus(bool value) { if (!value) Pause(); }

        void Play()
        {
            if (Ended)
            {
                ride.Clock.Stepped -= OnStep;
                if (ride.Run.State.mode == "done")
                {
                    route.Resolve("done");
                    ride = LoadBreak();
                }
                else ride.Restart();
                ride.Clock.Stepped += OnStep;
                feedback = new RideFeedback();
                visuals.Reset();
                sound.Stop();
            }
            ready = false;
            jumping = stalling = flipping = null;
            ride.Pause(false);
        }

        void Pointer(int id, Vector2 screen, bool down, bool up)
        {
            var gui = new Vector2(screen.x,Screen.height-screen.y);
            var controls = ride.Controls;
            if (up)
            {
                if (flipping == id) flipping = null;
                if (jumping == id) jumping = null;
                if (stalling == id) stalling = null;
                controls.End(id);
                return;
            }
            if (Menu)
            {
                if (!down) return;
                if (action.Contains(gui)) Play();
                else if (mute.Contains(gui)) sound.Toggle();
                else if (motion.Contains(gui)) visuals.ReducedMotion = !visuals.ReducedMotion;
                else if (vibration.Contains(gui) && Application.platform == RuntimePlatform.Android)
                    sound.Haptics = !sound.Haptics;
                return;
            }
            if (down)
            {
                if (pause.Contains(gui)) { Pause(); return; }
                if (jump.Contains(gui)) jumping = id;
                else if (stall.Contains(gui)) stalling = id;
                else if (ride.Run.State.mode == "air" && flip.Contains(gui))
                {
                    flipping = id;
                    flipDirection = gui.x < flip.center.x ? -1 : 1;
                }
                else controls.Begin(id,screen.x,false);
            }
            else controls.Move(id,screen.x,Screen.width);
        }

        void Update()
        {
            Layout();
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) Pause();
            if (Menu && keys != null && keys.enterKey.wasPressedThisFrame) Play();
            var touches = FingerTouch.activeTouches;
            foreach (var touch in touches)
                Pointer(touch.touchId,touch.screenPosition,touch.phase == Phase.Began,
                    touch.phase == Phase.Ended || touch.phase == Phase.Canceled);
            var mouse = Mouse.current;
            if (mouse != null && touches.Count == 0 && (mouse.leftButton.isPressed || mouse.leftButton.wasReleasedThisFrame))
                Pointer(-1,mouse.position.ReadValue(),mouse.leftButton.wasPressedThisFrame,mouse.leftButton.wasReleasedThisFrame);
            if (!Menu)
            {
                var controls = ride.Controls;
                int direction = keys == null ? 0 : (keys.rightArrowKey.isPressed ? 1 : 0) - (keys.leftArrowKey.isPressed ? 1 : 0);
                if (direction == 0) controls.End(-2);
                else
                {
                    controls.End(-2);
                    controls.Begin(-2,0,false);
                    controls.Move(-2,direction,1);
                }
                bool air = ride.Run.State.mode == "air";
                bool held = jumping.HasValue || (keys != null && keys.spaceKey.isPressed);
                bool low = stalling.HasValue || (keys != null && keys.downArrowKey.isPressed);
                if (!air) flipping = null;
                int rotation = flipping.HasValue ? flipDirection : 0;
                if (keys != null && keys.qKey.isPressed) rotation = -1;
                if (keys != null && keys.eKey.isPressed) rotation = 1;
                controls.Buttons(held,low,air && held ? 1 : 0,air ? rotation : 0,air && low);
                ride.Clock.Update(Time.unscaledDeltaTime);
                visuals.Draw(ride,feedback);
            }
        }

        void OnGUI()
        {
            if (ride == null) return;
            var st = ride.Run.State;
            var safe = Screen.safeArea;
            var style = GUI.skin.box;
            int size = style.fontSize;
            var alignment = style.alignment;
            style.fontSize = Mathf.RoundToInt(15*scale);
            style.alignment = TextAnchor.MiddleCenter;
            GUI.Box(new Rect(safe.xMin+5*scale,pause.y,224*scale,pause.height),
                $"Score {Rules.Score(st,tuning):0}   •   Coins {st.coins:0}   •   {st.s:0} m",style);
            if (Menu)
            {
                string title = ready ? route.Current.Name : Ended ? (st.mode == "done" ? route.Current.Name + " complete" : "Wipeout") : "Paused";
                GUI.Box(new Rect(action.center.x-145*scale,action.y-76*scale,290*scale,72*scale),
                    title + (ready ? "\nDrag left or right to carve" : ""),style);
                style.fontSize = Mathf.RoundToInt(12*scale);
                GUI.Box(mute,sound.Enabled ? "Sound on" : "Sound off",style);
                if (Application.platform == RuntimePlatform.Android)
                    GUI.Box(vibration,sound.Haptics ? "Vibrate on" : "Vibrate off",style);
                GUI.Box(motion,visuals.ReducedMotion ? "Low motion" : "Full motion",style);
                style.fontSize = Mathf.RoundToInt(15*scale);
                if (st.mode == "done") style.fontSize = Mathf.RoundToInt(12*scale);
                GUI.Box(action,ready ? "Play" : st.mode == "done" ?
                    (route.Bonus ? "Restart campaign" : "Next: " + route.Next.Name) : Ended ? "Ride again" : "Resume",style);
            }
            else
            {
                GUI.Box(pause,"Pause",style);
                GUI.Box(jump,st.mode == "air" ? "Spin" : "Jump",style);
                GUI.Box(stall,st.mode == "air" ? "Grab" : "Stall",style);
                if (st.mode == "air") GUI.Box(flip,"Front | Back",style);
                if (st.inTube && !st.tubeOpen) GUI.Box(new Rect(action.x,pause.yMax+6,action.width,pause.height),"Carve a full loop",style);
                else if (st.leapItem >= 0) GUI.Box(new Rect(action.x,pause.yMax+6,action.width,pause.height),"Shark! Duck",style);
                else if (feedback.Caption.Length > 0)
                {
                    style.fontSize = Mathf.RoundToInt(12*scale);
                    bool wrap = style.wordWrap;
                    style.wordWrap = true;
                    GUI.Box(new Rect(action.center.x-146*scale,pause.yMax+4,292*scale,40*scale),feedback.Caption,style);
                    style.wordWrap = wrap;
                }
            }
            style.fontSize = size;
            style.alignment = alignment;
        }
    }
}
