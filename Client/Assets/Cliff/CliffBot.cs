using System;
using System.IO;
using UnityEngine;

namespace StorybookFarm.Cliff
{
    // Plays the day through the same input as a person, to prove it can be finished.
    // Start with: -cliffAuto rush|two|box|caught|broke|cable -cliffShots <folder> -cliffSpeed 4
    public sealed class CliffBot
    {
        public float Speed { get; private set; } = 4f;
        private readonly CliffGame game; private readonly string plan, folder; private float next, still, dodge, pressed, begun, quit = -1f; private Vector3 last; private int shot, cable; private bool offeredNow, foot;

        public static CliffBot FromCommandLine(CliffGame game)
        {
            string Value(string name) { var all = Environment.GetCommandLineArgs(); var i = Array.IndexOf(all, name); return i >= 0 && i + 1 < all.Length ? all[i + 1] : null; }
            var plan = Value("-cliffAuto"); return plan == null ? null : new CliffBot(game, plan, Value("-cliffShots"), Value("-cliffSpeed"));
        }

        private CliffBot(CliffGame game, string plan, string folder, string speed)
        {
            this.game = game; this.plan = plan; this.folder = folder; if (speed != null) Speed = float.Parse(speed, System.Globalization.CultureInfo.InvariantCulture); if (folder != null) Directory.CreateDirectory(folder);
            game.Happened += what => { Log(what); Shoot(what); if (quit < 0f && (what == "day 2" && plan != "box" && plan != "two" || what == "day 3" || what == "door")) quit = Time.unscaledTime + 3f; }; begun = Time.time;
        }

        private void Log(string what) => Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", "[Cliff] " + (Time.time - begun).ToString("0") + "s day " + game.Day.Number + " " + game.Day.Hour.ToString("0.0") + "h cash " + game.Day.Cash + " left " + game.Day.Left + " | " + what);
        private void Shoot(string what) { if (folder != null) ScreenCapture.CaptureScreenshot(Path.Combine(folder, plan + "-" + (shot++).ToString("000") + "-" + what.Replace(' ', '_') + ".png")); }

        public CliffInput Read()
        {
            var give = new CliffInput(); if (quit > 0f && Time.unscaledTime > quit) { Log("finished, " + (Time.frameCount / Time.unscaledTime).ToString("0") + " frames a second"); quit = float.MaxValue; Application.Quit(); }
            if (quit < 0f && plan == "cable" && cable >= 4 && !game.Riding && pressed < -9f) quit = Time.unscaledTime;
            if (Time.time - begun > 1500f) { Log("GAVE UP at " + game.Player.Place + " goal " + game.Next.Text); Application.Quit(2); }
            if (Time.time > next) { next = Time.time + 14f; Shoot("t"); }
            pressed -= Time.deltaTime; if (game.Hud.Open) { if (pressed > 0f) return give; pressed = 2.5f; give.Use = true; give.Choice = (plan == "box" || plan == "caught") && game.Day.Evening == Evening.Offered ? 2 : 1; return give; }
            if (game.Riding || !game.Next.At.HasValue) return give;
            var goal = game.Next.At.Value;
            if (plan == "cable" && game.Day.LetterRead && cable < 4) return Cable(give);
            if (plan == "broke" && game.Day.LetterRead) { goal = game.Day.Hour < CliffDay.EveningHour ? CliffWorld.WakePlace : CliffWorld.BedPlace; }
            if (plan == "box" && game.Day.Number == 2 && game.Day.LetterRead) goal = CliffWorld.Street(3, CliffWorld.LoneDoorZ, 0f) + Vector3.back * .8f;
            if (plan == "caught" && game.Patrol.State != Chase.Quiet) { give.Brake = true; return give; }
            var offer = game.Offered; var right = offer.Text != null && (offer.At - goal).magnitude < 3.2f && pressed <= 0f;
            if (right) { pressed = .5f; give.Use = true; return give; }
            return game.Player.Driving ? Drive(give, goal) : Foot(give, goal);
        }

        private static bool Farm(Vector3 p) => p.x > -14.2f && p.x < 11f && p.y > -3f && p.z > 51f && p.z < 95f;

        private CliffInput Cable(CliffInput give)
        {
            var level = CliffRoad.LevelOf(game.Player.Place.y); var cabin = game.World.Cabin.position; var stop = CliffWorld.CabinAt(level); var gate = CliffWorld.Street(level, CliffWorld.StationZ(level), 2.2f);
            if (game.Offered.Text != null && pressed <= 0f && (game.Offered.At - cabin).magnitude < 1f && (game.Player.Place - cabin).magnitude < 1f) { pressed = 1f; cable++; give.Use = true; return give; }
            return Walk(give, Farm(game.Player.Place) ? Way(game.Player.Place, gate) : game.Player.Place.x < -14.6f && Mathf.Abs(game.Player.Place.z - gate.z) > 1f ? gate : (cabin - stop).magnitude < 1f ? cabin : gate);
        }

        private static Vector3 Way(Vector3 from, Vector3 to)
        {
            if (Farm(from) == Farm(to)) return to;
            if (Farm(from)) return from.x > -8f || Mathf.Abs(from.z - 60f) > 1.6f ? new Vector3(-8.6f, 0f, 60f) : new Vector3(-15.6f, 0f, 60f);
            return Mathf.Abs(from.z - 60f) > 1.6f && from.x < -14.6f ? new Vector3(-15.2f, 0f, 60f) : new Vector3(-8.4f, 0f, 60f);
        }

        private CliffInput Foot(CliffInput give, Vector3 goal)
        {
            var here = game.Player.Place; var way = Mathf.Abs(CliffRoad.Nearest(goal, out _) - CliffRoad.Nearest(here, out _)); var truck = game.Truck.transform.position;
            var far = !Farm(goal) ? (Farm(here) ? (goal - here).magnitude > 60f || goal.y < -3f : way > 30f) : !Farm(here) && way > 40f; if ((goal - game.Truck.Bed).magnitude < 1f) far = false;
            if ((game.Next.Text.StartsWith("Βρες τον Ρουκ") || game.Next.Text.StartsWith("Πούλα")) && (truck - goal).magnitude > 11f) far = true;
            if (!far) return Walk(give, Way(here, goal));
            if (foot && pressed <= 0f && (truck - here).magnitude < 3.4f) { pressed = 1f; give.Car = true; return give; }
            foot = true; var door = truck - game.Truck.transform.right * 1.5f; if (Mathf.Abs(CliffRoad.At(CliffRoad.Nearest(door, out var side), 0f).y - truck.y) > 2f || side < -3.4f || side > 3.4f) door = truck + game.Truck.transform.right * 1.5f;
            return Walk(give, Way(here, door));
        }

        private CliffInput Walk(CliffInput give, Vector3 to)
        {
            var player = game.Player; var way = to - player.Place; way.y = 0f; var yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg; if (dodge > 0f) { dodge -= Time.deltaTime; yaw += 75f; }
            give.Look = new Vector2(Mathf.DeltaAngle(player.Yaw, yaw) * Mathf.Min(1f, Time.deltaTime * 9f), (player.Pitch - 12f) * Mathf.Min(1f, Time.deltaTime * 4f));
            if (way.magnitude > .45f) give.Move = new Vector2(0f, Mathf.Abs(Mathf.DeltaAngle(player.Yaw, yaw)) < 40f ? 1f : 0f); give.Run = way.magnitude > 3f;
            if (give.Move.y > 0f && (player.Place - last).magnitude < .4f * Time.deltaTime) still += Time.deltaTime; else still = Mathf.Max(0f, still - Time.deltaTime * 2f); last = player.Place;
            if (still > 1.5f) { Log("stuck on foot at " + player.Place + " going to " + to + " for " + game.Next.Text); still = 0f; dodge = 1f; }
            return give;
        }

        private CliffInput Drive(CliffInput give, Vector3 goal)
        {
            var truck = game.Truck; var at = CliffRoad.Nearest(Farm(goal) ? CliffRoad.At(CliffRoad.Street(0, 62f)) : goal, out _); var way = at - truck.Along; var course = Mathf.Sign(way);
            if (Mathf.Abs(way) < 3.5f)
            {
                give.Brake = true; if (Mathf.Abs(truck.Speed) < 1f && pressed <= 0f) { pressed = 1f; give.Car = !game.Next.Text.StartsWith("Ξέφυγε"); foot = false; } return give;
            }
            if (truck.Facing != course && Mathf.Abs(way) > 7f && Mathf.Abs(truck.Speed) < 3.5f && pressed <= 0f) { pressed = 1f; give.Turn = true; return give; }
            if (truck.Facing != course) { give.Move = new Vector2(0f, Mathf.Abs(way) > 7f ? 0f : truck.Speed > -2.5f ? -.6f : 0f); give.Brake = Mathf.Abs(way) > 7f; return give; }
            var look = truck.Along + course * (5f + Mathf.Abs(truck.Speed) * .45f); var hide = game.BoxLoaded ? CliffRoad.Tunnel(look) : 0f; var side = hide < 0f ? hide : .3f * course; if (hide == 0f) side = .4f;
            var local = truck.transform.InverseTransformPoint(CliffRoad.At(Mathf.Clamp(look, 1f, CliffRoad.Length - 1f), side)); give.Move.x = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg / 22f, -1f, 1f);
            var bend = Vector3.Angle(CliffRoad.Forward(truck.Along), CliffRoad.Forward(Mathf.Clamp(truck.Along + course * 15f, 1f, CliffRoad.Length - 1f))); var want = Mathf.Min(bend > 12f ? 8.5f : 15.5f, Mathf.Sqrt(2f * 5f * Mathf.Max(0f, Mathf.Abs(way) - 2.5f)) + .8f);
            give.Move.y = truck.Speed < want ? 1f : truck.Speed > want + 1f ? -1f : 0f;
            if (Mathf.Abs(truck.Speed) < .4f) still += Time.deltaTime; else still = 0f; if (still > 4f) { Log("stuck driving at " + truck.Along + " side " + truck.Side); still = 0f; }
            return give;
        }
    }
}
