using System;
using System.IO;
using StorybookFarm.Protocol;
using UnityEngine;

namespace StorybookFarm.Client
{
    // Opt-in real-client scenario. Commands and movement still travel through FarmSession.
    public sealed class FarmPlaytest
    {
        [Serializable] private sealed class Result
        {
            public bool passed;
            public string stage;
            public string error;
            public int seedsBefore, seedsAfter, coinsBefore, coinsAfter, expectedSale;
            public int actions;
        }
        private readonly FarmSession session;
        private readonly FarmGame game;
        private readonly string directory;
        private readonly Result result = new Result { stage = "join", error = "" };
        private float elapsed;
        private bool pending, done;
        private PlotSnapshot plot;
        private string capture;
        private float captureDelay;

        private FarmPlaytest(FarmSession session, FarmGame game, string directory)
        {
            this.session = session; this.game = game; this.directory = directory;
            Directory.CreateDirectory(directory);
            game.PlaytestAxes = Vector2.zero;
            session.ActionResolved += Resolved;
        }

        public static FarmPlaytest Create(FarmSession session, FarmGame game)
        {
            var args = Environment.GetCommandLineArgs();
            var at = Array.IndexOf(args, "-farmPlaytest");
            if (at < 0) return null;
            var path = at + 1 < args.Length && !args[at + 1].StartsWith("-")
                ? args[at + 1] : Path.Combine(Directory.GetCurrentDirectory(), "farm-playtest");
            return new FarmPlaytest(session, game, path);
        }

        public void Tick(float dt)
        {
            if (capture != null)
            {
                captureDelay -= dt;
                if (captureDelay <= 0)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(directory, capture + ".png"));
                    capture = null;
                }
            }
            if (capture != null) return;
            if (done) return;
            elapsed += dt;
            if (elapsed > 90) { Finish(false, "Client scenario timed out."); return; }
            if (!session.Connected || pending) return;
            var farm = session.Store.Current;
            if (farm == null || session.Store.LocalPlayer == null) return;
            plot = null;
            if (farm.plots != null)
                foreach (var candidate in farm.plots)
                    if (candidate.id == 0) { plot = candidate; break; }
            if (plot == null) { Finish(false, "Starter bed missing."); return; }
            switch (result.stage)
            {
                case "join":
                    if (plot.stage != "empty") { Finish(false, "Scenario requires an empty starter bed."); return; }
                    result.seedsBefore = farm.seeds; result.coinsBefore = farm.coins;
                    result.stage = "approach";
                    break;
                case "approach":
                    if (Walk(new Vector2(plot.x, plot.z))) Queue("plant");
                    break;
                case "water": Queue("water"); break;
                case "grow": if (plot.stage == "ready") Queue("harvest"); break;
                case "market":
                    if (Walk(new Vector2(6, -3))) Queue("sell");
                    break;
            }
        }

        private bool Walk(Vector2 target)
        {
            var player = session.Store.LocalPlayer;
            var delta = target - new Vector2(player.x, player.z);
            game.PlaytestAxes = delta.magnitude < .35f ? Vector2.zero : delta.normalized;
            return delta.magnitude < .35f;
        }

        private void Queue(string action)
        {
            game.PlaytestAxes = Vector2.zero;
            var command = new FarmAction { commandId = Guid.NewGuid().ToString(), action = action, plotId = 0 };
            if (session.QueueCommand(command)) pending = true;
        }

        private void Resolved(FarmAction command, ActionReply reply, FarmSnapshot before)
        {
            if (!pending || done) return;
            pending = false;
            if (reply == null || !reply.ok) { Finish(false, reply?.message ?? "Missing action reply."); return; }
            result.actions++;
            capture = result.actions + "-" + command.action; captureDelay = .4f;
            var farm = reply.farm;
            switch (command.action)
            {
                case "plant":
                    result.seedsAfter = farm.seeds;
                    if (farm.seeds != result.seedsBefore - 1) { Finish(false, "Plant did not spend one seed."); return; }
                    result.stage = "water"; break;
                case "water": result.stage = "grow"; break;
                case "harvest":
                    result.expectedSale = farm.harvestValue;
                    if (farm.harvest <= 0) { Finish(false, "Harvest yielded no produce."); return; }
                    result.stage = "market"; break;
                case "sell":
                    result.coinsAfter = farm.coins;
                    Finish(farm.harvest == 0 && farm.coins == result.coinsBefore + result.expectedSale,
                        "Sale must empty produce and pay its quality-adjusted value.");
                    break;
            }
        }

        private void Finish(bool passed, string error)
        {
            var camera = Camera.main;
            var player = session.Store.LocalPlayer;
            if (camera != null && player != null)
            {
                var subject = new Vector3(player.x, 1.1f, player.z);
                var ray = new Ray(camera.transform.position, subject - camera.transform.position);
                Debug.Log("[StorybookFarm.FarmPlaytest.Camera] eye=" + camera.transform.position + " subject=" + subject);
                foreach (var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                    if (renderer.bounds.IntersectRay(ray, out var distance) && distance < Vector3.Distance(subject, ray.origin))
                        Debug.Log("[StorybookFarm.FarmPlaytest.Obstacle] " + renderer.name + " parent=" +
                            renderer.transform.parent?.name + " layer=" + renderer.gameObject.layer +
                            " collider=" + (renderer.GetComponent<MeshCollider>() != null));
            }
            done = true; pending = false; game.PlaytestAxes = Vector2.zero;
            result.passed = passed; result.error = passed ? "" : error;
            File.WriteAllText(Path.Combine(directory, "result.json"), JsonUtility.ToJson(result, true));
            Debug.Log("[StorybookFarm.FarmPlaytest] " + (passed ? "PASS" : "FAIL") + " " + result.stage + " " + result.error);
        }
    }
}
