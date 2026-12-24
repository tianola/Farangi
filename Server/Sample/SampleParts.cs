#nullable enable
using StorybookFarm.Protocol;
using StorybookFarm.Protocol.Sample;

namespace StorybookFarm.Server;

// One command while the sample's rules work on it. Farm and Profile are replaced, never edited in
// place, and nothing is published until the save has succeeded.
public sealed class SampleTurn
{
    public required FarmData Farm { get; set; }
    public required ProfileData Profile { get; set; }
    public required PlayerSession Session { get; init; }
    public required IReadOnlyCollection<PlayerSession> Sessions { get; init; }
    public required FarmAction Request { get; init; }
    public required long Now { get; init; }
    public required WorldTime Time { get; init; }

    public CommandOutcome Done(string message) => new(true, message);
    public static CommandOutcome Refused(string message) => new(false, message);
}

// Where somebody stood when they went down, before being carried home.
public readonly record struct KnockedOut(string Name, float X, float Z);

public readonly record struct SampleTick(long Now, double Seconds, WorldTime Time,
    IReadOnlyCollection<PlayerSession> Sessions);

// A part owns some actions. It is also asked about actions of the valley it wants to answer itself,
// and returns null for those it leaves to the old rules.
public interface ISamplePart
{
    IReadOnlyList<string> Actions { get; }
    CommandOutcome? Apply(SampleTurn turn);
    // Returns the same instance when nothing changed, so a quiet tick writes no save.
    FarmData Step(FarmData farm, SampleTick tick) => farm;
}

// Cash, the account, the barn's crates, refuelling and fines.
public interface IPurse : ISamplePart
{
    FarmData OnKnockedOut(FarmData farm, KnockedOut fall, long now);
}

public interface IJobs : ISamplePart
{
    OfferSnapshot[] Offers(FarmData farm, WorldTime time);
}

public interface IDebt : ISamplePart
{
    DebtSnapshot? View(FarmData farm);
}

public interface IStory : ISamplePart
{
    StorySnapshot View(FarmData farm, long now);
    MessageSnapshot[] Messages(FarmData farm, PlayerSession viewer);
    // The first player in and the last one out, for the calendar of an empty farm.
    FarmData Arrive(FarmData farm, long now) => farm;
    FarmData Empty(FarmData farm, long now) => farm;
}

public interface IPlaces : ISamplePart
{
    RunSnapshot? Run(PlayerSession player);
    WorkSnapshot? Work(PlayerSession player);
}

public readonly record struct VehicleState(float X, float Z, float Yaw, float Velocity, int AckSeq);

// The one car of the farm. The rules decide who drives; this only moves it.
public interface IVehicleSim
{
    VehicleState State { get; }
    void Place(float x, float z, float yaw);
    void Queue(IReadOnlyList<DriveInput> inputs);
    // Metres covered, so that fuel follows the road and not the clock.
    double Step(double seconds, bool driven, ISolidWorld solid);
}

public interface IPursuit
{
    void Step(FarmData farm, SampleTick tick);
    ChaseSnapshot? View(PlayerSession player);
    void Forget(string player);
}

public interface ITraffic
{
    IReadOnlyList<MoverSnapshot> Movers { get; }
    void Step(SampleTick tick);
}

public sealed record SampleParts(ISolidWorld Solid, IVehicleSim Vehicle, IPursuit Pursuit, ITraffic Traffic,
    IPurse Purse, IJobs Jobs, IDebt Debt, IStory Story, IPlaces Places)
{
    // The real parts replace these one by one as their tasks finish.
    public static SampleParts StandIns() => new(new BoxWorld(), new StraightCar(), new SwitchedPursuit(),
        new OneCarTraffic(), new FixedPurse(), new FixedJobs(), new FixedDebt(), new FixedStory(), new FixedPlaces());
}
