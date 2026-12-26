using StorybookFarm.Gorge;
using StorybookFarm.Server.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

/// <summary>Four people do anything at all, in any order, and come and go. Whatever they do, the farm stays whole.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeFuzzTests
{
    private static readonly string[] Verbs = { "sow", "water", "pick", "fill", "cook", "eat", "drink", "put", "take", "sleep", "wake", "buy", "sell", "pay", "grab", "load", "unload", "send", "climb", "holdRope", "ride", "pass", "takeParcel", "deliver", "read", "answer", "lever", "feed", "cut", "tug", "build", "job", "name", "talk", "whistle", "dance", "sit", "mix", "swap", "dose", "chat", "gong", "heart" };

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)]
    public void Nothing_that_people_do_breaks_the_farm(int seed)
    {
        var dice = new Random(seed); var g = new GorgeGame(GorgeGame.Fresh((uint)seed)); var keys = new[] { "a", "b", "c", "d" }; Assert.True(g.Join("a", "a").Ok); if (seed % 2 == 0) foreach (var f in new[] { "name.tailor", "back.tailor", "met.tailor", "on.moon" }) g.State.Flag(f); var last = ""; var done = new Dictionary<string, int>(); var turned = 0;
        var targets = g.Place.Spots.Select(s => s.Id).Concat(g.Place.Climbs.Select(c => c.Id)).Concat(g.Place.Cars.Select(c => c.Id)).ToArray(); var ways = keys.ToDictionary(k => k, _ => default(GorgeInput));
        for (var t = 0; t < 30000; t++)
        {
            var key = keys[dice.Next(4)]; var p = g.Find(key);
            if (dice.Next(400) == 0) { last = "join or leave " + key; if (p is { here: true }) { if (g.Here.Count() > 1) g.Leave(key); } else g.Join(key, key); }
            else if (p is { here: true } && dice.Next(6) == 0)
            {
                if (p.body.mode == Mode.Walk && dice.Next(3) == 0) { var spot = g.Place.Spots[dice.Next(g.Place.Spots.Count)].At; if (dice.Next(3) == 0) { var c = g.Place.Climbs[dice.Next(g.Place.Climbs.Count)]; if (g.Ground.There(c.Shift, c.Variant)) spot = dice.Next(2) == 0 ? c.Head : c.Foot; } else if (dice.Next(5) == 0) { var d = g.Place.Decks[dice.Next(g.Place.Decks.Count)]; if (g.Ground.There(d.Shift, d.Variant)) spot = d.World(0f, 0f); } if (g.Ground.Stand(spot.x, spot.y, spot.z, out _)) { p.body.At = spot; p.holding = null; } }
                if (p.body.mode == Mode.Walk && dice.Next(3) > 0 && Fitting(g, p, dice) is { } wise) { last = $"{key} {wise.verb} {wise.target} {wise.item}"; if (g.Do(key, wise).Ok) done[wise.verb] = done.GetValueOrDefault(wise.verb) + 1; Whole(g, last); continue; }
                var offer = g.Offer(key); var act = offer != null && dice.Next(2) == 0 ? new GorgeAct { verb = offer.Verb, target = offer.Target, item = offer.Item } : new GorgeAct { verb = Verbs[dice.Next(Verbs.Length)], target = dice.Next(8) == 0 ? null : targets[dice.Next(targets.Length)], item = dice.Next(4) == 0 ? null : GorgeItems.All[dice.Next(GorgeItems.All.Length)].Id, n = dice.Next(1, 4) };
                if (act.verb is Cut or Tug && dice.Next(50) != 0) continue; if (act.verb == "sleep" && dice.Next(3) != 0) continue; if (dice.Next(200) == 0) GorgeItems.Add(g.State.chest, GorgeItems.All[dice.Next(GorgeItems.All.Length)].Id is var id && id != GorgeItems.Parcel && id != GorgeItems.Box ? id : "onion"); last = $"{key} {act.verb} {act.target} {act.item}"; if (g.Do(key, act).Ok) done[act.verb] = done.GetValueOrDefault(act.verb) + 1;
            }
            foreach (var k in keys) { if (dice.Next(20) == 0) ways[k] = new GorgeInput { mx = dice.Next(3) - 1, mz = dice.Next(3) - 1, up = dice.Next(3) - 1, run = dice.Next(2) == 0, jump = dice.Next(5) == 0, strike = dice.Next(4) == 0, raise = dice.Next(4) == 0, yaw = dice.Next(360), pitch = dice.Next(-40, 60) }; g.Input(k, ways[k]); var held = ways[k]; held.jump = held.strike = false; ways[k] = held; }
            if (dice.Next(3000) == 0) g.State.clock = MathF.Max(g.State.clock, 25.9f * 60f); g.Step(); Whole(g, $"seed {seed}, tick {t}, after {last}"); turned += g.Events.Count(e => e.kind == "turn"); g.Events.Clear();
            if (dice.Next(2500) == 0) { var here = g.Here.Select(x => x.key).ToArray(); g = new GorgeGame(GorgeJson.One.Read<GorgeState>(GorgeJson.One.Write(g.State))); foreach (var k in here) Assert.True(g.Join(k, k).Ok); Whole(g, $"seed {seed}, tick {t}, loaded again"); }
        }
        Console.WriteLine($"seed {seed}: day {g.State.day}, turned {turned}, " + string.Join(" ", Verbs.Select(v => v + ":" + done.GetValueOrDefault(v))));
    }

    // Goes where a verb belongs and picks something that is really there.
    private static GorgeAct? Fitting(GorgeGame g, PlayerState p, Random dice)
    {
        var (verb, kind) = new[] { ("sow", "soil"), ("water", "soil"), ("pick", "soil"), ("fill", "well"), ("cook", "stove"), ("put", "chest"), ("take", "chest"), ("take", "chest"), ("buy", "shop"), ("sell", "shop"), ("sell", "shop"), ("buy", "cafe"), ("pay", "lender"), ("grab", "find"), ("load", "hoist"), ("load", "hoist"), ("unload", "hoist"), ("send", "hoist"), ("takeParcel", "depot"), ("deliver", "house"), ("feed", "mimic"), ("build", "bench"), ("job", "fixer"), ("lever", "lever"), ("eat", ""), ("drink", ""), ("mix", "desk"), ("mix", "desk"), ("sell", "canteen"), ("buy", "canteen"), ("swap", "milkman"), ("dose", ""), ("chat", "raver"), ("gong", "gong"), ("sleep", "tent") }[dice.Next(35)];
        var spots = kind == "" ? new[] { g.Place.Spot("bed") } : g.Place.Kind(kind).Where(x => kind != "find" || g.State.finds.Any(f => f.spot == x.Id)).ToArray(); if (spots.Length == 0) return null; var spot = spots[dice.Next(spots.Length)]; if (verb == "deliver" && g.State.parcels.FirstOrDefault(x => x.by == p.key) is { } mine) spot = g.Place.Spot(mine.to); if (verb == "deliver" && g.State.hunt.by == p.key) spot = g.Place.Spot(g.State.hunt.to);
        if (kind != "") { for (var i = 0; i < 60; i++) { var a = i * .7f; var r = i * .02f; var at = spot.At + new P3(r * MathF.Sin(a), 0f, r * MathF.Cos(a)); if (!g.Ground.Stand(at.x, at.y, at.z, out _)) continue; p.body.At = at; break; } p.holding = null; } if (dice.Next(20) == 0) g.State.coins += 300; string? One(IEnumerable<Stack> pile) { var all = pile.ToArray(); return all.Length == 0 ? null : all[dice.Next(all.Length)].id; } var load = kind == "hoist" ? g.State.hoists.First(h => h.id == spot.Id).load : null;
        var item = verb switch { "sow" => GorgeItems.Crops[dice.Next(3)].Seed, "cook" => GorgeItems.Dishes[dice.Next(4)].Id, "put" or "sell" or "load" or "eat" or "feed" => One(p.basket), "take" => One(g.State.chest), "unload" => One(load!), "drink" => GorgeItems.Coffee, "buy" => kind == "cafe" ? GorgeItems.Coffee : kind == "canteen" ? GorgeGame.Wax : GorgeItems.All.Where(i => i.Cost > 0).ElementAt(dice.Next(4)).Id, "mix" => GorgeGame.Mixes[dice.Next(5)], "swap" or "dose" => GorgeGame.Doses[dice.Next(3)], "build" => GorgeGame.Works[dice.Next(GorgeGame.Works.Length)].Id, _ => null };
        return new GorgeAct { verb = verb, target = kind == "" ? null! : spot.Id, item = item!, n = verb == "pay" ? dice.Next(1, 200) : dice.Next(1, 3) };
    }

    private const string Cut = GorgeGame.Cut, Tug = GorgeGame.Tug;

    internal static void Whole(GorgeGame g, string when)
    {
        var s = g.State; void Is(bool ok, string what) => Assert.True(ok, what + ": " + when);
        Is(s.coins >= 0, "coins below zero"); Is(s.debt.left >= 0 && s.debt.due >= 0 && s.debt.due <= s.debt.left, $"debt {s.debt.left} {s.debt.due}"); Is(s.clock >= GorgeGame.Morning && s.clock <= GorgeGame.Night + 1f, "clock " + s.clock);
        foreach (var pile in s.players.Select(p => p.basket).Append(s.chest).Append(s.other.kept).Concat(s.players.Select(p => p.kept)).Concat(s.hoists.Select(h => h.load))) { Is(pile.All(x => x.n > 0 && GorgeItems.Of(x.id) != null), "a pile holds nothing or something unknown"); Is(pile.Select(x => x.id).Distinct().Count() == pile.Count, "the same thing twice in a pile"); }
        foreach (var p in s.players)
        {
            var b = p.body; Is(!float.IsNaN(b.x + b.y + b.z + b.yaw + b.breath + b.along + b.rise + b.vx + b.vz), p.key + " is nowhere"); Is(b.breath is >= 0f and <= 100.01f, "breath " + b.breath); Is(b.loss.All(l => l is >= 0f and <= 1f), "loss"); Is(GorgeItems.Weight(p.basket) <= g.Room, $"{p.key} carries {GorgeItems.Weight(p.basket)}"); Is(p.water is >= 0 and <= GorgeGame.CanHolds, "water");
            Is(GorgeItems.Count(p.basket, GorgeItems.Parcel) == s.parcels.Count(x => x.by == p.key), $"{p.key} carries {GorgeItems.Count(p.basket, GorgeItems.Parcel)} parcels and owes {s.parcels.Count(x => x.by == p.key)}"); Is(GorgeItems.Count(p.basket, GorgeItems.Box) == (s.hunt.by == p.key ? 1 : 0), p.key + " and the closed box");
            if (!p.here) continue; if (b.mode == Mode.Walk) Is(g.Ground.Stand(b.x, b.y, b.z, out _), $"{p.key} stands on nothing at {b.At}"); if (b.mode == Mode.Climb) Is(g.Place.Climb(b.on) is { } c && g.Ground.There(c.Shift, c.Variant), p.key + " hangs on nothing"); if (b.mode == Mode.Ride) Is(g.Place.Car(b.on) != null, p.key + " rides nothing"); if (b.mode == Mode.Air) Is(b.y > -206f - GorgeAir.TooFar - 1f && b.top - b.y <= GorgeAir.TooFar + 1f, $"{p.key} falls for ever at {b.At}"); if (p.holding != null) Is(g.Place.Climb(p.holding) is { } r && g.Ground.There(r.Shift, r.Variant), p.key + " holds nothing");
        }
        Is(s.foes.Count < 40, s.foes.Count + " foes"); foreach (var f in s.foes) Is(!float.IsNaN(f.at.x + f.at.y + f.at.z + f.yaw) && g.Ground.Stand(f.at.x, f.at.y, f.at.z, out _), $"a {f.kind} that {f.act}s stands on nothing at {f.at}");
        foreach (var b in s.beds) Is(b.days >= 0 && (b.crop != null || b.days == 0), "a bed without a crop grows"); foreach (var f in s.finds) Is(g.Place.Spot(f.spot) != null, "a find lies nowhere"); Is(s.finds.Select(f => f.spot).Distinct().Count() == s.finds.Count, "two finds on one spot");
    }
}
