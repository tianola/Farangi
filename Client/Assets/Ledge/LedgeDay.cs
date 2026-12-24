namespace StorybookFarm.Ledge
{
    public enum LedgeStep { Wood, Coals, Fetch, Read, Brew, Load, Send, Wait, Phone, Drink, Lamp, Lower, End }

    public sealed class LedgeOrder
    {
        public string Note, Sweet, Reply; public int Sugar; public bool Own;
    }

    // What happens in the coffee house, in order. It knows nothing of the scene, so it can be tested by itself.
    public sealed class LedgeDay
    {
        public static readonly LedgeOrder[] Orders =
        {
            new LedgeOrder { Sugar = 1, Sweet = "μέτριο (μία ζάχαρη)", Note = "Έναν μέτριο, σε παρακαλώ.\nΚάνει ψύχρα εδώ απέναντι.\n\nΑργυρώ,\nτρίτο πάτωμα", Reply = "Ζεστάθηκα.\nΆναψα και το φως,\nνα βλέπεις ότι κάποιος τον ήπιε." },
            new LedgeOrder { Sugar = 0, Sweet = "σκέτο (χωρίς ζάχαρη)", Note = "Έναν σκέτο.\n\nΤο σκοινί το έδεσε κάποιος\nπριν από μένα.\nΜήπως εσύ;", Reply = "Σωστός.\nΤο κουδούνι σου δεν ακούγεται ως εδώ.\n\nΠώς ήξερα ότι χτύπησε;" },
            new LedgeOrder { Sugar = 2, Sweet = "γλυκό (δύο ζάχαρες)", Own = true, Note = "Έναν γλυκό, με δύο ζάχαρες.\n\nΜην τον στείλεις.\nΕίναι για σένα.\nΠιες τον εσύ και κοίτα απέναντι." }
        };

        public LedgeStep Step { get; private set; } = LedgeStep.Wood;
        public int Number { get; private set; }
        public int Coins { get; private set; }
        public LedgeOrder Order => Orders[Number < Orders.Length ? Number : Orders.Length - 1];

        private bool On(LedgeStep from, LedgeStep to) { if (Step != from) return false; Step = to; return true; }

        public bool FireLit() => On(LedgeStep.Wood, LedgeStep.Coals);
        public bool CoalsReady() => On(LedgeStep.Coals, LedgeStep.Fetch);
        public bool BasketHere() => On(LedgeStep.Fetch, LedgeStep.Read);
        public bool NoteRead() => On(LedgeStep.Read, LedgeStep.Brew);
        public bool Poured() => On(LedgeStep.Brew, Order.Own ? LedgeStep.Drink : LedgeStep.Load);
        public bool PouredAway() => On(LedgeStep.Load, LedgeStep.Brew) || On(LedgeStep.Drink, LedgeStep.Brew);
        public bool CupInBasket() => On(LedgeStep.Load, LedgeStep.Send);
        public bool BasketThere() => On(LedgeStep.Send, LedgeStep.Wait);

        public bool Answered()
        {
            if (Step != LedgeStep.Wait) return false;
            Coins += 2; Number++; Step = Number == 2 ? LedgeStep.Phone : LedgeStep.Fetch; return true;
        }

        public bool PhoneAnswered() => On(LedgeStep.Phone, LedgeStep.Fetch);
        public bool Drunk() => On(LedgeStep.Drink, LedgeStep.Lamp);
        public bool LampUp() => On(LedgeStep.Lamp, LedgeStep.Lower);
        public bool LampDown() => On(LedgeStep.Lower, LedgeStep.End);

        public string Goal(LedgeBrew brew, bool holdingLantern)
        {
            switch (Step)
            {
                case LedgeStep.Wood: return "Κάνει κρύο. Πάρε ένα ξύλο από τη στοίβα και ρίξ' το στη σόμπα.";
                case LedgeStep.Coals: return "Πάρε κάρβουνα από τη σόμπα με το τηγάνι και άδειασέ τα στη χόβολη, στον πάγκο.";
                case LedgeStep.Fetch: return "Χτύπησε το κουδούνι. Τράβα το καλάθι με τη μανιβέλα, στην άκρη της βεράντας.";
                case LedgeStep.Read: return "Έχει ένα σημείωμα στο καλάθι.";
                case LedgeStep.Brew:
                    if (brew.Spilled) return "Χύθηκε. Ξέπλυνε το μπρίκι στο νερό και πάμε από την αρχή.";
                    if (!brew.Water) return "Θέλουν " + Order.Sweet + ". Πάρε το μπρίκι και βάλε νερό.";
                    if (brew.Coffee == 0) return "Μία κουταλιά καφέ στο μπρίκι.";
                    if (brew.Sugar < Order.Sugar) return Order.Sugar - brew.Sugar == 1 ? "Βάλε μία ζάχαρη." : "Βάλε δύο ζάχαρες.";
                    return brew.Foam >= LedgeBrew.Good ? "Φούσκωσε. Σήκωσέ τον τώρα και σέρβιρε." : brew.Time <= 0f ? "Βάλε το μπρίκι στη χόβολη." : "Μην τον αφήσεις από τα μάτια σου. Μόλις φουσκώσει, σήκωσέ τον.";
                case LedgeStep.Load: return "Βάλε το φλιτζάνι στο καλάθι.";
                case LedgeStep.Send: return "Στείλε το καλάθι απέναντι με τη μανιβέλα.";
                case LedgeStep.Wait: return "Περίμενε. Κοίτα απέναντι.";
                case LedgeStep.Phone: return "Χτυπάει το τηλέφωνο, έξω δίπλα στην πόρτα.";
                case LedgeStep.Drink: return "Είναι δικός σου. Πιες τον έξω, με θέα απέναντι.";
                case LedgeStep.Lamp: return holdingLantern ? "Βγες στα κάγκελα και σήκωσε τη λάμπα." : "Κάποιος στέκεται απέναντι. Πάρε τη λάμπα από τον πάγκο.";
                case LedgeStep.Lower: return "Σήκωσε κι ο άλλος. Τώρα κατέβασέ την.";
                default: return string.Empty;
            }
        }
    }
}
