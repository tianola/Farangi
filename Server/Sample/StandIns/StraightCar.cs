#nullable enable
using StorybookFarm.Protocol;
using StorybookFarm.Protocol.Sample;

namespace StorybookFarm.Server;

// Stand-in until task 1: a straight line at a fixed speed that turns on the spot.
public sealed class StraightCar : IVehicleSim
{
    private const float TopSpeed = 14f, TurnDegreesPerSecond = 110f, Radius = 1.2f;
    private const double HoldSeconds = .25;
    private readonly Queue<DriveInput> queue = new();
    private DriveInput last = new();
    private double sinceInput;

    public VehicleState State { get; private set; }

    public void Place(float x, float z, float yaw)
    {
        queue.Clear();
        last = new DriveInput();
        State = new VehicleState(x, z, yaw, 0f, 0);
    }

    public void Queue(IReadOnlyList<DriveInput> inputs)
    {
        // A resent input is one the client has not seen answered yet, so it must not run twice.
        var newest = queue.Count > 0 ? queue.Last().seq : State.AckSeq;
        foreach (var input in inputs)
        {
            if (input.seq <= newest || queue.Count >= HttpJson.MaxDriveInputs) continue;
            queue.Enqueue(input);
            newest = input.seq;
        }
    }

    public double Step(double seconds, bool driven, ISolidWorld solid)
    {
        if (!driven)
        {
            queue.Clear();
            State = State with { Velocity = 0f };
            return 0;
        }
        var ack = State.AckSeq;
        if (queue.TryDequeue(out var next)) { last = next; ack = next.seq; sinceInput = 0; }
        else if ((sinceInput += seconds) > HoldSeconds) last = new DriveInput();

        var yaw = (State.Yaw + last.steer * TurnDegreesPerSecond * (float)seconds + 360f) % 360f;
        var velocity = last.hand || last.brake > 0f ? 0f : last.throttle * TopSpeed;
        var x = State.X + MathF.Sin(yaw * MathF.PI / 180f) * velocity * (float)seconds;
        var z = State.Z + MathF.Cos(yaw * MathF.PI / 180f) * velocity * (float)seconds;
        if (solid.Blocked(x, z, Radius) && !solid.Blocked(State.X, State.Z, Radius))
        {
            State = State with { Yaw = yaw, Velocity = 0f, AckSeq = ack };
            return 0;
        }
        State = new VehicleState(x, z, yaw, velocity, ack);
        return Math.Abs(velocity) * seconds;
    }
}
