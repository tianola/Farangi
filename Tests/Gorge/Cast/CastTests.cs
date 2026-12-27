using System.Globalization;
using System.Numerics;
using System.Text;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests;

public class CastTests
{
    private static string Root()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Art", "Cast"))) d = d.Parent;
        return d!.FullName;
    }

    private static CastFig Gatherer()
    {
        using var f = File.OpenRead(Path.Combine(Root(), "Client", "Assets", "Gorge", "Cast", "Resources", "Cast", "gatherer.bytes"));
        return CastFig.Read(f);
    }

    private static CastPose Stand(CastRig rig, string act, float time = 2f, float walked = 0f, float speed = 0f)
    {
        var pose = new CastPose(rig);
        CastGatherer.Pose(pose, CastGatherer.Of(act, time, speed > .12f), walked, speed, .5f, time);
        return pose;
    }

    // Where every point of the skin ends up.
    private static (Vector3 low, Vector3 high) Outline(CastFig fig, CastPose pose)
    {
        var m = new float[fig.Rig.Count * 12];
        for (var i = 0; i < fig.Rig.Count; i++) pose.Matrix(i, m, i * 12);
        var low = new Vector3(9f); var high = new Vector3(-9f);
        foreach (var s in fig.Skins)
            for (var v = 0; v < s.Places.Length / 3; v++)
            {
                var p = new Vector3(s.Places[v * 3], s.Places[v * 3 + 1], s.Places[v * 3 + 2]); var q = Vector3.Zero;
                for (var k = 0; k < 4; k++)
                {
                    var w = s.Weights[v * 4 + k]; if (w <= 0f) continue; var at = s.Bones[v * 4 + k] * 12;
                    q += w * new Vector3(m[at] * p.X + m[at + 1] * p.Y + m[at + 2] * p.Z + m[at + 3], m[at + 4] * p.X + m[at + 5] * p.Y + m[at + 6] * p.Z + m[at + 7], m[at + 8] * p.X + m[at + 9] * p.Y + m[at + 10] * p.Z + m[at + 11]);
                }
                low = Vector3.Min(low, q); high = Vector3.Max(high, q);
            }
        return (low, high);
    }

    [Fact]
    public void Every_point_hangs_on_bones_that_exist()
    {
        var fig = Gatherer();
        var triangles = 0;
        foreach (var s in fig.Skins)
        {
            triangles += s.Triangles.Length / 3;
            for (var v = 0; v < s.Places.Length / 3; v++)
            {
                var sum = 0f;
                for (var k = 0; k < 4; k++) { sum += s.Weights[v * 4 + k]; Assert.True(s.Bones[v * 4 + k] < fig.Rig.Count); }
                Assert.InRange(sum, .99f, 1.01f);
            }
            foreach (var i in s.Triangles) Assert.InRange(i, 0, s.Places.Length / 3 - 1);
        }
        Assert.InRange(triangles, 4000, 12000);
        for (var i = 1; i < fig.Rig.Count; i++) Assert.InRange(fig.Rig.Parents[i], 0, i - 1);
    }

    [Fact]
    public void A_limb_reaches_what_it_can_and_keeps_its_length()
    {
        var rig = Gatherer().Rig; var pose = new CastPose(rig);
        var target = rig.Heads[rig["shoulderR"]] + new Vector3(.3f, -.5f, .5f);
        pose.Reach(rig["shoulderR"], rig["elbowR"], rig["wristR"], target, -Vector3.UnitZ);
        Assert.True(Vector3.Distance(pose.At[rig["wristR"]], target) < .01f);
        var rest = Vector3.Distance(rig.Heads[rig["shoulderR"]], rig.Heads[rig["elbowR"]]);
        Assert.InRange(Vector3.Distance(pose.At[rig["shoulderR"]], pose.At[rig["elbowR"]]), rest - .005f, rest + .005f);
    }

    [Theory]
    [InlineData(.9f, "ankleL")]
    [InlineData(.9f, "wristR")]
    [InlineData(3.2f, "ankleR")]
    [InlineData(3.2f, "wristL")]
    public void What_is_on_the_ground_does_not_slide(float speed, string limb)
    {
        var rig = Gatherer().Rig; var bit = limb switch { "ankleL" => 1, "wristL" => 2, "ankleR" => 4, _ => 8 };
        var pose = new CastPose(rig); var stance = CastGatherer.Of("come", 1f, true);
        var planted = new List<float>(); var worst = 0f; var landings = 0;
        for (var walked = 0f; walked < 8f; walked += .02f)
        {
            var down = (CastGatherer.Pose(pose, stance, walked, speed, .5f, 0f) & bit) != 0;
            if (down) planted.Add(pose.At[rig[limb]].Z + walked);
            else if (planted.Count > 0) { worst = MathF.Max(worst, planted.Max() - planted.Min()); planted.Clear(); landings++; }
        }
        Assert.True(landings >= 3);
        Assert.True(worst < .02f, $"slid {worst:0.000} m");
    }

    [Theory]
    [InlineData("come")]
    [InlineData("listen")]
    [InlineData("wind")]
    [InlineData("tug")]
    [InlineData("open")]
    [InlineData("miss")]
    [InlineData("hurt")]
    public void No_move_goes_through_the_floor(string act)
    {
        var fig = Gatherer();
        for (var t = 0f; t < 5f; t += .25f) { var low = Outline(fig, Stand(fig.Rig, act, t)).low.Y; Assert.True(low > -.12f, $"{act} at {t}: {low:0.00}"); }
    }

    [Fact]
    public void The_warning_shows_in_the_outline_before_the_arm_comes()
    {
        var fig = Gatherer();
        var work = Outline(fig, Stand(fig.Rig, "come", .01f)); var warn = Outline(fig, Stand(fig.Rig, "wind", .25f));
        Assert.True(warn.high.Y > work.high.Y + .5f, $"taller: {work.high.Y:0.00} to {warn.high.Y:0.00}");
        Assert.True(warn.high.X - warn.low.X > (work.high.X - work.low.X) * 1.6f, "wider");
    }

    [Fact]
    public void Open_takes_the_shutters_off_the_heart()
    {
        var rig = Gatherer().Rig; var shut = Stand(rig, "come"); var open = Stand(rig, "open", 1f);
        Assert.True(open.Size[rig["heart"]] > shut.Size[rig["heart"]] * 1.2f);
        Assert.True(Quaternion.Dot(open.Local[rig["ribL"]], Quaternion.Identity) < .7f);
    }

    [Fact]
    public void The_same_input_gives_the_same_body()
    {
        var rig = Gatherer().Rig; var a = Stand(rig, "come", 1.3f, 2.7f, 3f); var b = Stand(rig, "come", 1.3f, 2.7f, 3f);
        for (var i = 0; i < rig.Count; i++) { Assert.Equal(a.At[i], b.At[i]); Assert.Equal(a.Turn[i], b.Turn[i]); }
    }

    // Writes the matrices for Art/Cast/look.py when CAST_POSES names a file. Otherwise it does nothing.
    [Fact]
    public void Poses_for_a_sheet()
    {
        var path = Environment.GetEnvironmentVariable("CAST_POSES");
        if (string.IsNullOrEmpty(path)) return;
        var rig = Gatherer().Rig; var json = new StringBuilder("["); var m = new float[rig.Count * 12];
        void Add(string name, CastPose pose, int yaw, bool black = false)
        {
            for (var i = 0; i < rig.Count; i++) pose.Matrix(i, m, i * 12);
            json.Append($"{{\"name\":\"{name}\",\"yaw\":{yaw},\"black\":{(black ? "true" : "false")},\"bones\":[{string.Join(",", m.Select(v => v.ToString("R", CultureInfo.InvariantCulture)))}]}},");
        }
        foreach (var (act, time) in new[] { ("come", .9f), ("listen", 1f), ("wind", .25f), ("tug", 1f), ("open", 1f), ("miss", 1f) })
        {
            Add(act, Stand(rig, act, time), 135);
            Add(act, Stand(rig, act, time), act == "wind" ? 180 : 90, black: true);
        }
        for (var k = 0; k < 4; k++) Add("walk " + k, Stand(rig, "come", 1f, k * CastGatherer.Walk / 4f, 1f), 90);
        for (var k = 0; k < 4; k++) Add("run " + k, Stand(rig, "come", 1f, k * CastGatherer.Run / 4f, 3.3f), 90);
        json[^1] = ']';
        File.WriteAllText(path, json.ToString());
    }

    [Fact]
    public void TheThreadDragsItsChestForward()
    {
        var fig = Gatherer(); var chest = fig.Rig["chest"];
        float Chest(float drawn) { var pose = new CastPose(fig.Rig); CastGatherer.Pose(pose, CastGatherer.Tugged(drawn, 0f, 0f), 0f, 0f, .5f, 0f); return pose.At[chest].Z; }
        Assert.True(Chest(1f) > Chest(0f) + .1f, $"{Chest(0f)} {Chest(1f)}");
    }

    [Fact]
    public void WhenTheThingIsOutItFoldsOverAnEmptyChest()
    {
        var fig = Gatherer(); var heart = fig.Rig["heart"];
        CastPose At(float time) { var pose = new CastPose(fig.Rig); CastGatherer.Pose(pose, CastGatherer.Lost(time), 0f, 0f, .5f, 0f); return pose; }
        var flung = At(0f); var folded = At(1.2f);
        Assert.True(folded.Size[heart] < flung.Size[heart] - .1f);
        Assert.True(folded.At[fig.Rig["head"]].Y < flung.At[fig.Rig["head"]].Y - .2f);
        var (low, _) = Outline(fig, folded); Assert.True(low.Y > -.08f, $"under the ground at {low.Y}");
    }

    [Fact]
    public void BlowsRockItBack()
    {
        var calm = CastGatherer.Of("come", 2f, false); var rocked = CastGatherer.Reeling(calm, 1f, 0f);
        Assert.True(rocked.Lean < calm.Lean - 20f && rocked.Hips.Z < calm.Hips.Z - .15f);
        Assert.Equal(calm.Lean, CastGatherer.Reeling(calm, 0f, 3f).Lean);
    }
}
