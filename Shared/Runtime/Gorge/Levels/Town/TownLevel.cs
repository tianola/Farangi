using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>The hanging town. It keeps the breath of everybody who no longer dares to climb.</summary>
    public sealed class TownLevel : GorgeLevel, IGorgeFights
    {
        public override string Id => "town";
        public GorgeArena Arena { get; } = new TownArena();
        public override void Noise(GorgeGame g, P3 at, float loud, PlayerState who) => TownWheezer.Hear(g, at, loud);
        public override int Layer => 1;

        public override void Map(GorgePlace p) { TownPlace.Build(p); TownRig.Build(p); TownBreath.Build(p); }
        public override float Push(GorgeGame g, Grip grip, GripState now) => TownRig.Push(g, grip, now);
        public override void Step(GorgeGame g) { TownRig.Step(g); TownBreath.Step(g); }
        public override void Dawn(GorgeGame g) => TownBreath.Drop(g);
        public override GorgeOffer Offer(GorgeGame g, PlayerState p, Spot s) => TownBreath.Offer(g, p, s);
        public override GorgeReply? Act(GorgeGame g, PlayerState p, GorgeAct a) => TownBreath.Act(g, p, a);

        public override void Words(IDictionary<string, string> into)
        {
            into["do.takeJar"] = "Πάρε το γυάλινο βαρίδι"; into["do.holdJar"] = "Κράτα το βάζο στο άνοιγμα"; into["do.hangJar"] = "Κρέμασέ το στη φούσκα";
            into["no.town.early"] = "Πριν τις δέκα τα σπίτια δεν ανασαίνουν αρκετά βαθιά."; into["no.town.taken"] = "Το κρατάει άλλος.";
            into["no.town.thin"] = "Είναι ακόμα βαρύ. Θέλει ανάσα από έξι σπίτια."; into["no.town.shut"] = "Το πατζούρι είναι κλειστό."; into["no.town.inhale"] = "Τώρα εισπνέει. Περίμενε να φυσήξει.";
            into["yes.town.jar"] = "Κρέμεται από το χέρι σου. Περπάτα ήσυχα."; into["yes.town.gathered"] = "Το τζάμι θάμπωσε από μέσα."; into["yes.town.lighter"] = "Η φούσκα ελαφραίνει και σηκώνεται.";
        }

        // Gates the town owns. A save that has already been deeper than the hatch finds everything mended.
        public override IEnumerable<Trial> Trials => new[]
        {
            Gate("town.bridge", new P3(-39f, -22f, 7f)),
            Gate("town.plank", new P3(-16.5f, -11.9f, 1.9f)),
            Gate("town.hatch", new P3(-3f, -34f, 6.2f))
        };

        private static Trial Gate(string id, P3 at) => new Trial
        {
            Id = id, Gate = id, Below = -44f,
            Steps = new[] { new TrialStep { Id = "done", At = at, Done = g => g.State.Has(id + ".done") } }
        };

        public override IEnumerable<StoryBeat> Beats => new[]
        {
            new StoryBeat { Id = "fronts", At = "phone1", Layer = 1 }
        };
    }
}
