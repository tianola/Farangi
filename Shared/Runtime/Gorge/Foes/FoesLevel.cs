using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>The fights belong to no place, but they need what a level has: words, ears and verbs. It has no ground, so nobody is ever in it.</summary>
    public sealed class FoesLevel : GorgeLevel
    {
        public override string Id => "foes";
        public override int Layer => 0;
        public override bool Apart => true;
        public override void Noise(GorgeGame g, P3 at, float loud, PlayerState who) => g.Hear(at, loud, who);
        public override bool Lead(GorgeGame g, Body b, GorgeInput input, float seconds) => g.Tugs(b, input);

        public override GorgeReply? Act(GorgeGame g, PlayerState p, GorgeAct a)
        {
            switch (a.verb) { case "snatch": return g.Snatch(p); case "pull": return g.Pull_(p); case "reclaim": return g.Reclaim(p); default: return null; }
        }

        public override void Words(IDictionary<string, string> text)
        {
            text["do.snatch"] = "Άρπαξέ το"; text["do.pull"] = "Πιάσε και τράβα"; text["do.reclaim"] = "Πάρ' το πίσω"; text["no.thread"] = "Έφυγε από το χέρι σου."; text["no.pull"] = "Στέκεται γερά. Δεν έχεις από πού να πιάσεις.";
            text["part.breath"] = "την ανάσα σου"; text["part.colour.red"] = "το κόκκινό σου"; text["part.colour.yellow"] = "το κίτρινό σου"; text["part.colour.blue"] = "το μπλε σου"; text["part.sound.steps"] = "τα βήματά σου"; text["part.sound.whistle"] = "το σφύριγμά σου"; text["part.sound.voice"] = "τη φωνή σου"; text["part.sound.rhythm"] = "τον ρυθμό σου"; text["part.letter"] = "ένα γράμμα από το όνομά σου"; text["part.face"] = "το πρόσωπό σου";
            text["is.foeOver"] = "Έπεσε. Άκουσες κλαδιά να σπάνε, πολύ πιο κάτω."; text["is.foeClings"] = "Πιάστηκε από την άκρη με τα χέρια."; text["is.foeBack"] = "Ξανανέβηκε."; text["is.foeBelow"] = "Αυτός που έριξες είναι εδώ, και σε θυμάται."; text["how.swing.press"] = "Κοίτα από πού θέλεις να τον βρεις και πάτα χτύπημα: δίπλα του, στα πόδια του ή ψηλά.";
            text["is.snatched"] = "Το πρόλαβες στον αέρα."; text["is.tugLost"] = "Σου ξέφυγε και πήρε λίγο ακόμα."; text["is.torn"] = "Σκίστηκε το χαρτί. Τώρα σε βλέπουν.";
        }
    }
}
