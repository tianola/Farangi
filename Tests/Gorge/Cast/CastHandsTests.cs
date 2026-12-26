using System.Numerics;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests;

public class CastHandsTests
{
    private static CastFig Fig()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Art", "Cast"))) d = d.Parent;
        using var f = File.OpenRead(Path.Combine(d!.FullName, "Client", "Assets", "Gorge", "Cast", "Resources", "Cast", "hands.bytes"));
        return CastFig.Read(f);
    }

    private static CastPose Stand(CastRig rig, string act, float drawn = 0f, float walked = 0f, float speed = 0f)
    {
        var pose = new CastPose(rig);
        CastHands.Pose(pose, CastHands.Of(act, 2f, speed > .12f, drawn), walked, speed, .5f, 0f);
        return pose;
    }

    private static (float low, float high) Heights(CastFig fig, CastPose pose)
    {
        var m = new float[fig.Rig.Count * 12];
        for (var i = 0; i < fig.Rig.Count; i++) pose.Matrix(i, m, i * 12);
        float low = 9f, high = -9f;
        foreach (var s in fig.Skins)
            for (var v = 0; v < s.Places.Length / 3; v++)
            {
                var y = 0f;
                for (var k = 0; k < 4; k++)
                {
                    var at = s.Bones[v * 4 + k] * 12;
                    y += s.Weights[v * 4 + k] * (m[at + 4] * s.Places[v * 3] + m[at + 5] * s.Places[v * 3 + 1] + m[at + 6] * s.Places[v * 3 + 2] + m[at + 7]);
                }
                low = Math.Min(low, y); high = Math.Max(high, y);
            }
        return (low, high);
    }

    [Theory]
    [InlineData("come")]
    [InlineData("wind")]
    [InlineData("press")]
    [InlineData("flee")]
    [InlineData("hurt")]
    [InlineData("open")]
    [InlineData("miss")]
    [InlineData("tug")]
    public void Nothing_sinks_into_the_floor(string act)
    {
        var fig = Fig();
        var (low, high) = Heights(fig, Stand(fig.Rig, act, .5f));
        Assert.True(low > -.09f, $"{act}: under the ground at {low}");
        Assert.True(high < 2.2f, $"{act}: up to {high}");
    }

    [Fact]
    public void A_planted_hand_stays_where_it_was_put()
    {
        var rig = Fig().Rig; var wrist = rig["wrist0"];
        float At(float walked) => Stand(rig, "come", 0f, walked, 1.5f).At[wrist].Z + walked;
        Assert.Equal(At(.02f), At(.20f), 2);
    }

    [Fact]
    public void The_leading_hands_come_off_the_floor_before_a_blow()
    {
        var rig = Fig().Rig; var wrist = rig["wrist0"];
        Assert.True(Stand(rig, "wind").At[wrist].Y > Stand(rig, "come").At[wrist].Y + .4f);
    }

    [Fact]
    public void Held_by_the_wrist_the_fingers_give_up_one_at_a_time()
    {
        var rig = Fig().Rig;
        int Given(float drawn)
        {
            var pose = Stand(rig, "tug", drawn); var given = 0;
            for (var i = 0; i < CastHands.Legs; i++)
                foreach (var letter in "abcd")
                {
                    var bone = rig[letter.ToString() + i];
                    var angle = 2f * MathF.Acos(Math.Min(1f, MathF.Abs(pose.Local[bone].W))) * 180f / MathF.PI;
                    if (angle > 25f) given++;
                }
            return given;
        }
        Assert.Equal(0, Given(0f));
        Assert.InRange(Given(.45f), 6, 14);
        Assert.Equal(20, Given(1f));
    }

    [Fact]
    public void BlowsRockThemBack()
    {
        var rig = Fig().Rig; var core = rig["core"];
        var pose = new CastPose(rig); CastHands.Pose(pose, CastHands.Reeling(CastHands.Of("come", 2f, false), 1f, 0f), 0f, 0f, .5f, 0f);
        Assert.True(pose.At[core].Z < Stand(rig, "come").At[core].Z - .1f);
    }
}
