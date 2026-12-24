using System;

namespace StorybookFarm.Protocol
{
    // The wire shapes of the 15-minute sample. JsonUtility fills a missing class with an empty one,
    // so each view has a field that is zero or empty when there is nothing to show.

    [Serializable]
    public sealed class DriveInput
    {
        public int seq;
        public float throttle;
        public float steer;
        public float brake;
        public bool hand;
    }

    [Serializable]
    public sealed class MoverSnapshot
    {
        public string id;
        public string kind;
        public float x;
        public float z;
        public float yaw;
        public float speed;
        public string mode;
    }

    [Serializable]
    public sealed class BagSnapshot
    {
        public string id;
        public float x;
        public float z;
        public int coins;
        public long goneAtUnixMs;
    }

    // Nothing is owed while total is 0.
    [Serializable]
    public sealed class DebtSnapshot
    {
        public int total;
        public int due;
        public int paid;
        public int dueDay;
        public int dueHour;
        public bool extended;
        public int[] taggedPlots;
    }

    // The story has not started while beat is empty. The ids are looked up in the client's texts.
    [Serializable]
    public sealed class StorySnapshot
    {
        public string beat;
        public string nowId;
        public int nowCount;
        public int nowGoal;
        public string todayId;
        public string dreamId;
        public string lineId;
        public bool clockHeld;
    }

    [Serializable]
    public sealed class OfferSnapshot
    {
        public string id;
        public string kind;
        public int pay;
        public int seconds;
        public int untilHour;
    }

    [Serializable]
    public sealed class DogSnapshot
    {
        public int day;
        public bool home;
    }

    [Serializable]
    public sealed class StallSnapshot
    {
        public int crates;
        public int coins;
    }

    [Serializable]
    public sealed class RecordSnapshot
    {
        public string id;
        public string name;
        public int ms;
    }

    public static class ChaseModes
    {
        public const string Seen = "seen", Search = "search", Arrested = "arrested";
    }

    // Nobody is after the player while mode is empty.
    [Serializable]
    public sealed class ChaseSnapshot
    {
        public string mode;
        public bool seen;
        public int searchLeft;
        public float arrest;
    }

    [Serializable]
    public sealed class ParcelSnapshot
    {
        public string id;
        public float x;
        public float z;
        public int pay;
        public int secondsLeft;
        public int hits;
        public bool done;
    }

    [Serializable]
    public sealed class JobSnapshot
    {
        public string id;
        public string kind;
        public ParcelSnapshot[] parcels;
    }

    [Serializable]
    public sealed class MessageSnapshot
    {
        public string id;
        public string textId;
        public bool read;
    }

    [Serializable]
    public sealed class RunSnapshot
    {
        public string id;
        public long startedUnixMs;
        public int next;
        public int points;
    }

    [Serializable]
    public sealed class MedalSnapshot
    {
        public string id;
        public int level;
        public int bestMs;
    }

    [Serializable]
    public sealed class WorkSnapshot
    {
        public string id;
        public int step;
        public float bandAt;
    }

    public static class SampleVehicles
    {
        public const string Pickup = "farmPickup", Motorcycle = "farmMotorcycle";
    }
}
