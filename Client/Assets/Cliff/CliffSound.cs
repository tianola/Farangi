using UnityEngine;

namespace StorybookFarm.Cliff
{
    public sealed class CliffSound
    {
        private readonly AudioSource one, air, engine, siren, ring; private readonly AudioClip coin, ui, quest, hit, step;
        private static AudioClip Load(string name) => Resources.Load<AudioClip>("Audio/" + name);

        public CliffSound(Transform ears, Transform truck, Transform patrol, Transform root)
        {
            AudioSource Make(string name, Transform parent, AudioClip clip, float volume, bool space)
            {
                var made = new GameObject(name).AddComponent<AudioSource>(); made.transform.SetParent(parent, false); made.clip = clip; made.volume = volume; made.loop = clip != null; made.playOnAwake = false;
                made.spatialBlend = space ? 1f : 0f; made.minDistance = 6f; made.maxDistance = 90f; made.rolloffMode = AudioRolloffMode.Linear; made.dopplerLevel = 0f; return made;
            }
            coin = Load("coin"); ui = Load("ui"); quest = Load("quest"); hit = Load("hit"); step = Load("step");
            one = Make("Sounds", ears, null, .8f, false); air = Make("Air", ears, Load("ambience"), .35f, false); air.Play();
            engine = Make("Engine", truck, Tone("Engine", 1f, t => { var p = t * 42f % 1f; return (p < .5f ? p * 4f - 1f : 3f - p * 4f) * .5f + Mathf.Sin(t * 84f * Mathf.PI * 2f) * .25f + Mathf.Sin(t * 21f * Mathf.PI * 2f) * .25f; }), 0f, false); engine.Play();
            siren = Make("Siren", patrol, Tone("Siren", 2f, t => Mathf.Sin(Mathf.PI * 2f * (t < 1f ? 520f : 390f) * t) * .4f), .45f, true);
            ring = Make("Ring", root, Tone("Ring", 3f, t => t < 1.2f ? (Mathf.Sin(t * 440f * Mathf.PI * 2f) + Mathf.Sin(t * 554f * Mathf.PI * 2f)) * .22f * (Mathf.Sin(t * 22f * Mathf.PI * 2f) > 0f ? 1f : .25f) : 0f), .8f, true); ring.maxDistance = 140f;
        }

        private static AudioClip Tone(string name, float seconds, System.Func<float, float> wave)
        {
            const int rate = 22050; var data = new float[(int)(seconds * rate)]; for (var i = 0; i < data.Length; i++) data[i] = wave(i / (float)rate);
            var clip = AudioClip.Create(name, data.Length, 1, rate, false); clip.SetData(data, 0); return clip;
        }

        private void Play(AudioClip clip, float volume = 1f) { if (clip != null) one.PlayOneShot(clip, volume); }
        public void Coin() => Play(coin); public void Ui() => Play(ui); public void Quest() => Play(quest); public void Hit(float force) => Play(hit, Mathf.Clamp01(force / 10f)); public void Step() => Play(step, .5f);

        public void Tick(bool driving, float speed, float throttle, bool chased, Vector3? phone, float depth)
        {
            engine.volume = Mathf.MoveTowards(engine.volume, driving ? .16f + Mathf.Abs(throttle) * .1f : 0f, Time.deltaTime); engine.pitch = .8f + Mathf.Abs(speed) / 11f;
            one.pitch = 1f - depth * .35f; air.pitch = 1f - depth * .5f; air.volume = .3f + depth * .35f;
            if (chased != siren.isPlaying) { if (chased) siren.Play(); else siren.Stop(); }
            if (phone.HasValue) { ring.transform.position = phone.Value + Vector3.up * 1.7f; if (!ring.isPlaying) ring.Play(); } else if (ring.isPlaying) ring.Stop();
        }
    }
}
