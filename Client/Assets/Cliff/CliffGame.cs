using System;
using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Cliff
{
    public struct Offer { public string Text; public Action Act; public Vector3 At; }
    public struct Goal { public string Text; public Vector3? At; }

    // One rough day to be played alone: harvest, deliver downwards, an evening choice, pay, build, sleep.
    public sealed class CliffGame : MonoBehaviour
    {
        public CliffDay Day { get; private set; }
        public CliffWorld World { get; private set; }
        public CliffTruck Truck { get; private set; }
        public CliffPatrol Patrol { get; private set; }
        public CliffPlayer Player { get; private set; }
        public CliffHud Hud { get; private set; }
        public Offer Offered { get; private set; }
        public Goal Next { get; private set; }
        public bool BoxLoaded { get; private set; }
        public int RushLevel { get; private set; }
        public bool Riding => rideTo >= 0 && inCabin;
        public event Action<string> Happened;

        private static readonly string[] Roads = { "στον πάνω δρόμο", "στον μεσαίο δρόμο", "στον βαθύ δρόμο", "στον πάτο" };
        private Camera eye; private Light sun; private CliffCrowd crowd; private CliffSound sound; private CliffBot bot;
        private readonly List<(Material material, Color colour)> coloured = new List<(Material, Color)>();
        private int cabin, rideTo = -1; private float ride; private bool inCabin; private Vector3 rideOffset;
        private bool started, paused, ringSaid, warned, lateSaid; private int chases; private float boxFrom, sensitivity = 1f, dark = 1f, depth; private int deepest;
        private const string Controls = "Περπάτημα W A S D, τρέξιμο Shift, άλμα Space, κοιτάς με το ποντίκι\nΚάνεις κάτι με το E, μπαίνεις και βγαίνεις από το αγροτικό με το F\nΣτο αγροτικό: W γκάζι, S φρένο και όπισθεν, Space χειρόφρενο, R γυρίζεις επί τόπου\nΚάμερα V, παύση Esc, ταχύτητα ποντικιού με + και -";

        private void Start()
        {
            Application.targetFrameRate = 120; QualitySettings.vSyncCount = 1; Time.maximumDeltaTime = .1f;
            Day = new CliffDay(); World = new CliffWorld(transform);
            eye = new GameObject("Eyes", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>(); eye.nearClipPlane = .08f; eye.farClipPlane = 420f; eye.clearFlags = CameraClearFlags.SolidColor;
            sun = new GameObject("Sky light").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = .75f; sun.transform.rotation = Quaternion.Euler(62f, 25f, 0f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            foreach (var material in new[] { World.Wood, World.Leaf, World.Crop, World.Soil, World.Red, World.Glow, World.Screen }) coloured.Add((material, material.GetColor("_BaseColor")));
            Truck = CliffTruck.Make(World); Patrol = CliffPatrol.Make(World, Truck); crowd = CliffCrowd.Make(World); Player = CliffPlayer.Make(World, eye); Hud = new CliffHud();
            sound = new CliffSound(eye.transform, Truck.transform, Patrol.transform, transform);
            Truck.Hit += force => { sound.Hit(force); if (force < CliffTruck.HardHit) return; Day.Knock(); if (Day.ParcelsTaken && !Day.ParcelsDone && !Day.Net) Hud.Say("Δυνατό χτύπημα. Στα τρία, τα δέματα πληρώνονται μισά.", 3f); };
            Player.Stepped += sound.Step; crowd.Fell += _ => { sound.Hit(3f); Hud.Say("Ήταν χαρτόνι.", 2f); };
            Wake(); bot = CliffBot.FromCommandLine(this); CliffKeys.FromCommandLine(this);
            Hud.Ask("Γκρεμόπολη: η πρώτη μέρα", "Πρόχειρη δοκιμή με γκρι σχήματα. Κοιτάμε αν τραβάει η μέρα, όχι αν είναι όμορφη.\n\n" + Controls, new[] { "Ξύπνα" }, _ => { started = true; sound.Ui(); });
        }

        private void Wake()
        {
            Truck.Park(CliffRoad.Street(0, 64.5f), 1.2f); Truck.GateOpen = Day.BottomOpen; World.Gate.SetActive(!Day.BottomOpen); Truck.Better = Day.Tyres;
            if (Player.Driving) Player.GetOut(CliffWorld.WakePlace, 180f); Player.Put(CliffWorld.WakePlace, 330f);
            BoxLoaded = ringSaid = warned = lateSaid = false; chases = 0; cabin = 0; rideTo = -1; World.Cabin.position = CliffWorld.CabinAt(0); Patrol.End();
        }

        private void Tell(string what) { Happened?.Invoke(what); }

        private void Update()
        {
            var dt = Time.deltaTime; var input = bot != null ? bot.Read() : CliffInput.Read(sensitivity);
            if (input.Faster || input.Slower) { sensitivity = Mathf.Clamp(sensitivity * (input.Faster ? 1.2f : 1f / 1.2f), .2f, 5f); Hud.Say("Ταχύτητα ποντικιού " + Mathf.RoundToInt(sensitivity * 100f) + "%", 2f); }
            Cursor.lockState = bot != null ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = false;
            var open = Hud.Open;
            if (open && paused && input.Menu) { paused = false; Hud.Close(); }
            else if (open) Hud.Answer(input);
            else if (input.Menu) Pause();
            var act = !open && !Hud.Open;
            if (!act) { input = default; Truck.Throttle = Truck.Steer = 0f; Truck.Handbrake = true; }
            Time.timeScale = Hud.Open && bot == null ? 0f : bot != null ? bot.Speed : 1f;
            if (started && act) Day.Tick(dt, Patrol.State != Chase.Quiet);
            Cable(dt);
            if (Player.Driving) { if (act) { Truck.Throttle = input.Move.y; Truck.Steer = input.Move.x; Truck.Handbrake = input.Brake; } }
            else if (Truck.Handbrake == false) { Truck.Throttle = Truck.Steer = 0f; Truck.Handbrake = true; }
            if (!Player.Driving && act && !Riding && Player.Move(input, dt)) Hud.Say("Έπεσες. Κάποιος σε ανέβασε και έφυγε πριν τον δεις.");
            if (input.View) { if (Player.Driving) Player.CarClose = !Player.CarClose; else Player.Close = !Player.Close; }
            if (act) Act(input);
            Night(); Look(dt); Player.Look(input, dt); eye.transform.rotation *= Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * .35f) * depth * depth * 2.2f);
            crowd.Tick(eye, Player.Place, Player.transform.eulerAngles.y, Player.Driving, Truck.transform.position, dt); Show(dt);
        }

        private void Pause() { paused = true; Hud.Ask("Παύση", Controls, new[] { "Συνέχεια", "Βάλε με πίσω στον δρόμο", "Κλείσε το παιχνίδι" }, pick =>
        {
            paused = false; if (pick == 3) Application.Quit();
            if (pick != 2) return;
            if (Player.Driving) Truck.Park(Truck.Along, 0f, Truck.Facing < 0f);
            else { rideTo = -1; Player.Put(CliffRoad.At(CliffRoad.Nearest(Player.Place, out _)) + Vector3.up * .2f, Player.Yaw); }
        }); }

        private void Act(CliffInput input)
        {
            if (input.Turn && Player.Driving)
            {
                if (Patrol.State == Chase.Seen) Hud.Say("Όχι τώρα, σε βλέπουν. Στρίψε με το χειρόφρενο.", 3f);
                else if (Mathf.Abs(Truck.Speed) > 4f) Hud.Say("Κόψε πρώτα ταχύτητα.", 2f);
                else Truck.Park(Truck.Along, Truck.Side, Truck.Facing > 0f);
            }
            if (input.Car)
            {
                if (Player.Driving)
                {
                    if (Mathf.Abs(Truck.Speed) > 2.5f) Hud.Say("Σταμάτα πρώτα.", 2f); else Leave();
                }
                else if (!Riding && Near(Truck.transform.position, 3.6f))
                {
                    if (Day.HandCrate) Hud.Say("Φόρτωσε πρώτα το καφάσι στην καρότσα.", 3f); else { Player.SitDown(Truck); sound.Ui(); }
                }
            }
            Offered = Find();
            if (input.Use && Offered.Act != null) { var act = Offered.Act; Offered = default; act(); }
            else if (input.Other && inCabin && rideTo < 0 && cabin == 1) Ride(0);
        }

        private void Leave()
        {
            var bore = CliffRoad.Tunnel(Truck.Along); float low = bore < 0f ? bore - 2.5f : -3.6f, high = CliffRoad.InTunnel(Truck.Along, Truck.Side) ? bore + 2.5f : 3.4f;
            foreach (var way in new[] { -Truck.Facing, Truck.Facing })
            {
                var side = Truck.Side + way * 1.75f; if (side < low || side > high) continue;
                var place = CliffRoad.At(Truck.Along, side) + Vector3.up * .15f; if (Physics.CheckCapsule(place + Vector3.up * .4f, place + Vector3.up * 1.4f, .28f, ~(1 << 2))) continue;
                Player.GetOut(place, Truck.transform.eulerAngles.y); return;
            }
            Player.GetOut(CliffRoad.At(Truck.Along - Truck.Facing * 3.4f, Mathf.Clamp(Truck.Side, -2f, 2f)) + Vector3.up * .15f, Truck.transform.eulerAngles.y);
        }

        private bool Near(Vector3 place, float reach) { var off = Player.Place - place; return Mathf.Abs(off.y) < 2.6f && new Vector2(off.x, off.z).magnitude < reach; }

        private Offer Find()
        {
            var best = default(Offer); var least = float.MaxValue;
            void Try(Vector3 at, float reach, string text, Action act, bool fromCar = false)
            {
                if (Player.Driving && (!fromCar || Mathf.Abs(Truck.Speed) > 2f)) return;
                var far = (Player.Place - at).magnitude; if (!Near(at, Player.Driving ? 7.5f : reach) || far >= least) return;
                least = far; best = new Offer { Text = text, Act = act, At = at };
            }
            if (Riding) return best;
            var free = Patrol.State != Chase.Seen;
            if (inCabin && rideTo < 0)
            {
                if (cabin == 0) Try(World.Cabin.position, 3f, "Κατέβα στον μεσαίο δρόμο", () => Ride(1));
                else if (cabin == 1) Try(World.Cabin.position, 3f, "Κατέβα στον βαθύ δρόμο      " + CliffHud.Key("Q") + "Ανέβα", () => Ride(2));
                else Try(World.Cabin.position, 3f, "Ανέβα στον μεσαίο δρόμο", () => Ride(1));
                return best;
            }
            for (var level = 0; level < 3; level++) if (cabin != level && rideTo < 0) { var to = level; Try(CliffWorld.CabinAt(level) + Vector3.left * 3f, 2.4f, "Κάλεσε το τελεφερίκ", () => { rideTo = to; ride = 0f; sound.Ui(); }); }
            Try(CliffWorld.Letter, 2.2f, "Διάβασε το γράμμα", Letter);
            for (var i = 0; i < Day.Beds.Count; i++)
            {
                var bed = i;
                if (Day.HandCrate) break;
                if (Day.Beds[i] == BedState.Ripe) Try(CliffWorld.Bed(i), 2.1f, "Μάζεψε ένα καφάσι", () => { if (Day.Harvest(bed)) { sound.Step(); Tell("harvest"); } });
                else if (Day.Beds[i] == BedState.Empty) Try(CliffWorld.Bed(i), 1.7f, "Φύτεψε για αύριο", () => { if (Day.Plant(bed)) { sound.Step(); Tell("plant"); } });
            }
            if (Day.HandCrate && Day.TruckCrates < CliffDay.TruckRoom) Try(Truck.Bed, 2.6f, "Φόρτωσε το καφάσι", () => { if (Day.Load()) { sound.Hit(4f); Tell("load"); } });
            foreach (var (buyer, level, z) in CliffWorld.Buyers)
            {
                var truckNear = (Truck.transform.position - CliffWorld.Street(level, z, 0f)).magnitude < 12f; var have = (Day.HandCrate ? 1 : 0) + (truckNear ? Day.TruckCrates : 0); var count = Mathf.Min(have, Day.StillWants(buyer)); var who = buyer;
                var text = count > 0 ? "Πούλα " + (count == 1 ? "ένα καφάσι" : count + " καφάσια") + " προς " + CliffDay.PriceOf(buyer) : have > 0 ? "Μίλα" : "Ρώτα πόσο αγοράζει";
                Try(CliffWorld.Street(level, z, -2.4f), 2.6f, text, () => Sell(who, truckNear), true);
            }
            if (!Day.ParcelsTaken && Day.Evening == Evening.NotYet) Try(CliffWorld.Street(0, CliffWorld.DepotZ, -2.4f), 2.6f, "Πάρε τρία δέματα από τη Νέλλα", () => { if (!Day.TakeParcels()) return; sound.Ui(); Tell("parcels"); Hud.Say("Νέλλα: Τρεις πόρτες, όλες πιο κάτω. Αν αργήσεις ή τα χτυπήσεις, πληρώνουν λιγότερα.", 6f); }, true);
            for (var i = 0; i < 3; i++) { var parcel = i; var (level, z) = CliffWorld.Doors[i]; if (Day.Parcels[i].State == ParcelState.Carried) Try(CliffWorld.Street(level, z, -3f), 2.2f, "Χτύπα και δώσε το δέμα", () => Parcel(parcel)); }
            if (Day.Evening == Evening.Ringing || Day.Evening == Evening.Offered) foreach (var phone in World.Phones) Try(phone, 2f, "Σήκωσε το τηλέφωνο", Phone);
            if (Day.Evening == Evening.Rush) Try(RushDoor, 2.4f, "Δώσε το βιαστικό πακέτο", () => { var pay = Day.DeliverRush(); sound.Coin(); Tell("rush"); Hud.Say((pay > CliffDay.RushPay ? "Στην ώρα του. " : "Άργησε ή χτυπήθηκε, αλλά έφτασε. ") + "Πήρες " + pay + "."); });
            if (Day.Evening == Evening.Box && !BoxLoaded) Try(CliffWorld.Street(2, CliffWorld.DockZ, -2.4f), 2.8f, "Φόρτωσε το κουτί", Box, true);
            if (BoxLoaded) Try(CliffWorld.Street(0, CliffWorld.LockUpZ, -2.4f), 2.8f, free ? "Άφησε το κουτί" : "Όχι όσο σε βλέπουν", () => { if (Patrol.State == Chase.Seen || (Truck.transform.position - CliffWorld.Street(0, CliffWorld.LockUpZ, 0f)).magnitude > 12f) { Hud.Say("Φέρε το αγροτικό εδώ, χωρίς παρέα."); return; } BoxLoaded = false; Patrol.End(); Day.DeliverBox(); sound.Coin(); Tell("box"); Hud.Say("Ρουκ: Ωραία. Δεν το είδες ποτέ. Πήρες 130."); }, true);
            if (!Day.AllPaid) Try(CliffWorld.Street(0, CliffWorld.BankZ, -2.8f), 2.6f, Day.DeadlinePassed ? "Η τράπεζα έκλεισε" : "Πλήρωσε " + Mathf.Min(Day.Cash, Day.Left) + " από τη δόση", Pay);
            if (Day.AllPaid && !Day.GiftTaken && !(Day.Beds.Count >= CliffDay.MostBeds && Day.Tyres && Day.Net)) Try(CliffWorld.Gift, 2.4f, "Φτιάξε κάτι στη φάρμα", Gift);
            if (Day.LetterRead && (Day.AllPaid || Day.Hour >= CliffDay.EveningHour)) Try(CliffWorld.BedPlace + Vector3.right * .4f, 2.2f, "Κοιμήσου", Sleep);
            if (Day.BottomOpen) Try(CliffWorld.Street(3, CliffWorld.LoneDoorZ, 0f), 2.4f, "Άνοιξε την πόρτα", () => { Tell("door"); Hud.Ask("Η πόρτα χωρίς σπίτι", "Από πίσω ακούγεται η φάρμα σου: ο αέρας στα σύρματα και το δικό σου ξυπνητήρι.\n\nΔεν ανοίγει ακόμα. Ως εδώ φτάνει η δοκιμή. Αν θέλεις, συνέχισε να παίζεις τη δεύτερη μέρα.", new[] { "Άφησέ την" }, null); });
            return best;
        }

        private Vector3 RushDoor => RushLevel == 0 ? CliffWorld.Street(0, CliffWorld.LockUpZ, -2.8f) : CliffWorld.Street(2, CliffWorld.RushLevelZ, -2.8f);

        private void Letter()
        {
            sound.Ui(); var first = !Day.LetterRead;
            Hud.Ask("Δόση: " + Day.Due, "Τη θέλουμε ως τις 22:00, στο μηχάνημα της τράπεζας, στον πάνω δρόμο.\n\nΑν δώσεις τα μισά, περιμένουμε τα υπόλοιπα με δέκα τοις εκατό παραπάνω. Αν δώσεις λιγότερα, σφραγίζουμε δύο παρτέρια.\n\nΚ. Βάργκα, τράπεζα", new[] { "Το διάβασα" }, _ => { Day.ReadLetter(); if (first) { Tell("letter"); Hud.Say(Day.Number == 1 ? "Έχεις " + Day.Cash + ". Όσο πιο κάτω πουλάς, τόσο καλύτερα πληρώνουν." : "Κάτω από τον βαθύ δρόμο άνοιξε η πύλη. Στον πάτο δίνουν 34 το καφάσι.", 7f); } });
        }

        private void Sell(Buyer buyer, bool truckNear)
        {
            var got = Day.Sell(buyer, truckNear); if (got > 0) { sound.Coin(); Tell("sell " + buyer + " " + got); }
            var lines = new[] { "Εννιά το καφάσι. Εδώ πάνω έχουν όλοι δικό τους.", "Δεκατέσσερα. Αυτό έχει ακόμα χρώμα.", "Είκοσι δύο. Έτσι ήταν το πορτοκαλί; Το είχα ξεχάσει.", "Τριάντα τέσσερα. Μην πεις από πού το έφερες. Δεν υπάρχει πάνω." };
            Hud.Say(got > 0 ? lines[(int)buyer] + " Πήρες " + got + "." : Day.StillWants(buyer) == 0 ? "Δεν χρειάζομαι άλλα σήμερα." : "Δίνω " + CliffDay.PriceOf(buyer) + " το καφάσι. Φέρε το αγροτικό κοντά.");
        }

        private void Parcel(int index)
        {
            var knocks = Day.Parcels[index].Knocks; var late = Day.ParcelTime(index) < 0f; var pay = Day.Deliver(index); sound.Coin(); Tell("parcel " + index + " " + pay);
            var thanks = new[] { "Μια χαραμάδα άνοιξε και το πήρε.", "Κάποιος σου χαμογέλασε. Το χαμόγελο έμεινε στην πόρτα.", "Το δέμα ήταν για σένα. Το κράτησαν." };
            Hud.Say(thanks[index] + (knocks >= 3 ? " Ήταν χτυπημένο." : late ? " Άργησες." : "") + " Πήρες " + pay + ".");
        }

        private void Phone()
        {
            Day.AnswerPhone(); sound.Ui(); var level = CliffRoad.LevelOf(Player.Place.y); RushLevel = level >= 2 ? 0 : 2; var need = Mathf.Max(0, Day.Left - Day.Cash);
            Hud.Ask(need > 0 ? "Σου λείπουν " + need : "Έχεις τη δόση", "Νέλλα: Έχω ένα πακέτο που βιάζεται. Είναι κάτω από το τηλέφωνο, πάει " + (RushLevel == 0 ? "στο γκαράζ του πάνω δρόμου" : "σε μια πόρτα στον βαθύ δρόμο") + ". Δίνει " + CliffDay.RushPay + ", και " + CliffDay.RushBonus + " ακόμα αν προλάβεις.\n\nΡουκ: Εγώ δίνω " + CliffDay.BoxPay + ". Ένα κουτί, από τον βαθύ δρόμο ως το γκαράζ πάνω. Δεν ρωτάς τι έχει μέσα.", new[] { "Το βιαστικό της Νέλλας", "Το κουτί του Ρουκ", "Τίποτα, κλείσε" }, pick =>
            {
                if (pick == 1) { Day.TakeRush(); Tell("take rush"); Hud.Say("Πήρες το πακέτο. Τρέξε."); }
                if (pick == 2) { Day.TakeBox(); Tell("take box"); Hud.Say("Ο Ρουκ περιμένει στον βαθύ δρόμο. Θα χρειαστείς το αγροτικό."); }
            });
        }

        private void Box()
        {
            if ((Truck.transform.position - CliffWorld.Street(2, CliffWorld.DockZ, 0f)).magnitude > 12f) { Hud.Say("Ρουκ: Στην πλάτη δεν πάει. Φέρε το αγροτικό."); return; }
            BoxLoaded = true; boxFrom = Truck.Along; chases = 0; sound.Hit(6f); Tell("box loaded"); Hud.Say("Ρουκ: Αν σε ρωτήσουν, είναι ντομάτες. Αν χτυπήσει από μέσα, μη χτυπήσεις πίσω.", 6f);
        }

        private void Pay()
        {
            if (Patrol.State == Chase.Seen) { Hud.Say("Όχι όσο σε κυνηγάνε."); return; }
            if (Day.DeadlinePassed) { Hud.Say("Η τράπεζα έκλεισε στις 22:00."); return; }
            var paid = Day.Pay(); if (paid == 0) { Hud.Say("Δεν έχεις τίποτα να δώσεις."); return; }
            sound.Coin(); Tell("paid " + paid); if (Day.AllPaid) sound.Quest();
            Hud.Say(Day.AllPaid ? "Η δόση πληρώθηκε. Σου μένουν " + Day.Cash + ". Γύρνα στη φάρμα, έχεις υλικά να φτιάξεις κάτι." : "Έδωσες " + paid + ". Λείπουν " + Day.Left + ".", 6f);
        }

        private void Gift()
        {
            var kinds = new List<Upgrade>(); var names = new List<string>();
            if (Day.Beds.Count < CliffDay.MostBeds) { kinds.Add(Upgrade.Beds); names.Add("Δύο ακόμα παρτέρια"); }
            if (!Day.Tyres) { kinds.Add(Upgrade.Tyres); names.Add("Καλύτερα λάστιχα, πιο γρήγορο αγροτικό"); }
            if (!Day.Net) { kinds.Add(Upgrade.Net); names.Add("Δίχτυ στην καρότσα, δεν σπάνε τα δέματα"); }
            sound.Ui(); Hud.Ask("Φτιάξε ένα", "Τα υλικά φτάνουν για ένα πράγμα. Μένει για πάντα.", names.ToArray(), pick => { Day.TakeGift(kinds[pick - 1]); Truck.Better = Day.Tyres; sound.Hit(5f); sound.Quest(); Tell("gift " + kinds[pick - 1]); Hud.Say("Έγινε. Το κρεβάτι είναι δίπλα."); });
        }

        private void Sleep()
        {
            if (Patrol.State != Chase.Quiet || BoxLoaded) { Hud.Say("Με αυτό το κουτί εκεί έξω δεν κλείνεις μάτι."); return; }
            if (Day.AllPaid) { NewDay(); return; }
            var more = Mathf.CeilToInt(Day.Left * 1.1f);
            Hud.Ask("Χρωστάς ακόμα " + Day.Left, "Αν κοιμηθείς, αύριο θα σου ζητήσουν " + more + " παραπάνω." + (Day.Paid * 2 < Day.Due ? " Έδωσες λιγότερα από τα μισά, οπότε σφραγίζουν και δύο παρτέρια." : ""), new[] { "Κοιμήσου έτσι", "Όχι ακόμα" }, pick => { if (pick == 1) NewDay(); });
        }

        private void NewDay()
        {
            var old = Day.Number; var text = "Έβγαλες " + Day.EarnedToday + ". Πλήρωσες " + Day.Paid + " από " + Day.Due + ". Σου μένουν " + Day.Cash + ".";
            var (carried, tagged) = Day.Sleep(); Wake(); dark = 1f; Tell("day " + Day.Number);
            if (carried > 0) text += "\n\nΣτη νέα δόση μπήκαν και " + carried + " από χτες." + (tagged ? " Δύο παρτέρια είναι σφραγισμένα για σήμερα." : "");
            if (old == 1) text += "\n\nΤη νύχτα ακούστηκε σίδερο από χαμηλά. Η πύλη κάτω από τον βαθύ δρόμο άνοιξε.";
            Hud.Ask("Ημέρα " + Day.Number, text, new[] { "Ξύπνα" }, null);
        }

        private void Ride(int to) { rideTo = to; ride = 0f; rideOffset = Player.Place - World.Cabin.position; rideOffset.x = Mathf.Clamp(rideOffset.x, -.6f, .6f); rideOffset.z = Mathf.Clamp(rideOffset.z, -1f, 1f); rideOffset.y = .05f; sound.Ui(); Tell("cable " + to); }

        private void Cable(float dt)
        {
            var off = Player.Place - World.Cabin.position; if (rideTo < 0) inCabin = !Player.Driving && Mathf.Abs(off.x) < 1.25f && Mathf.Abs(off.z) < 1.5f && Mathf.Abs(off.y) < 1.2f;
            if (rideTo < 0) return;
            Vector3 from = CliffWorld.CabinAt(cabin), to = CliffWorld.CabinAt(rideTo); ride += dt * 7.5f / Vector3.Distance(from, to); World.Cabin.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, ride));
            if (inCabin) Player.Put(World.Cabin.position + rideOffset, Player.Yaw, Player.Pitch);
            if (ride < 1f) return;
            cabin = rideTo; rideTo = -1;
        }

        private void Night()
        {
            if (Day.Evening == Evening.Ringing && !ringSaid) { ringSaid = true; Tell("evening"); Hud.Say(Day.Cash >= Day.Left ? "Βράδιασε. Κάπου χτυπάει τηλέφωνο, αλλά τη δόση την έχεις." : "Βράδιασε και σου λείπουν " + (Day.Left - Day.Cash) + ". Κάπου χτυπάει ένα πορτοκαλί τηλέφωνο.", 7f); }
            if (Day.Hour >= 21f && !warned && !Day.AllPaid) { warned = true; Hud.Say("Σε μία ώρα κλείνει η τράπεζα."); }
            if (Day.DeadlinePassed && !lateSaid && !Day.AllPaid) { lateSaid = true; Hud.Say("Η τράπεζα έκλεισε. Ό,τι λείπει πάει για αύριο.", 6f); }
            if (BoxLoaded && Patrol.State == Chase.Quiet && chases < 2 && Mathf.Abs(Truck.Along - boxFrom) > (chases == 0 ? 40f : 520f)) { chases++; Patrol.Begin(Truck.Facing); Tell("chase"); Hud.Say(chases == 1 ? "Περιπολικό. Κρύψου στα τούνελ ή φύγε μακριά του. Μη σταματήσεις δίπλα του." : "Κι άλλο περιπολικό. Σε περίμενε.", 6f); }
            if (Patrol.Caught)
            {
                Patrol.End(); BoxLoaded = false; var lost = Day.Arrest(); Tell("caught"); sound.Hit(8f);
                Hud.Ask("Σε έπιασαν", "Αρχιφύλακας Ντόιλ: Του Ρουκ τα κουτιά τα ξέρω από το χτύπημα. Αυτό μένει εδώ.\n\nΠρόστιμο " + lost + ". Σου μένουν " + Day.Cash + ".", new[] { "Εντάξει" }, null);
            }
            var level = CliffRoad.LevelOf(Player.Place.y + 3f); if (level <= deepest || !started) return;
            deepest = level; Hud.Say(level == 1 ? "Ο μεσαίος δρόμος. Κάποιοι στέκονται και κοιτάνε. Δεν τους βλέπεις ποτέ να κουνιούνται." : level == 2 ? "Ο βαθύς δρόμος. Τα χρώματα δεν φτάνουν ως εδώ, μόνο τα τηλέφωνα." : "Ο πάτος. Το ρολόι σου πάει ανάποδα.", 6f);
        }

        private void Look(float dt)
        {
            var target = CliffRoad.Depth(eye.transform.position.y); depth = Mathf.MoveTowards(depth, target, dt * .3f); var fade = Mathf.Clamp01(depth * 1.55f);
            var night = Mathf.SmoothStep(0f, 1f, (Day.Hour - 16.5f) / 3.5f); var flicker = depth > .5f && Mathf.PerlinNoise(Time.time * 7f, 0f) > .72f ? .45f : 1f;
            foreach (var (material, colour) in coloured) { var grey = colour.grayscale; var shown = Color.Lerp(colour, new Color(grey, grey, grey), fade); if (material == World.Glow) shown *= flicker; material.SetColor("_BaseColor", shown); }
            World.Siren.SetColor("_BaseColor", Color.white * (Mathf.Repeat(Time.time * 3f, 1f) > .5f ? 1f : .15f));
            var day = Color.Lerp(new Color(.50f, .50f, .485f), new Color(.30f, .30f, .30f), depth); var mist = Color.Lerp(day, new Color(.095f, .097f, .105f), night);
            RenderSettings.fogColor = eye.backgroundColor = mist; RenderSettings.fogStartDistance = Mathf.Lerp(18f, 6f, depth); RenderSettings.fogEndDistance = Mathf.Lerp(250f, 130f, depth);
            var bright = Mathf.Lerp(1f, .32f, night) * Mathf.Lerp(1f, .7f, depth); RenderSettings.ambientSkyColor = new Color(.74f, .74f, .73f) * bright; RenderSettings.ambientEquatorColor = new Color(.55f, .55f, .54f) * bright; RenderSettings.ambientGroundColor = new Color(.30f, .30f, .30f) * bright;
            crowd.Shade(Mathf.Lerp(.62f, .3f, night)); sun.intensity = Mathf.Lerp(1.6f, .3f, night) * Mathf.Lerp(1f, .65f, depth); Truck.Lamps(night > .3f || depth > .55f); dark = Mathf.MoveTowards(dark, started ? 0f : .35f, Time.unscaledDeltaTime * .8f);
        }

        private void Show(float dt)
        {
            for (var i = 0; i < CliffDay.MostBeds; i++)
            {
                var there = i < Day.Beds.Count; World.BedViews[i].SetActive(there); World.CropViews[i].SetActive(there && Day.Beds[i] == BedState.Ripe); World.SproutViews[i].SetActive(there && Day.Beds[i] == BedState.Planted); World.TagViews[i].SetActive(there && Day.Beds[i] == BedState.Tagged);
            }
            Truck.Show(Day.TruckCrates, BoxLoaded); Player.Carry(Day.HandCrate && !Player.Driving);
            var minutes = Mathf.FloorToInt((Day.Hour - Mathf.Floor(Day.Hour)) * 60f); if (depth > .85f) minutes = 59 - minutes;
            var owes = Day.AllPaid ? "Δόση πληρωμένη · έχεις " + Day.Cash : "Λείπουν " + Day.Left + " από " + Day.Due + " · έχεις " + Day.Cash;
            Next = Plan(); Hud.Day("Ημέρα " + Day.Number + "   " + Mathf.FloorToInt(Day.Hour).ToString("00") + ":" + minutes.ToString("00"), owes, Next.Text, Load());
            var near = !Player.Driving && Offered.Text == null && !Riding && Near(Truck.transform.position, 3.6f);
            Hud.Prompt(Offered.Text != null ? CliffHud.Key("E") + Offered.Text : near && !Day.HandCrate ? CliffHud.Key("F") + "Μπες στο αγροτικό" : null);
            if (Next.At.HasValue) Hud.Mark(eye, Next.At.Value + Vector3.up * 2.6f, Far(Next.At.Value)); else Hud.Mark(eye, null, "");
            Hud.Chase(Patrol.State == Chase.Seen ? (Patrol.Held > .2f ? "Σε πιάνουν, φύγε!" : "Σε βλέπουν") : Patrol.State == Chase.Searched ? "Σε ψάχνουν. Μείνε κρυμμένος" : null, Patrol.Held / CliffPatrol.ArrestSeconds); Hud.Tick(Time.unscaledDeltaTime, dark);
            sound.Tick(Player.Driving, Truck.Speed, Truck.Throttle, Patrol.State == Chase.Seen, Day.Evening == Evening.Ringing ? NearestPhone() : (Vector3?)null, depth);
        }

        private string Far(Vector3 at)
        {
            var low = CliffRoad.LevelOf(at.y) - CliffRoad.LevelOf(Player.Place.y); var straight = Mathf.RoundToInt(Vector3.Distance(at, Player.Place));
            if (!Player.Driving && low == 0) return straight + " μ.";
            var road = Mathf.RoundToInt(Mathf.Abs(CliffRoad.Nearest(at, out _) - CliffRoad.Nearest(Player.Place, out _))); var turned = Player.Driving && Mathf.Abs(road) > 25 && Mathf.Sign(CliffRoad.Nearest(at, out _) - Truck.Along) != Truck.Facing;
            return (turned ? "Πίσω σου, " : low > 0 ? "Κάτω, " : low < 0 ? "Πάνω, " : "") + road + " μ. δρόμος";
        }

        private string Load()
        {
            var text = Day.TruckCrates > 0 ? "Καφάσια στην καρότσα: " + Day.TruckCrates + "\n" : ""; var names = new[] { "Δέμα, μεσαίος δρόμος, αρχή", "Δέμα, μεσαίος δρόμος, τέλος", "Δέμα, βαθύς δρόμος" };
            for (var i = 0; i < 3; i++) if (Day.Parcels[i].State == ParcelState.Carried) { var left = Mathf.CeilToInt(Day.ParcelTime(i)); text += names[i] + ": " + (Day.Parcels[i].Knocks >= 3 ? "χτυπημένο" : left > 0 ? left + "″" : "άργησε") + "\n"; }
            if (Day.Evening == Evening.Rush) text += "Βιαστικό πακέτο: " + (Day.RushTime > 0f ? Mathf.CeilToInt(Day.RushTime) + "″" : "άργησε") + "\n"; if (BoxLoaded) text += "Το κουτί του Ρουκ είναι στην καρότσα\n";
            return text;
        }

        public Vector3 NearestPhone()
        {
            var best = World.Phones[0]; var least = float.MaxValue; foreach (var phone in World.Phones) { var off = phone - Player.Place; off.y *= 6f; if (off.sqrMagnitude < least) { least = off.sqrMagnitude; best = phone; } } return best;
        }

        private Goal To(string text, Vector3 at) => new Goal { Text = text, At = at };

        private Goal Plan()
        {
            if (!Day.LetterRead) return To("Διάβασε το γράμμα στο τραπέζι", CliffWorld.Letter);
            if (Day.AllPaid && !BoxLoaded && Day.Evening != Evening.Rush && Day.Evening != Evening.Box)
            {
                if (!Day.GiftTaken && !(Day.Beds.Count >= CliffDay.MostBeds && Day.Tyres && Day.Net)) return To("Γύρνα στη φάρμα και φτιάξε κάτι", CliffWorld.Gift);
                return To("Κοιμήσου, η μέρα τελείωσε", CliffWorld.BedPlace);
            }
            if (Day.Evening == Evening.Rush) return To("Πήγαινε το βιαστικό πακέτο " + Roads[RushLevel], RushDoor);
            if (Day.Evening == Evening.Box) return BoxLoaded ? To(Patrol.State == Chase.Seen ? "Ξέφυγε. Μετά, στο γκαράζ του πάνω δρόμου" : "Άφησε το κουτί στο γκαράζ του πάνω δρόμου", CliffWorld.Street(0, CliffWorld.LockUpZ, -2.4f)) : To("Βρες τον Ρουκ στον βαθύ δρόμο, με το αγροτικό", CliffWorld.Street(2, CliffWorld.DockZ, -2.4f));
            if (Day.DeadlinePassed) return To("Η τράπεζα έκλεισε. Κοιμήσου", CliffWorld.BedPlace);
            if (Day.Evening == Evening.Done && Day.Cash == 0) return To("Δεν έχεις άλλα να δώσεις. Κοιμήσου, τα υπόλοιπα πάνε για αύριο", CliffWorld.BedPlace);
            if (Day.Evening == Evening.Done || Day.Cash >= Day.Left) return To("Πλήρωσε τη δόση στο μηχάνημα του πάνω δρόμου", CliffWorld.Street(0, CliffWorld.BankZ, -2.8f));
            if (Day.Evening != Evening.NotYet && !Day.Loaded) return To("Σήκωσε το τηλέφωνο που χτυπάει", NearestPhone());
            if (Day.HandCrate) return To("Φόρτωσε το καφάσι στην καρότσα", Truck.Bed);
            var ripe = -1; var near = float.MaxValue; for (var i = 0; i < Day.Beds.Count; i++) if (Day.Beds[i] == BedState.Ripe) { var far = (CliffWorld.Bed(i) - Player.Place).sqrMagnitude; if (far < near) { near = far; ripe = i; } }
            var home = CliffRoad.LevelOf(Player.Place.y) == 0 && !Day.ParcelsTaken && Day.SoldToday == 0;
            if (home && ripe >= 0 && Day.TruckCrates < CliffDay.TruckRoom) return To("Μάζεψε τη σοδειά και φόρτωσέ τη (" + Day.TruckCrates + " στην καρότσα)", CliffWorld.Bed(ripe));
            if (home && !Day.HandCrate) for (var i = 0; i < Day.Beds.Count; i++) if (Day.Beds[i] == BedState.Empty) return To("Φύτεψε τα άδεια παρτέρια για αύριο", CliffWorld.Bed(i));
            if (!Day.ParcelsTaken && Day.Evening == Evening.NotYet) return To("Πάρε δέματα από τη Νέλλα, στην άκρη του δρόμου", CliffWorld.Street(0, CliffWorld.DepotZ, -2.4f));
            return Deliveries();
        }

        private Goal Deliveries()
        {
            var here = CliffRoad.Nearest(Player.Place, out _); var best = new Goal { Text = "Γύρνα στη φάρμα για ό,τι έμεινε", At = CliffWorld.Bed(0) }; var least = float.MaxValue;
            void Add(Vector3 at, string text) { var way = CliffRoad.Nearest(at, out _) - here; var far = way >= -8f ? Mathf.Abs(way) : 2000f - way; if (far < least) { least = far; best = To(text, at); } }
            for (var i = 0; i < 3; i++) if (Day.Parcels[i].State == ParcelState.Carried) Add(CliffWorld.Street(CliffWorld.Doors[i].level, CliffWorld.Doors[i].z, -3f), "Άφησε δέμα " + Roads[CliffWorld.Doors[i].level]);
            if (Day.Loaded)
            {
                var deeper = 0; for (var i = CliffWorld.Buyers.Length - 1; i >= 0; i--)
                {
                    var (buyer, level, z) = CliffWorld.Buyers[i]; if (buyer == Buyer.Bottom && !Day.BottomOpen || Day.StillWants(buyer) == 0) continue;
                    if (Day.TruckCrates + (Day.HandCrate ? 1 : 0) > deeper) Add(CliffWorld.Street(level, z, -2.4f), "Πούλα καφάσια " + Roads[level] + ", δίνουν " + CliffDay.PriceOf(buyer)); deeper += Day.StillWants(buyer);
                }
            }
            return best;
        }
    }
}
