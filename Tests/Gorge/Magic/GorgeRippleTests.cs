using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests;

public class GorgeRippleTests
{
    private static GorgeRipple Ball(float born, float strength = 1f, bool own = false) =>
        new GorgeRipple { At = new P3(0f, 0f, 0f), Born = born, Speed = 10f, Strength = strength, Reach = 20f, Matter = GorgeMatter.Sound, Own = own };

    [Fact]
    public void Far_things_answer_later_and_weaker()
    {
        var p = Ball(100f);
        Assert.Equal(0f, p.Felt(new P3(10f, 0f, 0f), 100.9f));
        var near = p.Felt(new P3(2f, 0f, 0f), 100.2f + GorgeRipple.Rise);
        var far = p.Felt(new P3(10f, 0f, 0f), 101f + GorgeRipple.Rise);
        Assert.True(near > far && far > 0f);
        Assert.Equal(0f, p.Felt(new P3(25f, 0f, 0f), 103f));
        Assert.Equal(0f, p.Felt(new P3(2f, 0f, 0f), p.Ends + .1f));
    }

    [Fact]
    public void A_deck_below_feels_it_only_as_far_as_it_is()
    {
        var p = Ball(0f);
        Assert.True(p.Felt(new P3(0f, -6f, 0f), .75f) > 0f);
        Assert.Equal(0f, p.Felt(new P3(0f, -40f, 0f), 2f));
    }

    [Fact]
    public void When_full_the_players_ripple_stays()
    {
        var all = new GorgeRipples(2); all.Step(0f);
        Assert.True(all.Add(Ball(0f, .9f)));
        Assert.True(all.Add(Ball(0f, .3f)));
        Assert.False(all.Add(Ball(0f, .1f)));
        Assert.True(all.Add(Ball(0f, .2f, own: true)));
        Assert.Equal(2, all.Count);
        Assert.True(all[0].Own || all[1].Own);
        Assert.True(all[0].Strength == .9f || all[1].Strength == .9f);
    }

    [Fact]
    public void Dead_ripples_go_and_a_new_day_clears_the_air()
    {
        var all = new GorgeRipples(); all.Step(1000f); all.Add(Ball(1000f));
        all.Step(1001f); Assert.Equal(1, all.Count);
        all.Step(1010f); Assert.Equal(0, all.Count);
        all.Add(Ball(1012f)); all.Step(360f); Assert.Equal(0, all.Count);
    }

    [Fact]
    public void A_hidden_thing_answers_after_the_whistle_reaches_it()
    {
        var magic = new GorgeMagic(); magic.Ripples.Step(500f);
        var here = new P3(0f, 0f, 0f); var there = new P3(14f, 0f, 0f);
        magic.Hear(new GorgeEvent { kind = "whistle", who = "a", at = here }, 500f);
        magic.Hear(new GorgeEvent { kind = "echo", who = "a", at = there }, 500f);
        Assert.Equal(2, magic.Ripples.Count);
        Assert.Equal(500f + 14f / GorgeMagic.SoundPace + GorgeMagic.Held, magic.Ripples[1].Born, 3);
        Assert.Equal(0f, magic.Ripples[1].Felt(there, 500.9f));
        magic.Ripples.Step(501.6f);
        Assert.True(magic.Ripples.Felt(there, out var matter) > 0f);
        Assert.Equal(GorgeMatter.Sound, matter);
    }

    [Fact]
    public void The_whistle_of_a_real_game_becomes_a_ripple()
    {
        var game = new GorgeGame(GorgeGame.Fresh(3));
        Assert.True(game.Join("a", "Άννα").Ok);
        game.Events.Clear();
        game.Do("a", new GorgeAct { verb = "whistle" });
        var magic = new GorgeMagic(); magic.Ripples.Step(game.State.clock);
        foreach (var e in game.Events) magic.Hear(e, game.State.clock);
        Assert.True(magic.Ripples.Count >= 1);
        Assert.Equal(GorgeMatter.Sound, magic.Ripples[0].Matter);
    }
}
