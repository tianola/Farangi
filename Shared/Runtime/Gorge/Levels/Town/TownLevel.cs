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

        public override void Map(GorgePlace p) { TownPlace.Build(p); TownRig.Build(p); TownWorks.Build(p); TownBreath.Build(p); TownTable.Build(p, TownPlace.TableX, TownPlace.TableY, TownPlace.TableZ); }
        public override float Push(GorgeGame g, Grip grip, GripState now) => TownRig.Push(g, grip, now) + TownWorks.Push(g, grip);
        public override void Step(GorgeGame g) { TownRig.Step(g); TownBreath.Step(g); TownTable.Step(g); TownWorks.Step(g); }
        public override void Dawn(GorgeGame g) { TownBreath.Drop(g); TownTable.Dawn(g); TownWorks.Dawn(g); }
        public override GorgeOffer Offer(GorgeGame g, PlayerState p, Spot s) => TownTable.Offer(g, p, s) ?? TownWorks.Offer(g, p, s) ?? TownBreath.Offer(g, p, s);
        public override GorgeReply? Act(GorgeGame g, PlayerState p, GorgeAct a) => TownTable.Act(g, p, a) ?? TownWorks.Act(g, p, a) ?? TownBreath.Act(g, p, a);

        public override void Words(IDictionary<string, string> into)
        {
            into["do.takeJar"] = "Πάρε το γυάλινο βαρίδι"; into["do.holdJar"] = "Κράτα το βάζο στο άνοιγμα"; into["do.hangJar"] = "Κρέμασέ το στη φούσκα";
            into["do.layPlate"] = "Ακούμπα φαγητό στο έβδομο πιάτο"; into["do.sitTable"] = "Κάθισε"; into["do.takeGlass"] = "Πάρε το ποτήρι με τα δυο χέρια";
            into["no.town.nofood"] = "Το πιάτο περιμένει φαγητό από σπίτι. Δεν έχεις."; into["no.town.late"] = "Πέρασαν οι δέκα. Αύριο πάλι."; into["no.town.seat"] = "«Αυτή είναι πιασμένη», σου λένε ευγενικά.";
            into["yes.town.laid"] = "Κανείς δεν ρωτάει. Κάποιος σπρώχνει το ψωμί προς το μέρος σου."; into["yes.town.sat"] = "Η καρέκλα σε περίμενε ακριβώς στο ύψος σου."; into["yes.town.breath"] = "Το τζάμι είναι ζεστό. Η ανάσα μέσα ήξερε το όνομά σου.";
            into["do.takePlank"] = "Πάρε μια σανίδα"; into["do.layPlank"] = "Στρώσε τη σανίδα"; into["do.fillBucket"] = "Γέμισε τον τρύπιο κουβά"; into["do.hangBucket"] = "Κρέμασέ τον στο σκοινί του φρένου"; into["do.takeBucket"] = "Πάρε τον κουβά";
            into["no.town.hands"] = "Κάποιος κρατάει ήδη σανίδα."; into["no.town.enough"] = "Φτάνουν. Τώρα θέλουν δέσιμο.";
            into["yes.town.plank"] = "Βαριά, αλλά πάει."; into["yes.town.laidplank"] = "Έκατσε στη θέση της."; into["yes.town.bucket"] = "Στάζει ήδη. Μην τρέξεις."; into["yes.town.hung"] = "Το σκοινί τεντώνει. Όσο έχει νερό, το φρένο μένει λυτό.";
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
