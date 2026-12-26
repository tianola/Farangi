using System.Collections;
using StorybookFarm.Native;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>-gorgeDesk [seconds]: stands on the floor of the hall in the built game, turns the desk, and says whether any piece of sound came late.</summary>
    internal sealed class HallCheck : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Join() { if (GorgeClient.Has("-gorgeDesk")) new GameObject("Hall check").AddComponent<HallCheck>(); }

        private IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(3f); var client = FindAnyObjectByType<GorgeClient>(); var hall = FindAnyObjectByType<HallDesk>(); var wrong = 0;
            void Check(bool ok, string what) { if (!ok) wrong++; Debug.Log($"[Gorge] {(ok ? "ok" : "WRONG")}: {what}"); }
            var game = client.Link.Game; var me = game.Find(client.Link.Me); var home = me.body.At; Check(!hall.Open, "the desk is off at the farm"); var began = Time.realtimeSinceStartup;
            me.body.At = game.Place.Spot("desk").At; while (!hall.Open && Time.realtimeSinceStartup - began < 30f) yield return null; Check(hall.Open, $"it is on after {Time.realtimeSinceStartup - began:0.00} s, Rust: {hall.Rust}"); if (!hall.Open) { Application.Quit(1); yield break; }
            var long_ = float.TryParse(GorgeClient.Arg("-gorgeDesk"), out var said) ? said : 40f; var slow = 0f; var pictures = 0; var off = 0f;
            for (var t = 0f; t < long_; t += Time.unscaledDeltaTime)
            {
                me.body.At = game.Place.Spot("desk").At; hall.Tone = Mathf.Sin(t * .7f); hall.Delay = .02f + .018f * Mathf.Sin(t * 1.3f); hall.Left = 8f + 6f * Mathf.Sin(t * .4f); hall.Right = 8f; slow = Mathf.Max(slow, Time.unscaledDeltaTime); pictures++;
                if (t > 2f) off = Mathf.Max(off, Mathf.Abs((float)(hall.Voice.At / (double)AudioSettings.outputSampleRate - game.Now))); yield return null;
            }
            if (client.Paused) { Debug.Log("[Gorge] somebody paused the game, so this run says nothing"); Application.Quit(2); yield break; }
            var c = hall.Voice.Counted(); Check(c.Blocks > 0 && c.Loudest > .3f && c.Loudest <= 1f, $"it is heard: {c.Blocks} pieces of {c.Frames} frames, the loudest {c.Loudest:0.00}");
            Check(c.Late == 0, $"none came late: {c.Late} late, mean {c.Mean:0.000} ms, worst {c.Worst:0.000} ms of {c.Limit:0.0}, longest wait between two {c.Wait:0.0} ms");
            Check(off < .3f, $"it stays with the clock of the farm, at most {off:0.000} s away"); Debug.Log($"[Gorge] {pictures / long_:0} pictures a second, the slowest {slow * 1000f:0} ms");
            Check(hall.Recordings == SoundDesk.Loops, $"our own recordings play: {hall.Recordings} of {SoundDesk.Loops}");
            var others = 0; foreach (var s in FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude)) if (s.isPlaying && s.gameObject != hall.gameObject && s.clip != null && s.volume > 0f && s.spatialBlend < .5f) { if (s.clip.name.StartsWith("layer ") || s.clip.name.Length > 2 && char.IsDigit(s.clip.name[0]) && s.clip.name[1] == '_') others++; Debug.Log($"[Gorge] also heard everywhere: {s.clip.name} at {s.volume:0.00}"); }
            Check(others == 0, "the layers are heard once");
            Check(c.Jumps <= 1, $"the music ran through without a jump: {c.Jumps} with the one at its start");
            client.Pause(); yield return new WaitForSecondsRealtime(3f); var held = hall.Voice.Counted(); Check(client.Paused && held.Jumps == c.Jumps, $"a pause of 3 s does not make it jump: {held.Jumps - c.Jumps} jumps, {held.Blocks - c.Blocks} pieces asked for meanwhile");
            client.Hud.Close(); yield return new WaitForSecondsRealtime(1f); var again = hall.Voice.Counted(); Check(!client.Paused && again.Jumps - held.Jumps <= 1, $"and it goes on after it, with {again.Jumps - held.Jumps} jumps");
            me.body.At = home; for (var end = Time.unscaledTime + 10f; hall.Open && Time.unscaledTime < end;) yield return null; Check(!hall.Open, "it is off when nobody is near"); hall.Tone = hall.Delay = hall.Left = hall.Right = 0f;
            Debug.Log($"[Gorge] the desk: {wrong} wrong"); Application.Quit(wrong == 0 ? 0 : 1);
        }
    }
}
