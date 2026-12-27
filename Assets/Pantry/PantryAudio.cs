using UnityEngine;

namespace MimicsDayOut
{
    // Short original plucks, knocks and pitch slides, synthesized once per room.
    public sealed class PantryAudio : MonoBehaviour
    {
        AudioSource music, effects;
        AudioClip tap, gulp, pop, coin, latch, whistle, clear, hop;

        void Awake()
        {
            effects = gameObject.AddComponent<AudioSource>();
            music = gameObject.AddComponent<AudioSource>();
            tap = Notes("Wood", .14f, -120, .4f, 220);
            gulp = Notes("Gulp", .12f, -170, .13f, 360, 540);
            pop = Notes("Spit", .17f, 540, .05f, 170);
            coin = Notes("Coin", .09f, 0, 0, 1047, 1568);
            latch = Notes("Latch", .12f, -60, .2f, 310, 175);
            whistle = Notes("Open", .18f, 20, 0, 659, 988);
            clear = Notes("Escape", .16f, 0, 0, 523, 659, 784, 1047, 1319);
            hop = Notes("Spring", .11f, 240, 0, 190);
            music.clip = Notes("Pantry pizzicato", .24f, 0, 0,
                131,392,523,0,659,523,392,0,147,440,587,0,698,659,587,0,
                110,330,440,523,659,0,523,0,98,294,392,494,587,494,392,0);
            music.loop = true;
            music.volume = .14f;
            music.Play();
        }

        static AudioClip Notes(string title, float length, float slide, float noise, params float[] hz)
        {
            const int rate = 44100;
            int n = Mathf.RoundToInt(length * rate);
            var data = new float[n * hz.Length];
            var random = new System.Random(18);
            for (int i = 0; i < data.Length; i++)
            {
                float f = hz[i / n];
                if (f == 0) continue;
                float t = (i % n) / (float)n;
                float phase = Mathf.PI * 2 * t * length * (f + .5f * slide * t);
                float envelope = Mathf.Min(1, t * 45) * Mathf.Exp(-5 * t) * (1 - t);
                data[i] = envelope * (.48f * Mathf.Sin(phase) + .16f * Mathf.Sin(phase * 2)
                    + noise * ((float)random.NextDouble() * 2 - 1));
            }
            var clip = AudioClip.Create(title, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void Play(AudioClip clip, float pitch = 1)
        {
            effects.pitch = pitch;
            effects.PlayOneShot(clip, .65f);
        }

        public void Coin() => Play(coin);
        public void Empty() => Play(tap, 1.4f);
        public void Jump() => Play(hop);
        public void Impact() => Play(tap, 1.8f);
        public void Land(int load) => Play(tap, 1.45f - load * .4f);
        public void Chomp(bool open) { Play(gulp); if (open) Invoke(nameof(Open), .23f); }
        void Open() => Play(whistle);
        public void Spit(bool close) { CancelInvoke(nameof(Open)); Play(pop); if (close) Play(latch); }
        public void Pause(bool paused)
        {
            if (paused) { music.Pause(); effects.Pause(); }
            else { music.UnPause(); effects.UnPause(); }
        }
        public void Win() { CancelInvoke(); music.Stop(); Play(clear); }

        void OnDestroy()
        {
            if (music) Destroy(music.clip);
            foreach (var clip in new[] {tap, gulp, pop, coin, latch, whistle, clear, hop}) Destroy(clip);
        }
    }
}
