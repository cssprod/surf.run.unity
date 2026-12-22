using SurfRun.Game;
using UnityEngine;

namespace SurfRun.View
{
    internal sealed class CoveAudio
    {
        readonly AudioSource sea, effects;
        readonly AudioClip[] clips;
        int nextPickup;
        public bool Enabled { get; private set; } = true;
        public bool Haptics { get; set; }

        public CoveAudio(GameObject host)
        {
            sea = host.AddComponent<AudioSource>();
            effects = host.AddComponent<AudioSource>();
            sea.playOnAwake = effects.playOnAwake = false;
            clips = new AudioClip[System.Enum.GetValues(typeof(RideCue)).Length];
            for (int i=0; i<clips.Length; i++)
            {
                var samples = SurfSound.Render((RideCue)i);
                clips[i] = AudioClip.Create(((RideCue)i).ToString(), samples.Length, 1, SurfSound.Rate, false);
                clips[i].SetData(samples,0);
            }
            sea.clip = clips[0];
            sea.loop = true;
        }

        public void Toggle()
        {
            Enabled = !Enabled;
            if (!Enabled) Stop();
        }

        public void Stop()
        {
            sea.Stop();
            effects.Stop();
            nextPickup = 0;
        }

        public void Step(RideFeedback feedback, int tick, bool ended)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Haptics && feedback.Pulse) Handheld.Vibrate();
#endif
            if (!Enabled) return;
            if (ended) sea.Stop();
            else
            {
                sea.volume = .17f + .18f*(float)feedback.Speed + .28f*(float)feedback.Spray;
                sea.pitch = .88f + .28f*(float)feedback.Speed;
                if (!sea.isPlaying) sea.Play();
            }
            var cue = feedback.Cue;
            if (cue == RideCue.None) return;
            if (cue == RideCue.Pickup)
            {
                if (tick < nextPickup) return;
                nextPickup = tick + 4;
            }
            effects.PlayOneShot(clips[(int)cue],cue == RideCue.Pickup ? .35f : .75f);
        }

        public void Dispose()
        {
            Stop();
            foreach (var clip in clips) Object.Destroy(clip);
        }
    }
}
