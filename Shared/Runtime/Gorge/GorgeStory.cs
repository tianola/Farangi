using System;
using System.Linq;

namespace StorybookFarm.Gorge
{
    /// <summary>A note in the basket or a call. It waits at its place once its time has come, and is told once.</summary>
    public sealed class StoryBeat { public string Id, At; public int Day, Layer; public string After; public Func<GorgeState, bool> If; }

    public static class GorgeStory
    {
        // Text lives in GorgeText under "note." and "call."
        public static readonly StoryBeat[] Beats =
        {
            new StoryBeat { Id = "rope", At = "phone0" }, new StoryBeat { Id = "argyro1", At = "basket" }, new StoryBeat { Id = "argyro2", At = "basket", Day = 2, After = "argyro1" }, new StoryBeat { Id = "fronts", At = "phone1", Layer = 1 },
            new StoryBeat { Id = "argyro3", At = "basket", Layer = 2, After = "argyro2" }, new StoryBeat { Id = "count", At = "phone2", Layer = 2 }, new StoryBeat { Id = "stolen", At = "basket", After = "argyro1", If = s => s.Has("stolen") },
            new StoryBeat { Id = "argyro4", At = "basket", Day = 4, Layer = 2, After = "argyro3" }, new StoryBeat { Id = "again", At = "phone0", Day = 3, Layer = 2, After = "count" }, new StoryBeat { Id = "free", At = "phone0", If = s => s.Has("free") }
        };
    }

    public sealed partial class GorgeGame
    {
        public StoryBeat Waiting(string place) => GorgeStory.Beats.FirstOrDefault(b => b.At == place && !State.notes.Contains(b.Id) && State.day >= b.Day && (b.After == null || State.notes.Contains(b.After)) && (b.Layer == 0 || State.players.Any(p => GorgePlace.LayerAt(p.deepest) >= b.Layer)) && (b.If == null || b.If(State)));

        private GorgeReply Read(PlayerState p, string target) { if (At(p, target, "notes") == null) return GorgeReply.No("no.far"); var b = Waiting(target); if (b == null) return GorgeReply.No("no.note"); State.notes.Add(b.Id); return GorgeReply.Yes("note." + b.Id); }

        // Somebody always answers. Without news they only say the old lines.
        private GorgeReply Answer(PlayerState p, string target) { if (At(p, target, "phone") == null) return GorgeReply.No("no.far"); var b = Waiting(target); if (b == null) return GorgeReply.Yes("call.old" + State.Roll(4)); State.notes.Add(b.Id); return GorgeReply.Yes("call." + b.Id); }
    }
}
