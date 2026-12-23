using System;
using System.IO;
using StorybookFarm.Protocol;
using UnityEngine;

namespace StorybookFarm.Client
{
    // Rendering fixture: synthetic snapshots exercise the shipping views without changing a save.
    // Two scenes, each captured idle and then once per attack style the beast rotates through:
    // the regular beasts (wolf, boar, golem and the ram, toad and brute archetypes) and the nine
    // region bosses. The attack styles mirror Server/Combat.cs so each beast is drawn with the
    // telegraph it announces in play. The player quits itself after the last capture.
    public sealed class CombatReview
    {
        private const float SceneSeconds = 12f;
        private const float StageSeconds = 3f;
        private const int Stages = 4;
        private static readonly string[] Regular = { "wolf", "boar", "golem", "ram", "toad", "brute" };
        private static readonly string[] Bosses =
            { "warden", "stag", "matriarch", "crab", "briar", "frostmane", "wyrm", "mire", "tyrant" };

        private readonly GameplayView view;
        private readonly Camera camera;
        private readonly string directory;
        private readonly EnemySnapshot[] beasts;
        private readonly FarmSnapshot snapshot;
        private float time;
        private int captured = -1;
        public Vector2 Focus => new Vector2(0, 60);

        private CombatReview(GameplayView view, Camera camera, string directory)
        {
            this.view = view; this.camera = camera; this.directory = directory;
            Directory.CreateDirectory(directory);
            beasts = new EnemySnapshot[Regular.Length + Bosses.Length];
            for (var i = 0; i < beasts.Length; i++)
            {
                var boss = i >= Regular.Length;
                beasts[i] = new EnemySnapshot
                {
                    id = i, kind = boss ? Bosses[i - Regular.Length] : Regular[i], alive = true, boss = boss,
                    health = boss ? 400 : 60, maxHealth = boss ? 400 : 60, state = "idle", attackKind = ""
                };
            }
            snapshot = new FarmSnapshot { enemies = beasts };
        }

        public static CombatReview Create(GameplayView view, Camera camera)
        {
            var args = Environment.GetCommandLineArgs();
            var at = Array.IndexOf(args, "-combatReview");
            if (at < 0) return null;
            var directory = at + 1 < args.Length && !args[at + 1].StartsWith("-")
                ? args[at + 1] : Path.Combine(Directory.GetCurrentDirectory(), "combat-review");
            return new CombatReview(view, camera, directory);
        }

        // The attack a beast announces on the nth telegraph stage (Server/Combat.cs Styles).
        private static string Style(string kind, int rotation)
        {
            string[] styles;
            switch (kind)
            {
                case "ram": styles = new[] { "charge" }; break;
                case "toad": styles = new[] { "volley" }; break;
                case "brute": styles = new[] { "slam" }; break;
                case "warden": styles = new[] { "bite", "slam", "charge" }; break;
                case "stag": styles = new[] { "charge", "slam" }; break;
                case "matriarch": styles = new[] { "slam", "volley" }; break;
                case "crab": styles = new[] { "bite", "slam" }; break;
                case "briar": styles = new[] { "volley", "bite" }; break;
                case "frostmane": styles = new[] { "bite", "charge" }; break;
                case "wyrm": styles = new[] { "charge", "volley" }; break;
                case "mire": styles = new[] { "volley", "slam" }; break;
                case "tyrant": styles = new[] { "charge", "volley", "slam" }; break;
                default: styles = new[] { "bite" }; break;
            }
            return styles[rotation % styles.Length];
        }

        public void Tick(float dt)
        {
            time += dt;
            var scene = (int)(time / SceneSeconds);
            if (scene > 1)
            {
                if (time > 2 * SceneSeconds + 1f) Application.Quit();
                return;
            }
            var local = time - scene * SceneSeconds;
            var stage = Mathf.Min(Stages - 1, (int)(local / StageSeconds));
            var first = scene == 0 ? 0 : Regular.Length;
            var count = scene == 0 ? Regular.Length : Bosses.Length;
            var perRow = scene == 0 ? count : 5;
            var spacing = scene == 0 ? 3.6f : 6.5f;
            for (var i = 0; i < beasts.Length; i++) beasts[i].alive = i >= first && i < first + count;
            for (var n = 0; n < count; n++)
            {
                var b = beasts[first + n];
                var row = n / perRow;
                var inRow = scene == 0 ? count : (row == 0 ? perRow : count - perRow);
                b.x = (n % perRow - (inRow - 1) * .5f) * spacing;
                b.z = 60 + row * 9f;
                b.state = stage == 0 ? "idle" : "chasing";
                if (stage == 0) { b.attackAtUnixMs = 0; b.attackKind = ""; continue; }
                var style = Style(b.kind, stage - 1);
                b.attackAtUnixMs = 10000;
                b.attackKind = style;
                b.attackRadius = style == "slam" ? 3.2f : style == "volley" ? 1.6f : style == "charge" ? .7f : 1.7f;
                b.attackLength = style == "charge" ? 7f : 0f;
                // Charges run along the row (towards +x) so the lane is side-on to the camera;
                // volleys land a few metres in front of the beast.
                b.aimX = style == "charge" ? b.x + 7f : b.x;
                b.aimZ = style == "volley" ? b.z - 3.5f : b.z;
            }
            view.Apply(snapshot, null);
            view.Tick(dt, Focus, false, null);
            var aim = scene == 0 ? new Vector3(0, 1.3f, 60) : new Vector3(0, 1.8f, 64.5f);
            var back = scene == 0 ? new Vector3(4, 7, -19) : new Vector3(6, 15, -27);
            camera.transform.position = aim + back;
            camera.transform.rotation = Quaternion.LookRotation(aim - camera.transform.position);
            camera.fieldOfView = 40;
            var index = scene * Stages + stage;
            if (captured < index && local - stage * StageSeconds > 2f)
            {
                captured = index;
                var name = (scene == 0 ? "regular-" : "bosses-") + stage + "-" + (stage == 0 ? "idle" : "telegraph") + ".png";
                var path = Path.Combine(directory, name);
                ScreenCapture.CaptureScreenshot(path);
                Debug.Log("[StorybookFarm.CombatReview] synthetic snapshot capture " + path);
            }
        }
    }
}
