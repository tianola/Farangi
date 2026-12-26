using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Turns what the host says has happened into ripples. It decides nothing: the rules decided, and this only spreads it.
    /// </summary>
    public sealed class GorgeMagic
    {
        public const float SoundPace = 14f, Held = .35f; // metres a second; the breath a hidden thing takes before it answers
        public readonly GorgeRipples Ripples;
        public readonly GorgeThreads Threads = new GorgeThreads();
        private readonly Dictionary<string, P3> _whistled = new Dictionary<string, P3>();

        public GorgeMagic(int room = GorgeRipples.Full) => Ripples = new GorgeRipples(room);

        public void Hear(GorgeEvent e, float now)
        {
            switch (e.kind)
            {
                case "whistle":
                    if (e.who != null) _whistled[e.who] = e.at;
                    Send(e.at, now, SoundPace, 1f, GorgeGame.WhistleFar, GorgeMatter.Sound, true);
                    break;
                case "echo":
                    // It answers when the whistle has reached it, so the distance is something one hears and sees.
                    var there = e.who != null && _whistled.TryGetValue(e.who, out var from) ? (e.at - from).Length / SoundPace : 0f;
                    Send(e.at, now + there + Held, SoundPace, .8f, GorgeGame.WhistleFar, GorgeMatter.Sound, true);
                    Threads.Answered(e.at, now + there + Held); // the thread of what answered lights when the sound arrives there
                    break;
                case "voice": Send(e.at, now, SoundPace, .5f, 16f, GorgeMatter.Sound, false); break;
                case "loud": Send(e.at, now, SoundPace, .45f, 12f, GorgeMatter.Sound, e.who != null); break;
                case "land": Send(e.at, now, 7f, .5f, 4f, GorgeMatter.Breath, true); break;
                case "breathed": Send(e.at, now, 3f, .6f, 5f, GorgeMatter.Breath, true); break;
                case "masked": Send(e.at, now, 9f, .6f, 9f, GorgeMatter.Face, true); break;
                case "slam": Send(e.at, now, 16f, 1f, 18f, GorgeMatter.Rhythm, false); break;
                case "ring": Send(e.at, now, 8f, .9f, 14f, GorgeMatter.Rhythm, false); break;
                case "wave": Send(e.at, now, 18f, 1f, 30f, GorgeMatter.Rhythm, false); break;
                case "giantDown": Send(e.at, now, 12f, 1f, 30f, GorgeMatter.Breath, false); break;
                case "uncover": Send(e.at, now, 5f, .8f, 10f, GorgeMatter.Light, true); break;
                case "back": Send(e.at, now, 4f, 1f, 24f, GorgeMatter.Name, false); break;
                case "backAgain": Send(e.at, now, 6f, .9f, 12f, GorgeMatter.Colour, true); break;
            }
        }

        private void Send(P3 at, float born, float speed, float strength, float reach, GorgeMatter matter, bool own) =>
            Ripples.Add(new GorgeRipple { At = at, Born = born, Speed = speed, Strength = strength, Reach = reach, Matter = matter, Own = own });
    }
}
