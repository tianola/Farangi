using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>The fights belong to no place, but they need what a level has: words, ears and verbs. It has no ground, so nobody is ever in it.</summary>
    public sealed class FoesLevel : GorgeLevel
    {
        public override string Id => "foes";
        public override int Layer => 0;
        public override bool Apart => true;
        public override void Noise(GorgeGame g, P3 at, float loud, PlayerState who) { g.Hear(at, loud, who); g.Stamp(at, loud); }
        public override bool Lead(GorgeGame g, Body b, GorgeInput input, float seconds) => g.Tugs(b, input);

        public override GorgeReply? Act(GorgeGame g, PlayerState p, GorgeAct a)
        {
            switch (a.verb) { case "snatch": return g.Snatch(p); case "pull": case "wrist": return g.Pull_(p); case "soothe": return g.Soothe(p); case "fader": return g.Lower(p); case "face": return g.Face_(p); case "lift": return g.Lifts(p); case "reclaim": return g.Reclaim(p); default: return null; }
        }

        public override void Words(IDictionary<string, string> text)
        {
            text["do.snatch"] = "Άρπαξέ το"; text["do.pull"] = "Πιάσε και τράβα"; text["do.reclaim"] = "Πάρ' το πίσω"; text["no.thread"] = "Έφυγε από το χέρι σου."; text["no.pull"] = "Στέκεται γερά. Δεν έχεις από πού να πιάσεις.";
            text["part.breath"] = "την ανάσα σου"; text["part.colour.red"] = "το κόκκινό σου"; text["part.colour.yellow"] = "το κίτρινό σου"; text["part.colour.blue"] = "το μπλε σου"; text["part.sound.steps"] = "τα βήματά σου"; text["part.sound.whistle"] = "το σφύριγμά σου"; text["part.sound.voice"] = "τη φωνή σου"; text["part.sound.rhythm"] = "τον ρυθμό σου"; text["part.letter"] = "ένα γράμμα από το όνομά σου"; text["part.face"] = "το πρόσωπό σου";
            text["is.foeOver"] = "Έπεσε. Άκουσες κλαδιά να σπάνε, πολύ πιο κάτω."; text["is.foeClings"] = "Πιάστηκε από την άκρη με τα χέρια."; text["is.foeBack"] = "Ξανανέβηκε."; text["is.foeBelow"] = "Αυτός που έριξες είναι εδώ, και σε θυμάται."; text["how.swing.press"] = "Κοίτα από πού θέλεις να τον βρεις και πάτα χτύπημα: δίπλα του, στα πόδια του ή ψηλά.";
            text["do.wrist"] = "Πιάσ' το από τον καρπό"; text["do.soothe"] = "Ακούμπα τον στον ώμο"; text["do.fader"] = "Κατέβασε το ρυθμιστικό"; text["no.sliders"] = "Είναι όλα κάτω."; text["no.soothe"] = "Στέκονται ακίνητοι."; text["is.stamped"] = "Χτύπησαν όλοι μαζί το πόδι. Η μουσική ξανάρχισε."; text["is.taps"] = "Κάποιοι στην πίστα χτυπάνε το πόδι."; text["is.sliderUp"] = "Ανέβασαν ένα ρυθμιστικό."; text["is.rungFoe"] = "Το κύμα έριξε και τους δικούς τους."; text["is.drowned"] = "Σκέπασες την κόρνα. Τώρα έρχεται για σένα."; text["is.calmed"] = "Χαλάρωσε τα δάχτυλα και έφυγε.";
            text["do.face"] = "Πιάσε το πρόσωπό του"; text["no.face"] = "Δεν γονατίζει κανείς μπροστά σου."; text["do.lift"] = "Σήκωσέ τον"; text["no.lift"] = "Δεν χρειάζεται κανείς το χέρι σου."; text["is.twinKneels"] = "Γονάτισε. Πλησίασε και πιάσε του το πρόσωπο."; text["is.twinRises"] = "Κουράστηκε να περιμένει και σηκώθηκε."; text["is.faceHeld"] = "Αν το τραβήξεις, το παίρνεις πίσω. Αν το κρατήσεις λίγο και μετά ανοίξεις το χέρι, θα φύγει ελεύθερος."; text["is.twinFreed"] = "Σηκώθηκε και έφυγε με το πρόσωπό σου. Όσα κουβαλούσε θα τα βρεις στο μπαούλο."; text["is.mirrorHabit"] = "Έτσι χτυπούσες και τότε. Το περίμενε.";
            text["is.twinHome"] = "Κάποιος κάθεται στο σπίτι σου και σε περιμένει να φας."; text["is.justHere"] = "«Πάλι εσύ; Μόλις έφυγες.»"; text["is.kneel"] = "Σου κόπηκε η ανάσα. Αν σε προλάβει φίλος, σηκώνεσαι."; text["is.lifted"] = "Σε έπιασε από το χέρι και σηκώθηκες.";
            text["is.slipped"] = "Σε άκουσε πριν χτυπήσεις και έφυγε από μπροστά σου."; text["is.knock"] = "Το ξύλο κράτησε το χτύπημα."; text["is.echoed"] = "Το χτύπημά σου ξανακούστηκε από το δέντρο."; text["is.echoWhistle"] = "Κάτι σφύριξε όπως εσύ."; text["is.listensAway"] = "Γύρισε και ακούει αλλού.";
            text["is.muteRises"] = "Κάποιος σηκώθηκε από τον ύπνο του."; text["is.muteStands"] = "Στάθηκε όρθιος, σαν να μην τον άγγιξες."; text["is.muteSleeps"] = "Ησυχία. Ξανάπεσε για ύπνο."; text["is.unfaced"] = "Το πρόσωπό του έμεινε στα χέρια σου. Από κάτω ήταν κάποιος που κοιμόταν.";
            text["is.snatched"] = "Το πρόλαβες στον αέρα."; text["is.tugLost"] = "Σου ξέφυγε και πήρε λίγο ακόμα."; text["is.torn"] = "Σκίστηκε το χαρτί. Τώρα σε βλέπουν.";
        }
    }
}
