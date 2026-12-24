using StorybookFarm.Protocol;
using StorybookFarm.Server;
using Xunit;

namespace StorybookFarm.Tests;

// Needs fall with time spent in the valley. Time with the game closed costs nothing.
public sealed class TimeAwayTests
{
    private const double Day = 24 * 3600;

    private static long Now(TestWorld w) => w.Clock.GetUtcNow().ToUnixTimeMilliseconds();

    // A farmer last seen worn down but standing, the way the owner's own save looks.
    private static TestWorld Resting(CommandJournal? journal = null)
    {
        var w = new TestWorld(journal: journal);
        var now = Now(w);
        var profile = ProfileData.Create("Farmer", now) with
            { Health = 60, Hunger = 50, Thirst = 50, Fatigue = 60, Hygiene = 40 };
        w.Store.Save(new FarmData
        {
            WorldStartUnixMs = now,
            Profiles = new(StringComparer.Ordinal) { ["Farmer"] = profile }
        }.Normalize(now));
        w.Restart();
        return w;
    }

    [Fact]
    public void Weeks_away_leave_the_farmer_as_they_were()
    {
        var w = Resting();
        w.Clock.Advance(21 * Day);
        var token = w.Player().token;
        var back = w.Me(token);
        Assert.Equal(60, back.health);
        Assert.Equal(50, back.hunger, 1);
        Assert.Equal(50, back.thirst, 1);
        Assert.Equal(60, back.fatigue, 1);
        Assert.Equal(40, back.hygiene, 1);

        var first = w.Act(token, new FarmAction { action = "emote", emote = "wave" });
        Assert.DoesNotContain("collapse", first.message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(60, w.Me(token).health);
    }

    [Fact]
    public void Needs_still_fall_after_coming_back()
    {
        var w = Resting();
        w.Clock.Advance(21 * Day);
        var token = w.Player().token;
        w.Advance(600, token);
        Assert.Equal(50 - 10 * .9, w.Me(token).hunger, 1);
        Assert.Equal(50 - 10 * 1.4, w.Me(token).thirst, 1);
    }

    [Fact]
    public void Leaving_keeps_the_time_already_played()
    {
        var w = Resting();
        var token = w.Player().token;
        w.Advance(600, token);
        var before = w.Me(token);
        Assert.Equal(200, w.Farm.Leave(token).StatusCode);
        w.Restart();
        w.Clock.Advance(3 * Day);
        var after = w.Me(w.Player().token);
        Assert.Equal(before.hunger, after.hunger, 1);
        Assert.Equal(before.thirst, after.thirst, 1);
        Assert.True(after.thirst < 40, "leaving must not refund the thirst of the visit");
    }

    // A crashed client or a sleeping computer: the visit ends at the last sign of life.
    [Fact]
    public void A_silent_session_is_charged_only_up_to_its_last_sign_of_life()
    {
        var w = Resting();
        var token = w.Player().token;
        w.Advance(600, token);
        w.Clock.Advance(8 * 3600);
        w.Farm.Tick();
        var after = w.Me(w.Player().token);
        Assert.Equal(50 - 10 * 1.4, after.thirst, 1);
        Assert.Equal(60, after.health);
    }

    [Fact]
    public void Reconnecting_over_a_quiet_session_does_not_refund_needs()
    {
        var w = Resting();
        var token = w.Player().token;
        w.Advance(600, token);
        w.Clock.Advance(PlayerSession.ReclaimSeconds + 1);
        Assert.Equal(50 - 10 * 1.4, w.Me(w.Player().token).thirst, 1);
    }

    [Fact]
    public void A_recorded_run_with_a_break_in_it_replays()
    {
        var journal = new CommandJournal();
        var w = new TestWorld(journal: journal);
        var token = w.Player("Iris").token;
        w.Walk(token, 0, 0);
        Assert.True(w.Act(token, "plant").ok);
        w.Advance(300, token);
        Assert.Equal(200, w.Farm.Leave(token).StatusCode);
        w.Clock.Advance(2 * Day);
        token = w.Player("Iris").token;
        w.Walk(token, 0, 0);
        Assert.True(w.Act(token, "water").ok);
        w.Advance(300, token);
        w.Clock.Advance(PlayerSession.IdleSeconds + 5);
        w.Farm.Tick();
        w.Clock.Advance(Day);
        token = w.Player("Iris").token;
        w.Walk(token, 0, 0);
        Assert.True(w.Act(token, "harvest").ok);

        var replay = JournalReplay.Run(CommandJournal.Load(journal.Dump()));
        Assert.True(replay.Identical, replay.Divergence);
        Assert.Equal(JournalJson.Hash(w.Farm.StateSnapshot()), JournalJson.Hash(replay.State));
    }

    // The real client always claims its name, and the second farmer does it mid-window.
    [Fact]
    public void A_recorded_run_with_two_claimed_names_replays()
    {
        var journal = new CommandJournal();
        var w = new TestWorld(journal: journal);
        foreach (var name in new[] { "Iris", "Nico" })
        {
            var joined = TestWorld.Good(w.Farm.Join(new JoinRequest { name = name, claim = "install-" + name }));
            Assert.True(w.Act(joined.token, new FarmAction { action = "emote", emote = "wave" }).ok);
        }
        var replay = JournalReplay.Run(journal);
        Assert.True(replay.Identical, replay.Divergence);
        Assert.DoesNotContain("install-", journal.Dump());
    }

    // The window can fill in the middle of a visit, so its first entry may be somebody leaving.
    [Fact]
    public void A_window_that_opens_mid_visit_replays()
    {
        var journal = new CommandJournal(capacity: 2);
        var w = Resting(journal);
        var token = w.Player().token;
        for (var i = 0; i < 2; i++) w.Act(token, new FarmAction { action = "drink" });
        Assert.Empty(journal.Entries);
        w.Advance(300, token);
        Assert.Equal(200, w.Farm.Leave(token).StatusCode);
        Assert.Equal("leave", Assert.Single(journal.Entries).Kind);
        var replay = JournalReplay.Run(journal);
        Assert.True(replay.Identical, replay.Divergence);
        Assert.Equal(50 - 5 * 1.4, replay.State.Profiles["Farmer"].Thirst, 1);
    }

    // ---- the date on the clock and the menu ----

    [Theory]
    [InlineData(0, 1)]
    [InlineData(5, 6)]
    [InlineData(6, 1)]
    [InlineData(2821, 2)]
    public void The_date_counts_days_inside_the_season(int day, int expected)
    {
        var w = new TestWorld();
        var now = Now(w);
        w.Store.Save(new FarmData
        {
            WorldStartUnixMs = now - (long)((day + .5) * WorldClock.DaySeconds * 1000),
            Profiles = new(StringComparer.Ordinal) { ["Farmer"] = ProfileData.Create("Farmer", now) }
        }.Normalize(now));
        w.Restart();
        Assert.Equal(expected, w.Farm.Summary().seasonDay);
        Assert.Equal(expected, w.Snapshot(w.Player().token).world.seasonDay);
    }
}
