#nullable enable
using StorybookFarm.Protocol;

namespace StorybookFarm.Server;

// Fixed values that accept every action, so each task can run before the others exist.

public sealed class FixedPurse : IPurse
{
    public IReadOnlyList<string> Actions { get; } = new[] { "loadCrate", "sellCity", "deposit", "pickBag" };
    public CommandOutcome? Apply(SampleTurn turn) =>
        Actions.Contains(turn.Request.action) ? turn.Done(turn.Request.action) : null;
    public FarmData OnKnockedOut(FarmData farm, KnockedOut fall, long now) => farm;
}

public sealed class FixedJobs : IJobs
{
    public IReadOnlyList<string> Actions { get; } = new[] { "takeJob", "dropJob", "deliver", "takeBox" };
    public CommandOutcome? Apply(SampleTurn turn) =>
        Actions.Contains(turn.Request.action) ? turn.Done(turn.Request.action) : null;
    public OfferSnapshot[] Offers(FarmData farm, WorldTime time) => new[]
    {
        new OfferSnapshot { id = "post", kind = "post", pay = 60, seconds = 240, untilHour = 20 }
    };
}

public sealed class FixedDebt : IDebt
{
    public IReadOnlyList<string> Actions { get; } = new[] { "payDebt", "askExtension" };
    public CommandOutcome? Apply(SampleTurn turn) =>
        Actions.Contains(turn.Request.action) ? turn.Done(turn.Request.action) : null;
    public DebtSnapshot? View(FarmData farm) => farm.Debt is not { } debt ? null : new DebtSnapshot
    {
        total = debt.Total, due = debt.Due, paid = debt.Paid, dueDay = debt.DueDay, dueHour = debt.DueHour,
        extended = debt.Extended, taggedPlots = debt.TaggedPlots
    };
}

public sealed class FixedStory : IStory
{
    public IReadOnlyList<string> Actions { get; } = new[] { "openLetter", "readMessage", "pickDream", "nameFarm" };
    public CommandOutcome? Apply(SampleTurn turn) =>
        Actions.Contains(turn.Request.action) ? turn.Done(turn.Request.action) : null;
    public StorySnapshot View(FarmData farm, long now) => new()
    {
        beat = farm.Story.Beat, nowId = "letter", nowGoal = 1, dreamId = farm.Story.DreamId,
        clockHeld = farm.HeldSinceUnixMs > 0
    };
    public MessageSnapshot[] Messages(FarmData farm, PlayerSession viewer) => new[]
    {
        new MessageSnapshot { id = "letter", textId = "letter", read = false }
    };
}

public sealed class FixedPlaces : IPlaces
{
    public IReadOnlyList<string> Actions { get; } = new[]
    {
        "findPlace", "startRun", "leaveRun", "workStep", "fillStall", "emptyStall", "feedDog"
    };
    public CommandOutcome? Apply(SampleTurn turn) =>
        Actions.Contains(turn.Request.action) ? turn.Done(turn.Request.action) : null;
    public RunSnapshot? Run(PlayerSession player) => null;
    public WorkSnapshot? Work(PlayerSession player) => null;
}

// Does nothing by itself. A test sets what the police know about a player.
public sealed class SwitchedPursuit : IPursuit
{
    private readonly Dictionary<string, ChaseSnapshot> chases = new(StringComparer.Ordinal);
    public void Set(string player, ChaseSnapshot? chase)
    {
        if (chase is null) chases.Remove(player);
        else chases[player] = chase;
    }
    public void Step(FarmData farm, SampleTick tick) { }
    public ChaseSnapshot? View(PlayerSession player) => chases.GetValueOrDefault(player.Name);
    public void Forget(string player) => chases.Remove(player);
}
