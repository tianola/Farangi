#nullable enable
using System.Text.Json.Serialization;

namespace StorybookFarm.Server;

// What the sample adds to the save. Every type is immutable and additive: a farm saved before the
// sample reads as one whose story has not started.
public sealed record DebtData
{
    public int Total { get; init; }
    public int Due { get; init; }
    public int Paid { get; init; }
    public int DueDay { get; init; }
    public int DueHour { get; init; }
    public bool Extended { get; init; }
    public int[] TaggedPlots { get; init; } = Array.Empty<int>();
}

public sealed record StoryData
{
    // Empty until somebody opens the letter.
    public string Beat { get; init; } = string.Empty;
    public string DreamId { get; init; } = string.Empty;
    // Facts the story checks in any order, such as crates sold or parcels delivered.
    public Dictionary<string, int> Counts { get; init; } = new(StringComparer.Ordinal);
}

public sealed record BagData
{
    [JsonRequired] public string Id { get; init; } = string.Empty;
    public float X { get; init; }
    public float Z { get; init; }
    public int Coins { get; init; }
    public long GoneAtUnixMs { get; init; }
}

// The farm's one pickup. It belongs to no profile, unlike ProfileData.Vehicle.
public sealed record PickupData
{
    public float X { get; init; }
    public float Z { get; init; }
    public float Yaw { get; init; }
    public float Fuel { get; init; } = 100f;
    public float Health { get; init; } = 100f;
    public int Crates { get; init; }
    // The soil quality behind the loaded crates, as FarmData.HarvestPoints is for the barn.
    public int CratePoints { get; init; }
}

public sealed record DogData
{
    public int FedDays { get; init; }
    public int LastFedDay { get; init; } = -1;
    public bool Home { get; init; }
}

public sealed record StallData
{
    public int Crates { get; init; }
    public int CratePoints { get; init; }
    public int Coins { get; init; }
}

public sealed record RecordData
{
    [JsonRequired] public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public int Ms { get; init; }
}

public sealed record ParcelData
{
    [JsonRequired] public string Id { get; init; } = string.Empty;
    public float X { get; init; }
    public float Z { get; init; }
    public int Pay { get; init; }
    public long DueAtUnixMs { get; init; }
    public int Hits { get; init; }
    public bool Done { get; init; }
}

public sealed record JobData
{
    [JsonRequired] public string Id { get; init; } = string.Empty;
    public string Kind { get; init; } = string.Empty;
    public ParcelData[] Parcels { get; init; } = Array.Empty<ParcelData>();
}

public sealed record MedalData
{
    [JsonRequired] public string Id { get; init; } = string.Empty;
    public int Level { get; init; }
    public int BestMs { get; init; }
}
