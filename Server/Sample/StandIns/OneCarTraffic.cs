#nullable enable
using StorybookFarm.Protocol;
using StorybookFarm.Protocol.Sample;

namespace StorybookFarm.Server;

// Stand-in until task 4: one car up and down the highway between the farm and the city gate.
public sealed class OneCarTraffic : ITraffic
{
    private const float Speed = 12f, LaneOffset = 2.5f;
    private static readonly RoadNode[] Route = LayoutData.Nodes
        .Where(node => node.Id == "farm" || node.Id == "gate" || node.Id.StartsWith('h')).OrderByDescending(node => node.X).ToArray();
    private readonly MoverSnapshot car = new() { id = "traffic:1", kind = "car", mode = string.Empty };
    private readonly MoverSnapshot[] movers;
    private double travelled;

    public OneCarTraffic()
    {
        movers = new[] { car };
        Put();
    }

    public IReadOnlyList<MoverSnapshot> Movers => movers;

    public void Step(SampleTick tick)
    {
        travelled += tick.Seconds * Speed;
        Put();
    }

    private void Put()
    {
        var length = 0.0;
        for (var i = 1; i < Route.Length; i++) length += Length(i);
        var along = travelled % (2 * length);
        var back = along > length;
        if (back) along = 2 * length - along;
        for (var i = 1; i < Route.Length; i++)
        {
            var leg = Length(i);
            if (along > leg && i < Route.Length - 1) { along -= leg; continue; }
            float dx = (float)((Route[i].X - Route[i - 1].X) / leg), dz = (float)((Route[i].Z - Route[i - 1].Z) / leg);
            var side = back ? -LaneOffset : LaneOffset;
            car.x = Route[i - 1].X + dx * (float)along + dz * side;
            car.z = Route[i - 1].Z + dz * (float)along - dx * side;
            car.yaw = (float)((Math.Atan2(back ? -dx : dx, back ? -dz : dz) * 180 / Math.PI + 360) % 360);
            car.speed = Speed;
            return;
        }
    }

    private static double Length(int i) =>
        Math.Sqrt(Math.Pow(Route[i].X - Route[i - 1].X, 2) + Math.Pow(Route[i].Z - Route[i - 1].Z, 2));
}
