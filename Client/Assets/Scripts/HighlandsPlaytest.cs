using System;
using System.IO;
using StorybookFarm.Protocol;
using UnityEngine;

namespace StorybookFarm.Client
{
    public sealed class HighlandsPlaytest
    {
        [Serializable] private sealed class Result
        {
            public bool passed, warningSeen, biteSeen, escaped;
            public string stage = "join", error = "";
            public int healthBefore, healthAfter, visibilitySamples, obstructedHeadSamples;
            public float seconds, warningLeadSeconds, minimumCameraDistance = float.MaxValue;
            public long warningDueUnixMs, biteAtUnixMs;
        }

        private readonly FarmSession session;
        private readonly FarmGame game;
        private readonly string directory;
        private readonly Result result = new Result();
        private float elapsed, stageTime, nextVisibility;
        private long initialHurtAt;
        private bool done;

        private HighlandsPlaytest(FarmSession session, FarmGame game, string directory)
        {
            this.session = session;
            this.game = game;
            this.directory = directory;
            Directory.CreateDirectory(directory);
            game.PlaytestAxes = Vector2.zero;
        }

        public static HighlandsPlaytest Create(FarmSession session, FarmGame game)
        {
            var args = Environment.GetCommandLineArgs();
            var at = Array.IndexOf(args, "-highlandsPlaytest");
            if (at < 0) return null;
            var path = at + 1 < args.Length && !args[at + 1].StartsWith("-")
                ? args[at + 1] : Path.Combine(Directory.GetCurrentDirectory(), "highlands-playtest");
            return new HighlandsPlaytest(session, game, path);
        }

        public void Tick(float dt)
        {
            if (done) return;
            elapsed += dt;
            stageTime += dt;
            if (elapsed > 150) { Finish(false, "Highlands route timed out."); return; }
            var player = session.Store.LocalPlayer;
            if (!session.Connected || player == null) return;
            EnemySnapshot wolf = null;
            foreach (var enemy in session.Store.Current.enemies ?? Array.Empty<EnemySnapshot>())
                if (enemy.id == 5) { wolf = enemy; break; }
            if (wolf == null || !wolf.alive) { Finish(false, "Live Highland wolf missing."); return; }
            if (player.z < -185 && elapsed >= nextVisibility)
            {
                nextVisibility = elapsed + .2f;
                SampleVisibility();
            }
            switch (result.stage)
            {
                case "join":
                    result.healthBefore = player.health;
                    initialHurtAt = player.hurtAtUnixMs;
                    Stage("travel");
                    break;
                case "travel":
                    if (Walk(new Vector2(-8, -200), player))
                    {
                        Capture("1-arrival");
                        Stage("approach");
                    }
                    break;
                case "approach":
                    Walk(new Vector2(wolf.x, wolf.z), player);
                    if (wolf.target == player.name && wolf.attackAtUnixMs > 0)
                    {
                        game.PlaytestAxes = Vector2.zero;
                        result.warningSeen = true;
                        result.warningDueUnixMs = wolf.attackAtUnixMs;
                        result.warningLeadSeconds = (wolf.attackAtUnixMs -
                            session.Clock.UnixMs(Time.realtimeSinceStartupAsDouble)) / 1000f;
                        Capture("2-warning");
                        Stage("wait-bite");
                    }
                    break;
                case "wait-bite":
                    game.PlaytestAxes = Vector2.zero;
                    if (player.hurtAtUnixMs > initialHurtAt)
                    {
                        result.biteSeen = player.hurtBy == wolf.name && player.health < result.healthBefore;
                        result.healthAfter = player.health;
                        result.biteAtUnixMs = player.hurtAtUnixMs;
                        Capture("3-bite");
                        Stage("escape");
                    }
                    else if (stageTime > 12) Finish(false, "Observed warning did not lead to a bite.");
                    break;
                case "escape":
                    if (Walk(new Vector2(-8, -180), player)) Stage("wait-return");
                    break;
                case "wait-return":
                    game.PlaytestAxes = Vector2.zero;
                    if (wolf.target != player.name && wolf.attackAtUnixMs == 0)
                    {
                        result.escaped = true;
                        Capture("4-escaped");
                        Finish(result.warningSeen && result.biteSeen && result.warningLeadSeconds > 0 &&
                            result.biteAtUnixMs >= result.warningDueUnixMs,
                            "Warning must precede authoritative bite and escape must end targeting.");
                    }
                    break;
            }
        }

        private bool Walk(Vector2 target, PlayerSnapshot player)
        {
            var delta = target - new Vector2(player.x, player.z);
            game.PlaytestAxes = delta.magnitude < .7f ? Vector2.zero : delta.normalized;
            return delta.magnitude < .7f;
        }

        private void SampleVisibility()
        {
            var camera = Camera.main;
            if (camera == null) return;
            var head = new Vector3(game.Position.x, 1.1f, game.Position.y);
            result.visibilitySamples++;
            result.minimumCameraDistance = Mathf.Min(result.minimumCameraDistance,
                Vector3.Distance(camera.transform.position, head));
            var previous = Physics.queriesHitBackfaces;
            try
            {
                Physics.queriesHitBackfaces = true;
                if (Physics.Linecast(camera.transform.position, head, out var hit, 1 << CameraObstacles.Layer,
                    QueryTriggerInteraction.Ignore))
                {
                    result.obstructedHeadSamples++;
                    if (result.obstructedHeadSamples <= 5)
                        Debug.Log("[StorybookFarm.HighlandsPlaytest.Obstruction] " + hit.collider.name +
                            " player=" + game.Position + " eye=" + camera.transform.position);
                }
            }
            finally { Physics.queriesHitBackfaces = previous; }
        }

        private void Stage(string stage)
        {
            result.stage = stage;
            stageTime = 0;
            Debug.Log("[StorybookFarm.HighlandsPlaytest.Stage] " + stage + " seconds=" + elapsed.ToString("0.0"));
        }

        private void Capture(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(directory, name + ".png"));

        private void Finish(bool passed, string error)
        {
            done = true;
            game.PlaytestAxes = Vector2.zero;
            result.passed = passed;
            result.error = passed ? "" : error;
            result.seconds = elapsed;
            File.WriteAllText(Path.Combine(directory, "result.json"), JsonUtility.ToJson(result, true));
            Debug.Log("[StorybookFarm.HighlandsPlaytest] " + (passed ? "PASS" : "FAIL") + " " + result.error);
        }
    }
}
