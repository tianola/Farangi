using System;
using System.Linq;

namespace StorybookFarm.Gorge
{
    /// <summary>A note in the basket or a call. It waits at its place once its time has come, and is told once.</summary>
    public sealed class StoryBeat { public string Id, At; public int Day, Layer; public string After; public Func<GorgeState, bool> If; }

    public static class GorgeStory
    {
        // Text lives in GorgeText under "note." and "call." Here are those of the farm and of the basket in the town; what waits further down is told by its level.
        private static readonly StoryBeat[] Own =
        {
            new StoryBeat { Id = "rope", At = "phone0" }, new StoryBeat { Id = "argyro1", At = "basket" }, new StoryBeat { Id = "argyro2", At = "basket", Day = 2, After = "argyro1" }, new StoryBeat { Id = "argyro3", At = "basket", Layer = 2, After = "argyro2" },
            new StoryBeat { Id = "stolen", At = "basket", After = "argyro1", If = s => s.Has("stolen") }, new StoryBeat { Id = "box", At = "basket", Day = 3, After = "argyro1", If = s => s.Has("box") }, new StoryBeat { Id = "argyro4", At = "basket", Day = 4, Layer = 2, After = "argyro3" }, new StoryBeat { Id = "again", At = "phone0", Day = 3, Layer = 2, After = "count" },
            new StoryBeat { Id = "free", At = "phone0", If = s => s.Has("free") }, new StoryBeat { Id = "argyro5", At = "basket", Layer = 3, After = "argyro3" }, new StoryBeat { Id = "argyro6", At = "basket", Layer = 4, After = "argyro5" }, new StoryBeat { Id = "doubled", At = "basket", After = "argyro1", If = s => s.Has("doubled") },
            new StoryBeat { Id = "argyro7", At = "basket", Layer = 5, After = "argyro6" }, new StoryBeat { Id = "lamp", At = "basket", If = s => s.Has("lamp") }, new StoryBeat { Id = "cut", At = "basket", If = s => s.Has("end.cut") }, new StoryBeat { Id = "tug", At = "basket", If = s => s.Has("end.tug") },
            new StoryBeat { Id = "hum", At = "basket", Layer = 2, After = "argyro3" }, new StoryBeat { Id = "after", At = "basket", After = "argyro1", If = s => s.Has("after") }, new StoryBeat { Id = "twin", At = "basket", After = "argyro1", If = s => s.Has("twin.farm") }, new StoryBeat { Id = "pulled", At = "basket", If = s => s.Has("heart.pull") },
            new StoryBeat { Id = "tuned", At = "basket", If = s => s.Has("heart.tune") }, new StoryBeat { Id = "names", At = "basket", After = "argyro1" }, new StoryBeat { Id = "names2", At = "basket", After = "names", If = s => s.Has("back.tailor") }, new StoryBeat { Id = "names6", At = "basket", After = "names", If = s => GorgeGame.Forgotten.All(w => s.Has("back." + w)) }
        };
        public static readonly StoryBeat[] Beats = Own.Concat(GorgeLevels.All.SelectMany(l => l.Beats)).ToArray();
    }

    public sealed partial class GorgeGame
    {
        public StoryBeat Waiting(string place) => GorgeStory.Beats.FirstOrDefault(b => b.At == place && !State.notes.Contains(b.Id) && State.day >= b.Day && (b.After == null || State.notes.Contains(b.After)) && (b.Layer == 0 || State.players.Any(p => p.far >= b.Layer)) && (b.If == null || b.If(State)));

        private GorgeReply Read(PlayerState p, string target) { if (At(p, target, "notes") == null) return GorgeReply.No("no.far"); var b = Waiting(target); if (b == null) return GorgeReply.No("no.note"); State.notes.Add(b.Id); return GorgeReply.Yes("note." + b.Id); }

        // Somebody always answers. Without news they only say the old lines.
        private GorgeReply Answer(PlayerState p, string target) { if (At(p, target, "phone") == null) return GorgeReply.No("no.far"); var b = Waiting(target); if (b == null) return GorgeReply.Yes("call.old" + State.Roll(4)); State.notes.Add(b.Id); return GorgeReply.Yes("call." + b.Id); }
    }
}
