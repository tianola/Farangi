#nullable enable
using StorybookFarm.Protocol;
using StorybookFarm.Protocol.Sample;

namespace StorybookFarm.Server;

// The sample's say in every command. It runs before the valley's own rules, for their actions too.
public sealed class SampleRules
{
    private const float ReachPickup = 3.5f;
    private const int MaxText = 64;
    private static readonly HashSet<string> NeedTarget = new(StringComparer.Ordinal)
    {
        "takeJob", "dropJob", "deliver", "pickBag", "readMessage", "pickDream", "findPlace", "startRun", "workStep"
    };
    private static readonly HashSet<string> NeedAmount = new(StringComparer.Ordinal)
    {
        "loadCrate", "sellCity", "deposit", "payDebt", "fillStall"
    };
    // Both hands are on the wheel.
    private static readonly HashSet<string> WhileDriving = new(StringComparer.Ordinal)
    {
        "dismount", "refuel", "repair", "emote", "ping", "sellCity", "loadCrate", "readMessage", "unstick", "leaveRun", "startRun"
    };

    private readonly SampleParts parts;
    private readonly ISamplePart[] asked;
    private readonly HashSet<string> actions = new(StringComparer.Ordinal) { "unstick" };

    public SampleRules(SampleParts parts)
    {
        this.parts = parts;
        asked = new ISamplePart[] { parts.Purse, parts.Jobs, parts.Debt, parts.Story, parts.Places };
        foreach (var part in asked) actions.UnionWith(part.Actions);
    }

    public bool Knows(string? action) => action is not null && actions.Contains(action);

    public string? Validate(FarmAction? request)
    {
        if (request is null || !Guid.TryParse(request.commandId, out var id) || id == Guid.Empty)
            return "A nonempty GUID commandId is required.";
        if (NeedTarget.Contains(request.action) && (string.IsNullOrWhiteSpace(request.target) || request.target.Length > MaxText))
            return "'target' is required.";
        if (NeedAmount.Contains(request.action) && request.amount < 1) return "The amount must be at least 1.";
        if (request.action is "nameFarm" or "feedDog" && (string.IsNullOrWhiteSpace(request.item) || request.item.Length > MaxText))
            return "'item' is required.";
        return null;
    }

    // Null hands the command to the valley's rules.
    public CommandOutcome? Before(FarmData current, PlayerSession session, FarmAction request,
        IReadOnlyCollection<PlayerSession> sessions, long now, out FarmData candidate)
    {
        candidate = current;
        var time = WorldClock.At(current, now);
        var turn = new SampleTurn
        {
            Farm = current.Copy(), Session = session, Sessions = sessions, Request = request, Now = now, Time = time,
            Profile = ProfileRules.Survival(current.Profiles.GetValueOrDefault(session.Name)
                ?? ProfileData.Create(session.Name, now), now, time.Season, time.Night)
        };
        // Somebody who has just collapsed is carried home by the valley's rules first.
        if (turn.Profile.Health <= 0) return Knows(request.action) ? SampleTurn.Refused("You are too weak for that.") : null;
        if (session.Drives is not null && !WhileDriving.Contains(request.action))
            return SampleTurn.Refused("Get out of the car first.");
        var outcome = request.action switch
        {
            "mount" when request.vehicle == SampleVehicles.Pickup => GetIn(turn),
            "dismount" when session.Drives is not null => GetOut(turn),
            "unstick" => Unstick(turn),
            _ => null
        };
        foreach (var part in asked)
        {
            if (outcome is not null) break;
            outcome = part.Apply(turn);
        }
        if (outcome is not { Ok: true }) return outcome;
        candidate = turn.Farm with
        {
            Profiles = new Dictionary<string, ProfileData>(turn.Farm.Profiles, StringComparer.Ordinal)
            {
                [session.Name] = turn.Profile
            },
            Revision = checked(current.Revision + 1)
        };
        return outcome;
    }

    public bool Stuck(PlayerSession session) =>
        session.InteriorId is null && parts.Solid.Blocked(session.X, session.Z, WorldCollision.PlayerClearance);

    private CommandOutcome GetIn(SampleTurn turn)
    {
        if (turn.Session.Drives is not null) return SampleTurn.Refused("You are already driving.");
        if (turn.Session.InteriorId is not null) return SampleTurn.Refused("You are indoors. Step outside to do that.");
        if (turn.Sessions.Any(other => other.Drives == SampleVehicles.Pickup))
            return SampleTurn.Refused("Somebody else is driving the pickup.");
        var car = parts.Vehicle.State;
        if (GameWorld.Distance(turn.Session.X, turn.Session.Z, car.X, car.Z) > ReachPickup)
            return SampleTurn.Refused("Walk up to the pickup first.");
        turn.Session.Drives = SampleVehicles.Pickup;
        turn.Session.TransportMounted = false;
        turn.Profile = turn.Profile with { Mounted = false };
        return turn.Done("You got into the pickup.");
    }

    private CommandOutcome GetOut(SampleTurn turn)
    {
        turn.Farm = turn.Farm with { Pickup = SampleSim.Parked(turn.Farm.Pickup, parts.Vehicle.State) };
        turn.Session.Drives = null;
        StepOut(turn.Session);
        return turn.Done("You got out of the pickup.");
    }

    private CommandOutcome Unstick(SampleTurn turn)
    {
        if (!Stuck(turn.Session)) return SampleTurn.Refused("You are not stuck.");
        StepOut(turn.Session);
        return turn.Done("You are free again.");
    }

    // The nearest free ground, looking a little further each time around.
    private void StepOut(PlayerSession session)
    {
        for (var reach = 1.6f; reach < 40f; reach += .8f)
            for (var turnDegrees = 0; turnDegrees < 360; turnDegrees += 30)
            {
                var angle = (session.Yaw - 90f + turnDegrees) * MathF.PI / 180f;
                var x = session.X + MathF.Sin(angle) * reach;
                var z = session.Z + MathF.Cos(angle) * reach;
                if (parts.Solid.Blocked(x, z, WorldCollision.PlayerClearance)) continue;
                session.Place(x, z, session.Yaw);
                return;
            }
    }
}
