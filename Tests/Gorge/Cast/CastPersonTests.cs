using System.Numerics;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests;

public class CastPersonTests
{
    private static CastFig Person(string who)
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Art", "Cast"))) d = d.Parent;
        using var f = File.OpenRead(Path.Combine(d!.FullName, "Client", "Assets", "Gorge", "Cast", "Resources", "Cast", who + ".bytes"));
        return CastFig.Read(f);
    }

    private static CastPose Stand(CastFig fig, string who, Vector3 player, float near = 0f, float grip = 0f, float time = 2f)
    {
        var pose = new CastPose(fig.Rig);
        CastPerson.Pose(pose, who, time, player, near, grip);
        return pose;
    }

    private static readonly Vector3 Far = new(0f, 0f, 40f), Near = new(.3f, 0f, 1.1f);

    public static TheoryData<string> Everyone => new(CastPerson.Who);

    [Theory, MemberData(nameof(Everyone))]
    public void FeetStayOnTheGround(string who)
    {
        var fig = Person(who);
        foreach (var player in new[] { Far, Near, new Vector3(-1.2f, 0f, -.4f) })
            for (var time = 0f; time < 8f; time += .37f)
            {
                var pose = Stand(fig, who, player, 3f, 0f, time);
                foreach (var foot in new[] { "toeL", "toeR" })
                {
                    var i = fig.Rig[foot]; var y = pose.At[i].Y;
                    Assert.InRange(y, -.03f, .14f);
                }
            }
    }

    public static TheoryData<string> Heeding => new(CastPerson.Who.Where(w => w != "daughter"));

    [Theory, MemberData(nameof(Heeding))]
    public void TheyTurnTheirHeadToWhoeverComesClose(string who)
    {
        var fig = Person(who); var head = fig.Rig["head"];
        var pose = Stand(fig, who, new Vector3(1.3f, 0f, .6f), 2f);
        var looks = Vector3.Transform(Vector3.UnitZ, pose.Turn[head]);
        Assert.True(looks.X > .5f, $"{who} looks {looks}");
    }

    [Theory, MemberData(nameof(Everyone))]
    public void AtTenTheSixCloseTheirHandsAndArgyroDoesNot(string who)
    {
        var fig = Person(who); var hand = fig.Rig["wristL"];
        var open = Stand(fig, who, Far).At[hand]; var shut = Stand(fig, who, Far, 0f, 1f).At[hand];
        if (!CastPerson.Returns(who)) Assert.True(Vector3.Distance(open, shut) < .001f);
        else Assert.True(shut.Z > .15f && Vector3.Distance(open, shut) > .05f, $"{who} {open} {shut}");
    }

    [Theory, MemberData(nameof(Everyone))]
    public void ThoseWhoLoveYouReachForYou(string who)
    {
        if (!CastPerson.Loves(who)) return;
        var fig = Person(who); var at = Near + new Vector3(0f, 1.05f, 0f);
        float Closest(CastPose p) => MathF.Min(Vector3.Distance(p.At[fig.Rig["wristL"]], at), Vector3.Distance(p.At[fig.Rig["wristR"]], at));
        Assert.True(Closest(Stand(fig, who, Near, 4f)) < Closest(Stand(fig, who, Far)) - .2f);
    }

    [Fact]
    public void TheHourOfTheRopeIsTenInTheEvening()
    {
        Assert.True(CastPerson.TenOClock(22 * 60 + 1));
        Assert.False(CastPerson.TenOClock(21 * 60 + 59));
        Assert.False(CastPerson.TenOClock(22 * 60 + 5));
    }

    [Fact]
    public void TheTownBreathesTogetherAndTheTroubledManDoesNot()
    {
        foreach (var who in CastPerson.Who)
            if (who != "carrier") Assert.Equal(CastPerson.Breath(1.3f), CastPerson.Breath(5.3f, who), 4);
        Assert.NotEqual(CastPerson.Breath(1.3f), CastPerson.Breath(1.3f, "carrier"), 2);
    }

    [Fact]
    public void TheDaughterStopsOnGoodMorningAndLooksAway()
    {
        var fig = Person("daughter"); var head = fig.Rig["head"]; var side = new Vector3(1.0f, 0f, .7f);
        float Looks(float near) => Vector3.Transform(Vector3.UnitZ, Stand(fig, "daughter", side, near).Turn[head]).X;
        Assert.True(Looks(.3f) > .5f);
        Assert.True(Looks(3f) < 0f);
    }

    private static CastPose Felt(CastFig fig, string who, GorgeMatter matter, Vector3 from, float arrived = 100f)
    {
        var pose = new CastPose(fig.Rig);
        CastPerson.Pose(pose, who, 2f, Far, 0f, 0f, 2f, new CastFelt { Matter = matter, Strength = 1f, From = from }, arrived);
        return pose;
    }

    [Theory, MemberData(nameof(Heeding))]
    public void WhatReachesThemTurnsTheirHead(string who)
    {
        var fig = Person(who); var head = fig.Rig["head"];
        var looks = Vector3.Transform(Vector3.UnitZ, Felt(fig, who, GorgeMatter.Light, new Vector3(5f, 1f, 1f)).Turn[head]);
        Assert.True(looks.X > .5f, $"{who} looks {looks}");
    }

    [Theory, MemberData(nameof(Everyone))]
    public void ABlowToTheGroundBendsTheirKneesAndThoseBackUnfold(string who)
    {
        var fig = Person(who); var hips = fig.Rig["hips"]; var still = Stand(fig, who, Far);
        Assert.True(Felt(fig, who, GorgeMatter.Rhythm, new Vector3(0f, 0f, 3f)).At[hips].Y < still.At[hips].Y - .05f);
        Assert.True(Felt(fig, who, GorgeMatter.Light, default, 0f).At[hips].Y < still.At[hips].Y - .2f);
    }

    [Theory]
    [InlineData("singer"), InlineData("cook"), InlineData("keeper"), InlineData("tailor")]
    public void WhatHangsFromThemGoesWithTheWind(string who)
    {
        var fig = Person(who); var pose = Stand(fig, who, Far);
        var hang = System.Array.FindIndex(fig.Rig.Names, n => n == "hang0"); Assert.True(hang > 0);
        var still = Vector3.Transform(-Vector3.UnitY, pose.Turn[hang]).X;
        CastPerson.Sway(pose, new Vector3(1.5f, 0f, 0f), 0f);
        Assert.True(Vector3.Transform(-Vector3.UnitY, pose.Turn[hang]).X > still + .2f);
    }

    [Fact]
    public void TheTownBreathesOutOnceEveryFourSeconds()
    {
        int out_ = 0, troubled = 0;
        for (var i = 1; i <= 1200; i++) { var t = i / 30f; if (CastPerson.Exhales(t, 1f / 30f)) out_++; if (CastPerson.Exhales(t, 1f / 30f, "carrier")) troubled++; }
        Assert.Equal(10, out_);
        Assert.True(troubled > 12, $"{troubled}");
    }
}

