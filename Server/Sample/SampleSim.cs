#nullable enable
using StorybookFarm.Protocol;
using StorybookFarm.Protocol.Sample;

namespace StorybookFarm.Server;

// Everything of the sample that moves between commands. FarmService owns one, or none at all when
// Farm:Sample is off, and calls it under its own lock.
// Where the driven pickup was when a command ran. The ticks that brought it there are not in the
// journal, so a replay is told.
public sealed record CarRecord(string driver, float x, float z, float yaw, float burned);

public sealed class SampleSim
{
    public const float PickupX = -24f, PickupZ = -1f, PickupYaw = 270f;
    private const float FuelPerMetre = .012f;
    // A stopped process must not turn into one long leap.
    private const double MaxStepSeconds = .25;
    private readonly SampleParts parts;
    private long lastStep;

    public SampleSim(SampleParts parts)
    {
        this.parts = parts;
        Rules = new SampleRules(parts);
        Ground.Load();
    }

    public SampleRules Rules { get; }
    public ISolidWorld Solid => parts.Solid;

    // A farm that never saw the sample gets its pickup by the gate; one that did finds it where it stood.
    public FarmData Prepare(FarmData farm)
    {
        var pickup = farm.Pickup ?? new PickupData { X = PickupX, Z = PickupZ, Yaw = PickupYaw };
        parts.Vehicle.Place(pickup.X, pickup.Z, pickup.Yaw);
        return farm.Pickup is null ? farm with { Pickup = pickup } : farm;
    }

    public static PickupData Parked(PickupData? pickup, VehicleState car) =>
        (pickup ?? new PickupData()) with { X = car.X, Z = car.Z, Yaw = car.Yaw };

    public FarmData Arrive(FarmData farm, long now, int alreadyHere) =>
        alreadyHere == 0 ? parts.Story.Arrive(farm, now) : farm;

    public FarmData Leave(FarmData farm, PlayerSession gone, long now, int left)
    {
        parts.Pursuit.Forget(gone.Name);
        if (gone.Drives is not null) farm = Settle(farm);
        return left == 0 ? parts.Story.Empty(farm, now) : farm;
    }

    public void Drive(PlayerSession session, DriveInput[]? inputs)
    {
        if (session.Drives is not null && inputs is not null) parts.Vehicle.Queue(inputs);
    }

    public FarmData Step(FarmData farm, IReadOnlyCollection<PlayerSession> sessions, long now)
    {
        var seconds = lastStep == 0 ? 0 : Math.Clamp((now - lastStep) / 1000.0, 0, MaxStepSeconds);
        lastStep = now;
        var tick = new SampleTick(now, seconds, WorldClock.At(farm, now), sessions);
        var driver = sessions.FirstOrDefault(session => session.Drives == SampleVehicles.Pickup);
        var metres = parts.Vehicle.Step(seconds, driver is not null && Fuel(farm) > 0f, parts.Solid);
        if (driver is not null)
        {
            var car = parts.Vehicle.State;
            driver.Place(car.X, car.Z, car.Yaw);
            if (metres > 0) driver.MovedAtUnixMs = now;
            burned += (float)metres * FuelPerMetre;
        }
        parts.Traffic.Step(tick);
        parts.Pursuit.Step(farm, tick);
        farm = parts.Purse.Step(farm, tick);
        farm = parts.Jobs.Step(farm, tick);
        farm = parts.Debt.Step(farm, tick);
        farm = parts.Story.Step(farm, tick);
        return parts.Places.Step(farm, tick);
    }

    // Fuel is spent every tick but saved only with a command, like the pickup's position.
    private float burned;
    private float Fuel(FarmData farm) => Math.Max(0f, (farm.Pickup?.Fuel ?? 0f) - burned);

    public FarmData Settle(FarmData farm) => farm.Pickup is null ? farm : farm with
    {
        Pickup = Parked(farm.Pickup, parts.Vehicle.State) with { Fuel = Fuel(farm) }
    };

    public void Settled() => burned = 0f;

    public CarRecord? Mark(IReadOnlyCollection<PlayerSession> sessions)
    {
        var driver = sessions.FirstOrDefault(session => session.Drives == SampleVehicles.Pickup);
        var car = parts.Vehicle.State;
        return driver is null ? null : new CarRecord(driver.Name, car.X, car.Z, car.Yaw, burned);
    }

    public void Restore(CarRecord mark, IReadOnlyCollection<PlayerSession> sessions)
    {
        parts.Vehicle.Place(mark.x, mark.z, mark.yaw);
        burned = mark.burned;
        if (sessions.FirstOrDefault(session => session.Name == mark.driver) is not { } driver) return;
        driver.Drives = SampleVehicles.Pickup;
        driver.Place(mark.x, mark.z, mark.yaw);
    }

    public FarmData OnKnockedOut(FarmData farm, KnockedOut fall, long now)
    {
        parts.Pursuit.Forget(fall.Name);
        return parts.Purse.OnKnockedOut(farm, fall, now);
    }

    public void Fill(JoinReply reply)
    {
        reply.sample = true;
        reply.minX = LayoutData.MinX;
        reply.maxX = LayoutData.MaxX;
        reply.minZ = LayoutData.MinZ;
        reply.maxZ = LayoutData.MaxZ;
    }

    public void Fill(FarmSnapshot snapshot, FarmData farm, IReadOnlyCollection<PlayerSession> sessions,
        PlayerSession viewer, long now)
    {
        snapshot.farmName = farm.FarmName;
        // Copied, because the reply is written after the lock is gone and the next tick moves them.
        snapshot.movers = parts.Traffic.Movers.Select(m => new MoverSnapshot
        {
            id = m.id, kind = m.kind, x = m.x, z = m.z, yaw = m.yaw, speed = m.speed, mode = m.mode
        }).ToArray();
        snapshot.bags = farm.Bags.Select(bag => new BagSnapshot
        {
            id = bag.Id, x = bag.X, z = bag.Z, coins = bag.Coins, goneAtUnixMs = bag.GoneAtUnixMs
        }).ToArray();
        snapshot.debt = parts.Debt.View(farm);
        snapshot.story = parts.Story.View(farm, now);
        snapshot.offers = parts.Jobs.Offers(farm, WorldClock.At(farm, now));
        snapshot.places = farm.Places;
        snapshot.parts = farm.Parts;
        snapshot.dog = new DogSnapshot { day = farm.Dog.FedDays, home = farm.Dog.Home };
        snapshot.stall = new StallSnapshot { crates = farm.Stall.Crates, coins = farm.Stall.Coins };
        snapshot.records = farm.Records.Select(r => new RecordSnapshot { id = r.Id, name = r.Name, ms = r.Ms }).ToArray();
        if (farm.Pickup is { } pickup) snapshot.vehicles = snapshot.vehicles.Append(PickupView(farm, pickup, sessions)).ToArray();
        foreach (var player in snapshot.players)
        {
            var session = sessions.First(candidate => candidate.Id == player.id);
            var profile = farm.Profiles.GetValueOrDefault(session.Name);
            player.cash = profile?.Cash ?? 0;
            player.fineOwed = profile?.FineOwed ?? 0;
            player.canUnstick = Rules.Stuck(session);
            player.chase = parts.Pursuit.View(session);
            if (!ReferenceEquals(session, viewer)) continue;
            player.jobs = (profile?.Jobs ?? Array.Empty<JobData>()).Select(job => View(job, now)).ToArray();
            player.medals = (profile?.Medals ?? Array.Empty<MedalData>())
                .Select(medal => new MedalSnapshot { id = medal.Id, level = medal.Level, bestMs = medal.BestMs }).ToArray();
            player.messages = parts.Story.Messages(farm, session);
            player.run = parts.Places.Run(session);
            player.work = parts.Places.Work(session);
        }
    }

    private VehicleSnapshot PickupView(FarmData farm, PickupData pickup, IReadOnlyCollection<PlayerSession> sessions)
    {
        var car = parts.Vehicle.State;
        var driver = sessions.FirstOrDefault(session => session.Drives == SampleVehicles.Pickup);
        return new VehicleSnapshot
        {
            id = SampleVehicles.Pickup, type = SampleVehicles.Pickup, farmOwned = true, driverId = driver?.Id,
            x = car.X, z = car.Z, yaw = car.Yaw, velocity = car.Velocity, ackSeq = car.AckSeq,
            mounted = driver is not null, fuel = Fuel(farm), health = pickup.Health, crates = pickup.Crates, speed = 1f
        };
    }

    private static JobSnapshot View(JobData job, long now) => new()
    {
        id = job.Id, kind = job.Kind,
        parcels = job.Parcels.Select(parcel => new ParcelSnapshot
        {
            id = parcel.Id, x = parcel.X, z = parcel.Z, pay = parcel.Pay, hits = parcel.Hits, done = parcel.Done,
            secondsLeft = (int)Math.Max(0, Math.Ceiling((parcel.DueAtUnixMs - now) / 1000.0))
        }).ToArray()
    };
}
