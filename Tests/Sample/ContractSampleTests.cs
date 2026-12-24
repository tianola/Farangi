using System.Diagnostics;
using System.Text.Json;
using StorybookFarm.Protocol;
using StorybookFarm.Protocol.Sample;
using StorybookFarm.Server;
using Xunit;

namespace StorybookFarm.Tests.Sample;

public sealed class ContractSampleTests
{
    private static readonly string[] SampleOnly =
    {
        "loadCrate", "sellCity", "deposit", "payDebt", "takeJob", "dropJob", "deliver", "pickBag", "readMessage",
        "pickDream", "nameFarm", "findPlace", "startRun", "workStep", "fillStall", "emptyStall", "feedDog",
        "leaveRun", "openLetter", "takeBox", "askExtension"
    };

    private static TestWorld World(CommandJournal? journal = null) => new(journal: journal, sample: SampleParts.StandIns);

    private static FarmAction Command(string action) => new()
    {
        commandId = Guid.NewGuid().ToString(), action = action, target = "x", item = "x", amount = 1
    };

    [Fact]
    public void A_valley_without_the_sample_says_nothing_of_it()
    {
        var world = new TestWorld();
        var joined = world.Player();
        Assert.False(joined.sample);
        Assert.Equal(0f, joined.minX);
        Assert.Null(joined.farm.movers);
        Assert.Null(joined.farm.story);
        Assert.Null(world.Store.Peek()!.Pickup);
        foreach (var action in SampleOnly.Append("unstick"))
            Assert.Equal(400, world.Farm.Act(joined.token, Command(action)).StatusCode);
    }

    [Fact]
    public void The_join_reply_carries_the_larger_world()
    {
        var joined = World().Player();
        Assert.True(joined.sample);
        Assert.Equal((-900f, 300f, -300f, 300f), (joined.minX, joined.maxX, joined.minZ, joined.maxZ));
        Assert.Single(joined.farm.movers);
        Assert.Single(joined.farm.vehicles, car => car.id == SampleVehicles.Pickup && car.farmOwned);
    }

    [Fact]
    public void Every_new_action_is_accepted_and_saved()
    {
        var world = World();
        var token = world.Player().token;
        foreach (var action in SampleOnly)
        {
            var saves = world.Store.Saves;
            Assert.True(world.Act(token, Command(action)).ok, action);
            Assert.Equal(saves + 1, world.Store.Saves);
        }
    }

    [Theory]
    [InlineData("deliver")]
    [InlineData("payDebt")]
    [InlineData("nameFarm")]
    public void A_new_action_without_its_field_is_malformed(string action)
    {
        var world = World();
        var token = world.Player().token;
        Assert.Equal(400, world.Farm.Act(token,
            new FarmAction { commandId = Guid.NewGuid().ToString(), action = action }).StatusCode);
    }

    [Fact]
    public void The_valleys_own_actions_still_work_with_the_sample_on()
    {
        var world = World();
        var token = world.Player().token;
        world.Walk(token, 0, 0);
        world.Grow(token);
        Assert.True(world.Act(token, new FarmAction { action = "emote", emote = "wave" }).ok);
    }

    [Fact]
    public void One_player_drives_the_pickup_and_it_stays_where_it_was_left()
    {
        var world = World();
        var driver = world.Player("Iris").token;
        var other = world.Player("Nico").token;
        Assert.False(world.Act(driver, GetIn()).ok);
        world.Walk(driver, -22, -1, other);
        world.Walk(other, -22, -3, driver);
        Assert.True(world.Act(driver, GetIn()).ok);
        Assert.False(world.Act(other, GetIn()).ok);

        Drive(world, driver, 40, other);
        var car = Pickup(world.Snapshot(driver));
        Assert.Equal(world.Me(driver).id, car.driverId);
        Assert.True(car.x < -40, $"the pickup is at {car.x}");
        Assert.Equal(car.x, world.Me(driver).x);
        Assert.Equal(40, car.ackSeq);
        Assert.True(car.fuel < 100);

        Assert.True(world.Act(driver, new FarmAction { action = "dismount", vehicle = SampleVehicles.Pickup }).ok);
        Assert.NotEqual((car.x, car.z), (world.Me(driver).x, world.Me(driver).z));
        world.Restart();
        var after = Pickup(world.Player("Iris").farm);
        Assert.Equal((car.x, car.z, car.fuel), (after.x, after.z, after.fuel));
        Assert.Null(after.driverId);
    }

    [Fact]
    public void A_failed_save_puts_the_driver_back_on_foot()
    {
        var world = World();
        var token = world.Player().token;
        world.Walk(token, -22, -1);
        world.Store.FailWrites = true;
        var refused = GetIn();
        refused.commandId = Guid.NewGuid().ToString();
        Assert.Equal(503, world.Farm.Act(token, refused).StatusCode);
        world.Store.FailWrites = false;
        Assert.Null(Pickup(world.Snapshot(token)).driverId);
    }

    [Fact]
    public void Leaving_at_the_wheel_parks_the_pickup()
    {
        var world = World();
        var token = world.Player().token;
        world.Walk(token, -22, -1);
        Assert.True(world.Act(token, GetIn()).ok);
        Drive(world, token, 30);
        var car = Pickup(world.Snapshot(token));
        Assert.True(world.Farm.Leave(token).Value);
        world.Restart();
        Assert.Equal(car.x, Pickup(world.Player().farm).x);
    }

    [Fact]
    public void Feet_stop_at_walls_and_reach_past_the_old_edge()
    {
        var world = World();
        var token = world.Player().token;
        world.Walk(token, -24, -6);
        foreach (var id in new[] { "h1", "h2", "h3", "h4", "h5", "h6", "h7", "h8", "gate" })
        {
            var node = LayoutData.Nodes.Single(candidate => candidate.Id == id);
            world.Walk(token, node.X, node.Z);
        }
        Assert.Equal(-590f, world.Me(token).x, 1);
        for (var i = 0; i < 60; i++)
        {
            world.Clock.Advance(.25);
            TestWorld.Good(world.Farm.Move(token, new MoveRequest { x = -1, z = -.6f }));
        }
        var solid = new BoxWorld();
        Assert.False(solid.Blocked(world.Me(token).x, world.Me(token).z, WorldCollision.PlayerClearance));
        Assert.False(world.Act(token, new FarmAction { action = "unstick" }).ok);
    }

    [Fact]
    public void A_fallen_player_is_reported_once_with_the_place_they_fell()
    {
        var purse = new WatchedPurse();
        var world = new TestWorld(sample: () => SampleParts.StandIns() with { Purse = purse });
        var token = world.Player().token;
        Assert.True(world.Act(token, new FarmAction { action = "emote", emote = "wave" }).ok);
        world.Walk(token, -10, 5);
        var saved = world.Store.Peek()!;
        world.Store.Save(saved with
        {
            Profiles = new Dictionary<string, ProfileData> { ["Farmer"] = saved.Profiles["Farmer"] with { Health = 0 } }
        });
        world.Restart();
        token = world.Player().token;
        world.Walk(token, -10, 5);
        purse.Falls.Clear();
        world.Act(token, new FarmAction { action = "emote", emote = "wave" });
        var fall = Assert.Single(purse.Falls);
        Assert.Equal("Farmer", fall.Name);
        Assert.Equal(-10f, fall.X, 1);
    }

    [Fact]
    public void A_version_eight_farm_opens_with_everything_it_had()
    {
        var world = new TestWorld();
        var token = world.Player().token;
        world.Walk(token, 0, 0);
        world.Grow(token);
        var old = world.Store.Peek()! with { Version = 8 };
        var json = JsonSerializer.SerializeToNode(old, JournalJson.Options)!.AsObject();
        foreach (var added in new[]
                 {
                     "FarmName", "Debt", "Story", "Pickup", "Bags", "Places", "Parts", "Dog", "Stall", "Records",
                     "HeldSinceUnixMs", "LastPlayedUnixMs", "WildStartUnixMs"
                 }) json.Remove(added);
        foreach (var profile in json["Profiles"]!.AsObject())
            foreach (var added in new[] { "Cash", "FineOwed", "Jobs", "Medals" }) profile.Value!.AsObject().Remove(added);

        var loaded = json.Deserialize<FarmData>(JournalJson.Options)!.Normalize(world.Clock.GetUtcNow().ToUnixTimeMilliseconds());
        Assert.Equal(FarmData.CurrentVersion, loaded.Version);
        Assert.Null(loaded.Debt);
        Assert.Equal(string.Empty, loaded.Story.Beat);
        Assert.Equal((old.Coins, old.Harvest, old.WorldSeed, old.Seeds), (loaded.Coins, loaded.Harvest, loaded.WorldSeed, loaded.Seeds));
        Assert.Equal(old.Profiles["Farmer"].Items, loaded.Profiles["Farmer"].Items);
        Assert.Empty(loaded.Profiles["Farmer"].Copy().Jobs);
    }

    [Fact]
    public void Everything_the_sample_saves_survives_a_reload()
    {
        var full = new FarmData
        {
            WorldStartUnixMs = 1, FarmName = "Ελιά", Pickup = new PickupData { X = 3, Crates = 4, CratePoints = 200 },
            Debt = new DebtData { Total = 900, Due = 300, TaggedPlots = new[] { 1, 2 } },
            Story = new StoryData { Beat = "road", DreamId = "sea", Counts = new() { ["sold"] = 2 } },
            Bags = new[] { new BagData { Id = "b", Coins = 7 } }, Places = new[] { "tower" }, Parts = new[] { "dog" },
            Dog = new DogData { FedDays = 2 }, Stall = new StallData { Coins = 5 },
            Records = new[] { new RecordData { Id = "descent", Ms = 9 } },
            HeldSinceUnixMs = 11, LastPlayedUnixMs = 12, WildStartUnixMs = 13
        };
        var back = JsonSerializer.Deserialize<FarmData>(JournalJson.Serialize(full.Normalize(100)), JournalJson.Options)!.Normalize(100);
        Assert.Equal(JournalJson.Hash(full.Normalize(100) with { WorldSeed = back.WorldSeed }), JournalJson.Hash(back));
        Assert.Equal(("Ελιά", 4, 900, 2, 13L), (back.FarmName, back.Pickup!.Crates, back.Debt!.Total, back.Story.Counts["sold"], back.WildStartUnixMs));
    }

    [Fact]
    public void A_held_clock_stands_still_and_the_animals_do_not()
    {
        var farm = new FarmData { WorldStartUnixMs = 1000, HeldSinceUnixMs = 61_000 };
        Assert.Equal(WorldClock.At(farm, 61_000).Hour, WorldClock.At(farm, 500_000).Hour);
        Assert.NotEqual(WorldClock.At(farm, 30_000).Hour, WorldClock.At(farm, 61_000).Hour);
        var hen = WildlifeCatalog.All.First(animal => animal.Range > 0);
        var day = new WorldTime(0, 12, 0, "Spring", false);
        Assert.NotEqual(WildlifeCatalog.Where(hen, farm, day, 61_000, Array.Empty<PlayerSession>()).X,
            WildlifeCatalog.Where(hen, farm, day, 65_000, Array.Empty<PlayerSession>()).X);
    }

    [Fact]
    public void A_drive_replays_to_the_same_farm()
    {
        var journal = new CommandJournal();
        var world = World(journal);
        var token = world.Player().token;
        world.Walk(token, -22, -1);
        Assert.True(world.Act(token, GetIn()).ok);
        Drive(world, token, 30);
        Assert.True(world.Act(token, new FarmAction { action = "emote", emote = "wave" }).ok);
        Drive(world, token, 20, first: 31);
        Assert.True(world.Act(token, new FarmAction { action = "dismount" }).ok);
        Assert.True(world.Act(token, Command("openLetter")).ok);
        var replayed = JournalReplay.Run(CommandJournal.Load(journal.Dump()));
        Assert.True(replayed.Identical, replayed.Divergence);
    }

    [Fact]
    public void A_full_sample_snapshot_stays_inside_the_valleys_budget()
    {
        var movers = Enumerable.Range(0, 13).Select(i => new MoverSnapshot
        {
            id = "traffic:" + i, kind = "car", x = -600.25f - i, z = 10.75f * i, yaw = 271.5f, speed = 11.25f, mode = "drive"
        }).ToArray();
        var world = new TestWorld(sample: () => SampleParts.StandIns() with { Traffic = new Crowd(movers) });
        var tokens = new[] { "Iris", "Nico", "Ada", "Tomas" }
            .Select(name => world.Join(name, catalog: true).token).ToArray();
        world.Snapshot(tokens[0]);
        var started = Stopwatch.GetTimestamp();
        for (var i = 0; i < 200; i++) world.Snapshot(tokens[i % 4]);
        var ms = Stopwatch.GetElapsedTime(started).TotalMilliseconds / 200;
        Assert.True(ms < 1.5, $"a snapshot took {ms:F2} ms");
        var bytes = JsonSerializer.SerializeToUtf8Bytes(world.Snapshot(tokens[0]), JournalJson.Options).Length;
        Assert.True(bytes < 40 * 1024, $"a snapshot is {bytes} bytes");
    }

    private static FarmAction GetIn() => new() { action = "mount", vehicle = SampleVehicles.Pickup };
    private static VehicleSnapshot Pickup(FarmSnapshot farm) => farm.vehicles.Single(car => car.id == SampleVehicles.Pickup);

    private static void Drive(TestWorld world, string token, int ticks, string? other = null, int first = 1)
    {
        for (var i = 0; i < ticks; i++)
        {
            var input = new DriveInput { seq = first + i, throttle = 1f };
            TestWorld.Good(world.Farm.Move(token, new MoveRequest { drive = new[] { input } }));
            if (other is not null) world.Snapshot(other);
            world.Clock.Advance(.05);
            world.Farm.Tick();
        }
    }

    private sealed class Crowd : ITraffic
    {
        public Crowd(IReadOnlyList<MoverSnapshot> movers) => Movers = movers;
        public IReadOnlyList<MoverSnapshot> Movers { get; }
        public void Step(SampleTick tick) { }
    }

    private sealed class WatchedPurse : IPurse
    {
        public List<KnockedOut> Falls { get; } = new();
        public IReadOnlyList<string> Actions { get; } = Array.Empty<string>();
        public CommandOutcome? Apply(SampleTurn turn) => null;
        public FarmData OnKnockedOut(FarmData farm, KnockedOut fall, long now)
        {
            Falls.Add(fall);
            return farm;
        }
    }
}
