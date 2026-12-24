using UnityEngine;

namespace StorybookFarm.Ledge
{
    // One pot of coffee over the embers. It sulks, then rises all at once, and it forgives nobody who looks away.
    public sealed class LedgeBrew
    {
        public const float Quiet = 8f, Rise = 6f, Good = .55f;
        public bool Water, Spilled; public int Coffee, Sugar; public float Time, Foam;

        public bool Ready => Water && Coffee > 0;
        public bool Risen => Foam >= Good && !Spilled;

        public void Clear() { Water = Spilled = false; Coffee = Sugar = 0; Time = Foam = 0f; }

        // Returns true at the moment it boils over.
        public bool Tick(float seconds, float heat)
        {
            if (heat <= 0f) { if (!Spilled) Foam = Mathf.MoveTowards(Foam, Mathf.Min(Foam, Good), seconds * .02f); return false; }
            if (!Ready) { if (Water) Time += seconds * heat; return false; }
            Time += seconds * heat; if (Spilled) return false;
            var u = Mathf.Max(0f, (Time - Quiet) / Rise); Foam = u * u * (1.6f - .6f * u);
            if (Foam < 1f) return false;
            Spilled = true; Foam = .15f; return true;
        }

        public string Judge(int sugar)
        {
            if (Spilled) return "Χύθηκε. Ό,τι έμεινε είναι νερό και κατακάθι.";
            if (Sugar != sugar) return Sugar < sugar ? "Θέλει κι άλλη ζάχαρη από αυτήν που έβαλες." : "Του έβαλες πιο πολλή ζάχαρη απ' όση ζήτησε.";
            return Foam < Good ? "Δεν πρόλαβε να φουσκώσει. Δεν έχει καϊμάκι." : null;
        }
    }
}
