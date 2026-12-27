using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// -magicFilm &lt;folder&gt;: films two whistles toward the tailor's name, for judging by eye how the echo moves.
    /// Frames are kept in memory and written afterwards with their real durations, so writing does not slow what is filmed.
    /// </summary>
    public sealed class GorgeMagicFilm : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            var folder = GorgeClient.Arg("-magicFilm");
            var client = folder == null ? null : FindAnyObjectByType<GorgeClient>();
            if (client != null) client.gameObject.AddComponent<GorgeMagicFilm>().StartCoroutine(Film(client, folder));
        }

        private static IEnumerator Film(GorgeClient client, string folder)
        {
            yield return new WaitForSecondsRealtime(3f);
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; // a screen that is off would hold vsync to a few frames a second
            var game = client.Link.Game;
            var me = game.Find(client.Link.Me);
            var nail = game.Place.Spot("name.tailor").At;
            game.State.finds.Clear(); // so the nail is what answers
            var frames = new List<Texture2D>(); var times = new List<float>();

            void Stand(P3 at, float pitch)
            {
                me.body.At = at;
                client.Yaw = Mathf.Atan2(nail.x - at.x, nail.z - at.z) * Mathf.Rad2Deg + 22f; // the nail beside the body, not behind it
                client.Pitch = pitch;
            }

            IEnumerator Roll(float seconds)
            {
                var until = Time.unscaledTime + seconds;
                while (Time.unscaledTime < until)
                {
                    yield return new WaitForEndOfFrame();
                    if (frames.Count > 0 && Time.unscaledTime - times[times.Count - 1] < 1f / 31f) continue;
                    frames.Add(ScreenCapture.CaptureScreenshotAsTexture()); times.Add(Time.unscaledTime);
                }
            }

            IEnumerator Whistle()
            {
                InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Q));
                yield return Roll(.1f);
                InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            }

            Stand(new P3(18f, -6f, 3f), 10f);
            yield return new WaitForSecondsRealtime(8f); // the name of the level leaves the screen
            yield return Roll(1.5f);
            yield return Whistle();
            yield return Roll(5f);
            Stand(new P3(nail.x - 3.2f, nail.y, nail.z + .9f), 12f);
            yield return new WaitForSecondsRealtime(GorgeGame.WhistleEvery);
            times.Add(-1f); frames.Add(null); // a cut
            yield return Roll(1.5f);
            yield return Whistle();
            yield return Roll(5f);

            Directory.CreateDirectory(folder);
            var list = new StringBuilder();
            var written = 0;
            for (var i = 0; i < frames.Count; i++)
            {
                if (frames[i] == null) continue;
                var name = $"{written++:0000}.jpg";
                File.WriteAllBytes(Path.Combine(folder, name), frames[i].EncodeToJPG(94));
                var next = i + 1 < times.Count && times[i + 1] > 0f ? times[i + 1] - times[i] : 1f / 30f;
                list.Append("file '").Append(name).Append("'\nduration ").Append(next.ToString("0.0000", CultureInfo.InvariantCulture)).Append('\n');
                Destroy(frames[i]);
            }
            File.WriteAllText(Path.Combine(folder, "frames.txt"), list.ToString());
            Debug.Log($"[Magic] filmed {written} frames");
            Application.Quit();
        }
    }
}
