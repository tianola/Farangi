using StorybookFarm.Gorge;
using Xunit;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>The beat of a place: the same for everybody, wider where it is slow.</summary>
public class GorgePulseTests
{
    [Fact]
    public void A_slow_pulse_forgives_more()
    {
        Assert.Equal(.11f, new GorgePulse(GorgeGame.PartyBeat).Window(false), 3); Assert.Equal(.17f, new GorgePulse(GorgeGame.PartyBeat).Window(true), 3); Assert.Equal(.30f, new GorgePulse(4f).Window(false), 3); Assert.Equal(.30f, new GorgePulse(9f).Window(false), 3); Assert.InRange(new GorgePulse(2.4f).Window(false), .19f, .22f);
        Assert.Throws<ArgumentOutOfRangeException>(() => new GorgePulse(0f)); Assert.Throws<ArgumentOutOfRangeException>(() => new GorgePulse(1f, 0f, .5f));
    }

    [Theory, InlineData(.667f, 0f), InlineData(1.5f, .3f), InlineData(1.5f, .4f), InlineData(4f, 0f)]
    public void Beats_come_in_order_and_each_falls_once(float every, float stray)
    {
        var p = new GorgePulse(every, .13f, stray, 4); for (var n = 100L; n < 400; n++) { Assert.True(p.At(n + 1) > p.At(n) + every * .1f); Assert.Equal(n, p.Nearest(p.At(n))); Assert.Equal(p.At(n + 1), p.Next(p.At(n) + .01), 6); }
        var fell = 0; var at = 1000.0; var end = p.At(p.Nearest(1000.0) + 200) + .02; for (; at < end; at += GorgeGame.Tick) if (p.Fell(at - GorgeGame.Tick, at)) fell++; Assert.InRange(fell, 199, 202);
    }

    [Fact]
    public void Beats_that_stray_are_not_the_same_length()
    {
        var p = new GorgePulse(1.5f, 0f, .3f); var gaps = Enumerable.Range(50, 40).Select(n => p.At(n + 1) - p.At(n)).ToArray(); Assert.True(gaps.Max() - gaps.Min() > .4); Assert.Equal(gaps, Enumerable.Range(50, 40).Select(n => new GorgePulse(1.5f, 0f, .3f).At(n + 1) - new GorgePulse(1.5f, 0f, .3f).At(n)));
    }

    [Theory, InlineData("phone1"), InlineData("phone2"), InlineData("phone3"), InlineData("phone5")]
    public void Host_and_guest_say_the_same_about_every_blow_up_to_a_fifth_of_a_second_late(string spot)
    {
        var host = Alone(); Stand(host, spot); host.Step(); var guest = new GorgeGame(GorgeGame.Fresh(99)); guest.Join("a", "Άννα"); Stand(guest, spot); var dice = new Random(5); var same = 0; var on = 0; var beside = -9.0; for (var n = 0; n < 250; n++)
        {
            for (var i = dice.Next(3, 45); i > 0; i--) host.Step(); guest.State.day = host.State.day; guest.State.clock = host.State.clock; var pressed = host.State.clock; var seen = guest.OnBeat(Me(guest), guest.Now); if (!seen) beside = guest.Now; else if (guest.Now - beside < .7) seen = false; /* a blow right after one beside the beat is never strong */ for (var i = dice.Next(0, 7); i > 0; i--) host.Step();
            var b = Me(host).body; b.swing = 0f; b.dazed = 0f; b.breath = 80f; host.Events.Clear(); host.Input("a", new GorgeInput { strike = true, at = pressed }); host.Step(); if (host.Events.Any(e => e.kind == "beat") == seen) same++; if (seen) on++;
        }
        Assert.Equal(250, same); Assert.InRange(on, 10, 200);
    }

    [Theory, InlineData(.8f, 0f, 0f), InlineData(1.5f, .2f, .3f), InlineData(4f, 0f, 0f)]
    public void The_part_of_a_beat_grows_from_one_beat_to_the_next(float every, float late, float stray)
    {
        var p = new GorgePulse(every, late, stray); var was = 0f; for (var t = 10.0; t < 40.0; t += .01) { var part = p.Part(t); Assert.InRange(part, 0f, 1f); if (part < was) Assert.True(MathF.Abs(p.Off(t)) < .02f, t.ToString()); was = part; }
    }
}
