using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Ledge
{
    public sealed class LedgeGame : MonoBehaviour
    {
        public Camera Eyes; public LedgeAir Air; public LedgeTown Town; public LedgeHands Hands; public Font Print, Hand; public Sprite Sheet;
        public Transform Log, Pan, PanCoals, Briki, BrikiTop, Cup, CupTop, Lantern, Glasses, Water, Coffee, Sugar, Spoon, Tray, Stove, Basket, BasketNote, Coin, Crank, SheaveNear, SheaveFar, Phone, Radio, Switch, Chair, Sling, Kettle, Chess, TrayCoals, StoveCoals, LampBody;
        public Light RoomLamp, StoveLight, CoalLight, LanternLight, PhoneLight; public Light[] AcrossLights; public GameObject StrangerDown, StrangerUp; private Light fill; public Material Coals, Mixture, LampGlow;

        public readonly LedgeDay Day = new LedgeDay(); public readonly LedgeBrew Brew = new LedgeBrew(); public LedgeSound Sound { get; private set; } public LedgeHud Hud { get; private set; }
        public Vector2 Place { get; private set; } = new Vector2(-.45f, 1.42f); public float Yaw, Pitch = 4f; public Func<LedgeInput> Pilot; public bool Paused { get; private set; } public bool Sitting { get; private set; }

        public sealed class Spot { public string Name; public Func<Vector3> At; public float Size = .16f, Reach = 1.95f; public Func<string> Say; public Action Use, Hold; }
        public readonly List<Spot> Spots = new List<Spot>(); public Spot Under { get; private set; }

        private float fire, heat, travel = 1f, spin, bob, stepped, rock, zoom, sensitivity = 1f, ringing, bellIn = -1f, lampPhase, sipped; private bool lampOn = true, cupFull, cupInBasket, crankUsed, onCoals, noteWaiting, replyWaiting, coinWaiting, ended, stirring; private int station, moved; private ParticleSystem flames, sparks, steam, cupSteam, kettleSteam; private Vector3 briki0, cup0; private Quaternion brikiTurn0, cupTurn0; private Vector4 mix, cupMix; private readonly Vector3[] cable = new Vector3[2]; private LineRenderer line, line2; private Material trayCoals, stoveCoals, cupMixture; private float answer; private Vector3 answerAt;

        public static readonly Vector3 HookNear = LedgePlan.At(-3.85f, -3.17f, 1.96f), HookFar = new Vector3(3.85f, 1.96f, LedgePlan.Gorge - 3.17f);
        public float Travel => travel; public float Fire => fire; public float Heat => heat; public bool CupReady => cupFull; public bool OnCoals => onCoals; public bool Ended => ended; public bool ReplyWaiting => replyWaiting; public bool CoinWaiting => coinWaiting; public int Station => station;

        private void Start()
        {
            Application.targetFrameRate = -1; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; Hud = new LedgeHud(transform, Print, Hand, Sheet); Sound = new LedgeSound(transform, Eyes.transform);
            Sound.Fire.transform.position = Stove.position + Vector3.up * .7f; Sound.Coals.transform.position = Sound.Boil.transform.position = Tray.position; Sound.Radio.transform.position = Radio.position; Sound.Phone.transform.position = Phone.position; Sound.Crank.transform.position = Crank.position; Sound.Rope.transform.position = SheaveNear.position; Sound.Kettle.transform.position = Kettle.position;
            briki0 = Briki.position; brikiTurn0 = Briki.rotation; cup0 = Cup.position; cupTurn0 = Cup.rotation; Coals = new Material(Coals); trayCoals = new Material(Coals); Mixture = new Material(Mixture); cupMixture = new Material(Mixture); stoveCoals = new Material(Coals);  LampGlow = new Material(LampGlow);
            foreach (var r in PanCoals.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Coals; foreach (var r in TrayCoals.GetComponentsInChildren<Renderer>()) r.sharedMaterial = trayCoals; foreach (var r in StoveCoals.GetComponentsInChildren<Renderer>()) r.sharedMaterial = stoveCoals; BrikiTop.GetComponentInChildren<Renderer>().sharedMaterial = Mixture; CupTop.GetComponentInChildren<Renderer>().sharedMaterial = cupMixture;
            foreach (var r in LampParts()) { var m = r.sharedMaterials; for (var i = 0; i < m.Length; i++) if (m[i].name.Contains("lamp_glass")) m[i] = LampGlow; r.sharedMaterials = m; }
            PanCoals.gameObject.SetActive(false); BrikiTop.gameObject.SetActive(false); CupTop.gameObject.SetActive(false); BasketNote.gameObject.SetActive(false); Coin.gameObject.SetActive(false); Spoon.gameObject.SetActive(false); Log.gameObject.SetActive(false); LanternLight.enabled = false; StrangerDown.SetActive(false); StrangerUp.SetActive(false);
            flames = Town.Puffs("Flames", Stove.position + new Vector3(-.10f, .66f, .03f), null, 0f, .55f, .11f, 1.7f, new Color(1f, .36f, .08f, .8f), new Vector3(0f, .42f, 0f), .06f, 3.2f); sparks = Town.Puffs("Sparks", Tray.position + Vector3.up * .12f, null, 0f, .9f, .006f, 1f, new Color(1f, .42f, .10f, 1f), new Vector3(.02f, .32f, .03f), .10f, 3.2f);
            steam = Town.Puffs("Steam", new Vector3(0f, .10f, 0f), Briki, 0f, 1.5f, .035f, 3.4f, new Color(.9f, .9f, .9f, .5f), new Vector3(.015f, .16f, .02f), .014f); cupSteam = Town.Puffs("Cup steam", new Vector3(0f, .06f, 0f), Cup, 0f, 1.8f, .025f, 3.2f, new Color(.9f, .9f, .9f, .42f), new Vector3(.01f, .10f, .015f), .012f); kettleSteam = Town.Puffs("Kettle steam", Kettle.position + new Vector3(-.10f, .22f, .06f), null, 0f, 1.6f, .04f, 4f, new Color(.9f, .9f, .9f, .42f), new Vector3(-.04f, .22f, .02f), .01f);
            foreach (var p in new[] { flames, sparks, steam, cupSteam, kettleSteam }) p.Play();
            line = Wire("Rope over the gorge"); line2 = Wire("Rope back"); Name(); Move(0f); Apply(0f); Eyes.transform.SetPositionAndRotation(Head(), Quaternion.Euler(Pitch, Yaw, 0f)); Hud.Shade(1f); StartCoroutine(Open()); LedgeBot.FromCommandLine(this); LedgeKeys.FromCommandLine(this);
        }

        private IEnumerator Open() { for (var t = 0f; t < 1.6f; t += Time.deltaTime) { Hud.Shade(1f - t / 1.6f); yield return null; } Hud.Shade(0f); }
        private Renderer[] LampParts() => LampBody.GetComponentsInChildren<Renderer>();
        private LineRenderer Wire(string name) { var l = new GameObject(name).AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.sharedMaterial = Sling.GetComponentInChildren<Renderer>().sharedMaterials[0]; foreach (var m in Sling.GetComponentInChildren<Renderer>().sharedMaterials) if (m.name.StartsWith("rope")) l.sharedMaterial = m; l.widthMultiplier = .013f; l.positionCount = 41; l.textureMode = LineTextureMode.Tile; return l; }
        private Vector3 Head() => LedgePlan.At(Place.x, Place.y, 1.64f + Mathf.Sin(bob) * .012f);
        private bool Free => Hands.Item == LedgeItem.None && !Hands.Busy;
        private Vector3 BasketAt => Basket.position + Vector3.down * .72f;

        private void Name()
        {
            void Add(string name, Func<Vector3> at, float size, Func<string> say, Action use, float reach = 1.95f) => Spots.Add(new Spot { Name = name, At = at, Size = size, Say = say, Use = use, Reach = reach });
            Func<Vector3> On(Transform t, float up) => () => t.position + Vector3.up * up;
            Add("logs", () => LedgePlan.At(-1.98f, 2.72f, .18f), .34f, () => Free && fire < .75f ? "Πάρε ένα ξύλο" : null, () => { Log.gameObject.SetActive(true); Log.SetPositionAndRotation(LedgePlan.At(-1.95f, 2.72f, .32f), Quaternion.Euler(0f, 90f, 0f)); Hands.Take(LedgeItem.Log, Log); Sound.At("wood", Log.position, .8f); });
            Add("stove", () => Stove.position + new Vector3(-.10f, .72f, .04f), .36f, () => Hands.Item == LedgeItem.Log ? "Ρίξε το ξύλο στη σόμπα" : Hands.Item == LedgeItem.Pan && !PanCoals.gameObject.activeSelf ? fire > .3f ? "Πάρε κάρβουνα" : "Δεν έχει ακόμα κάρβουνα" : Free ? fire > .3f ? "Καίει καλά" : "Σβηστή. Θέλει ξύλο" : null, () =>
            {
                if (Hands.Item == LedgeItem.Log) { Hands.Put(Stove.position + new Vector3(-.12f, .72f, .04f), null, () => { Log.gameObject.SetActive(false); Sound.At("wood", Stove.position, 1f); Sound.At("hiss", Stove.position, .35f); StartCoroutine(Burst()); fire = Mathf.Max(fire, .12f); Day.FireLit(); }); }
                else if (Hands.Item == LedgeItem.Pan && fire > .3f && !PanCoals.gameObject.activeSelf) { PanCoals.gameObject.SetActive(true); Sound.At("copper", Stove.position); Sound.At("hiss", Stove.position, .2f); }
            });
            Add("pan", On(Pan, .03f), .22f, () => Free && fire > .3f && heat < .4f ? "Πάρε το τηγάνι" : null, () => { Hands.Take(LedgeItem.Pan, Pan); Sound.At("copper", Pan.position, .6f); });
            Add("tray", On(Tray, .10f), .22f, () => Hands.Item == LedgeItem.Pan && PanCoals.gameObject.activeSelf ? "Άδειασε τα κάρβουνα στη χόβολη" : Hands.Item == LedgeItem.Briki ? heat > .3f ? Brew.Spilled ? "Ξέπλυνέ το πρώτα" : Brew.Ready ? "Βάλε το μπρίκι στη χόβολη" : Brew.Water ? "Βάλε πρώτα καφέ" : "Βάλε πρώτα νερό" : "Η χόβολη είναι κρύα" : Free && heat < .3f ? "Κρύα. Θέλει κάρβουνα" : null, () =>
            {
                if (Hands.Item == LedgeItem.Pan && PanCoals.gameObject.activeSelf) { PanCoals.gameObject.SetActive(false); heat = Mathf.Max(heat, .35f); Sound.At("copper", Tray.position, .7f); Sound.At("hiss", Tray.position, .4f); sparks.Emit(40); Hands.Put(); if (Day.CoalsReady()) bellIn = 2.2f; }
                else if (Hands.Item == LedgeItem.Briki && heat > .3f && Brew.Ready && !Brew.Spilled) { onCoals = true; Hands.Put(Tray.position + new Vector3(.02f, .055f, 0f), Quaternion.Euler(0f, 128f, 0f)); Sound.At("copper", Tray.position, .5f); }
            });
            Add("briki", On(Briki, .05f), .13f, () => !Free ? null : onCoals ? Brew.Risen ? "Σήκωσέ τον τώρα" : "Σήκωσε το μπρίκι" : "Πάρε το μπρίκι", () => { onCoals = false; Hands.Take(LedgeItem.Briki, Briki); Sound.At("copper", Briki.position, .6f); });
            Add("water", On(Water, .14f), .17f, () => Hands.Item != LedgeItem.Briki || stirring ? null : Brew.Spilled ? "Ξέπλυνε το μπρίκι" : Brew.Water ? "Άδειασε και ξέπλυνε" : "Βάλε νερό", () => StartCoroutine(FillWater()));
            Add("coffee", On(Coffee, .08f), .13f, () => Hands.Item == LedgeItem.Briki && !stirring && !Brew.Spilled ? Brew.Water ? Brew.Coffee == 0 ? "Μία κουταλιά καφέ" : "Έχει καφέ" : "Πρώτα το νερό" : null, () => { if (Brew.Water && Brew.Coffee == 0) StartCoroutine(AddSpoon(Coffee, false)); });
            Add("sugar", On(Sugar, .06f), .13f, () => Hands.Item == LedgeItem.Briki && !stirring && !Brew.Spilled ? Brew.Water ? Brew.Sugar == 0 ? "Μία ζάχαρη" : "Κι άλλη ζάχαρη (" + Brew.Sugar + ")" : "Πρώτα το νερό" : null, () => { if (Brew.Water && Brew.Sugar < 4) StartCoroutine(AddSpoon(Sugar, true)); });
            Add("cup", On(Cup, .03f), .15f, () => Hands.Item == LedgeItem.Briki && !cupFull && !cupInBasket && Brew.Time > 2f ? "Σέρβιρε" : Free && cupFull && !cupInBasket ? "Πάρε το φλιτζάνι" : null, () =>
            {
                if (Hands.Item == LedgeItem.Briki) { StartCoroutine(Serve()); return; }
                Hands.Take(LedgeItem.Cup, Cup); Sound.At("cup", Cup.position, .7f);
            });
            Add("basket", () => BasketAt, .30f, () => travel > .02f ? null : Hands.Item == LedgeItem.Cup && Day.Step == LedgeStep.Load ? "Βάλε το φλιτζάνι στο καλάθι" : Free && replyWaiting ? "Διάβασε την απάντηση" : Free && noteWaiting ? "Διάβασε το σημείωμα" : Free && coinWaiting ? "Πάρε τα κέρματα" : null, UseBasket, 2.4f);
            Spots.Add(new Spot { Name = "crank", At = () => Crank.position, Size = .32f, Reach = 2.1f, Say = () => !Free ? null : Day.Step == LedgeStep.Fetch && bellIn < 0f && travel > 0f ? "Κράτα πατημένο: φέρε το καλάθι" : Day.Step == LedgeStep.Send ? "Κράτα πατημένο: στείλε το καλάθι" : null, Hold = () => crankUsed = true });
            Add("lantern", On(Lantern, .15f), .15f, () => Free ? "Πάρε τη λάμπα" : null, () => { Hands.Take(LedgeItem.Lantern, Lantern); LanternLight.enabled = true; Sound.At("switch", Lantern.position); });
            Add("binoculars", On(Glasses, .03f), .13f, () => Free ? "Πάρε τα κιάλια" : null, () => { Hands.Take(LedgeItem.Glasses, Glasses); Sound.Here("wood", .3f); });
            Add("radio", On(Radio, .10f), .22f, () => Free ? station == 0 ? "Άνοιξε το ραδιόφωνο" : station == 1 ? "Άλλαξε σταθμό" : "Κλείσε το ραδιόφωνο" : null, () => { station = (station + 1) % 3; Sound.At("switch", Radio.position); if (station > 0) { Sound.Radio.clip = Sound.Clip("tune" + station); Sound.Radio.Play(); } });
            Add("switch", On(Switch, .0f), .14f, () => Free ? lampOn ? "Σβήσε το φως" : "Άναψε το φως" : null, () => { lampOn = !lampOn; Sound.At("switch", Switch.position); });
            Add("phone", On(Phone, .18f), .30f, () => Free ? ringing > 0f ? "Σήκωσε το τηλέφωνο" : "Τηλέφωνο. Δεν χτυπάει" : null, () => { if (ringing > 0f) StartCoroutine(Answer()); });
            Add("chair", () => Chair.position + Vector3.up * .5f, .36f, () => Free && !Sitting ? "Κάτσε" : null, () => { Sitting = true; rock = 0f; Sound.At("wood", Chair.position, .6f); });
            Add("kettle", On(Kettle, .12f), .18f, () => Free ? fire > .3f ? "Βράζει για το τσάι" : "Κρύος" : null, () => { });
            Add("chess", On(Chess, .04f), .26f, () => Free ? moved == 0 ? "Παρτίδα στη μέση. Παίζουν τα άσπρα" : moved == 1 ? "Κάποιος έπαιξε. Εσύ όχι" : "Έπαιξε πάλι. Σου λείπει ο αξιωματικός" : null, () => { });
            Add("mouth", () => Eyes.transform.position + Eyes.transform.forward * .8f, .5f, () => Hands.Item == LedgeItem.Cup && Day.Step == LedgeStep.Drink && Place.y < -.1f ? "Πιες" : null, () => StartCoroutine(Drink()));
            Add("rail", () => Eyes.transform.position + Eyes.transform.forward * .9f, .5f, () => Hands.Item != LedgeItem.Lantern || Place.y > -1.4f || Mathf.Abs(Mathf.DeltaAngle(Yaw, 0f)) > 75f ? null : lampPhase < .5f ? "Σήκωσε τη λάμπα" : "Κατέβασε τη λάμπα", () => { lampPhase = lampPhase < .5f ? 1f : 0f; Sound.Here("wood", .2f); if (lampPhase > .5f && Day.Step == LedgeStep.Lamp) StartCoroutine(Mirror(true)); else if (lampPhase < .5f && Day.Step == LedgeStep.Lower) StartCoroutine(Mirror(false)); });
        }

        private void UseBasket()
        {
            if (Hands.Item == LedgeItem.Cup) { cupInBasket = true; Hands.Put(BasketAt + new Vector3(.05f, .005f, .0f), Quaternion.Euler(0f, 30f, 0f), () => { Cup.SetParent(Basket, true); Sound.At("cup", Cup.position); Day.CupInBasket(); }); return; }
            if (replyWaiting) { replyWaiting = false; Hud.Read(LedgeDay.Orders[Day.Number - 1].Reply); Sound.Here("paper", .8f); return; }
            if (coinWaiting) { coinWaiting = false; Coin.gameObject.SetActive(false); Sound.At("coin", Basket.position); Hud.Say("Δύο κέρματα. Είναι ακόμα ζεστά.", 4f); if (noteWaiting) return; BasketNote.gameObject.SetActive(false); return; }
            if (noteWaiting) { noteWaiting = false; BasketNote.gameObject.SetActive(false); Hud.Read(Day.Order.Note); Sound.Here("paper", .8f); Day.NoteRead(); }
        }

        private IEnumerator Burst() { sparks.Emit(20); var e = flames.emission; for (var t = 0f; t < 1.5f; t += Time.deltaTime) { StoveLight.intensity = 5f * (1f - t / 1.5f) + 1.4f; yield return null; } }

        private IEnumerator Tip(Transform thing, Vector3 to, float angle, string sound, Action middle)
        {
            stirring = true; var at = thing.position; var turn = thing.rotation; var away = Vector3.Cross(Vector3.up, to - at).normalized;
            for (var t = 0f; t < 1f; t += Time.deltaTime * 2.6f) { var e = Mathf.SmoothStep(0f, 1f, t); thing.SetPositionAndRotation(Vector3.Lerp(at, to, e) + Vector3.up * (Mathf.Sin(e * 3.14f) * .05f), Quaternion.AngleAxis(angle * e, away) * turn); yield return null; }
            Sound.At(sound, to); for (var t = 0f; t < .9f; t += Time.deltaTime) yield return null; middle();
            for (var t = 0f; t < 1f; t += Time.deltaTime * 2.6f) { var e = Mathf.SmoothStep(1f, 0f, t); thing.SetPositionAndRotation(Vector3.Lerp(at, to, e) + Vector3.up * (Mathf.Sin(e * 3.14f) * .05f), Quaternion.AngleAxis(angle * e, away) * turn); yield return null; }
            thing.SetPositionAndRotation(at, turn); stirring = false;
        }

        private IEnumerator FillWater()
        {
            if (stirring) yield break; if (Brew.Water || Brew.Spilled) { Brew.Clear(); mix = Vector4.zero; Sound.At("pour", Water.position, .8f, 1.3f); Hud.Say("Καθαρό. Από την αρχή.", 2.5f); yield break; }
            var to = Briki.position + (Water.position - Briki.position).normalized * .20f + Vector3.up * .10f; yield return Tip(Water, to, 62f, "pour", () => { Brew.Water = true; });
        }

        private IEnumerator AddSpoon(Transform from, bool sugar)
        {
            if (stirring) yield break; stirring = true; Spoon.gameObject.SetActive(true); Sound.At("spoon", from.position); Vector3 a = from.position + Vector3.up * .16f, b;
            for (var t = 0f; t < 1f; t += Time.deltaTime * 1.5f) { b = Briki.position + Vector3.up * .115f; var e = Mathf.SmoothStep(0f, 1f, t); Spoon.SetPositionAndRotation(Vector3.Lerp(a, b, e) + Vector3.up * (Mathf.Sin(e * 3.14f) * .06f), Quaternion.Euler(0f, 200f, Mathf.Sin(t * 9f) * 5f)); yield return null; }
            if (sugar) Brew.Sugar++; else Brew.Coffee++; Sound.At("cup", Briki.position, .35f, .8f); for (var t = 0f; t < .8f; t += Time.deltaTime) { b = Briki.position + Vector3.up * .085f; Spoon.SetPositionAndRotation(b + new Vector3(Mathf.Cos(t * 14f), 0f, Mathf.Sin(t * 14f)) * .010f, Quaternion.Euler(0f, 200f, -58f)); yield return null; }
            Spoon.gameObject.SetActive(false); stirring = false;
        }

        private IEnumerator Serve()
        {
            if (stirring) yield break; stirring = true; var words = Brew.Judge(Day.Order.Sugar); Hands.Put(Cup.position + new Vector3(-.085f, .085f, .0f), Quaternion.Euler(0f, 180f, 0f)); while (Hands.Busy) yield return null;
            for (var t = 0f; t < 1f; t += Time.deltaTime * 2f) { Briki.rotation = Quaternion.Euler(0f, 180f, -72f * Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            Sound.At("pour", Cup.position, .9f, 1.2f); CupTop.gameObject.SetActive(true); cupMix = new Vector4(1f, 1f, Mathf.Clamp01(Brew.Foam), 0f); var top = CupTop.localPosition; for (var t = 0f; t < 1.1f; t += Time.deltaTime) { CupTop.localPosition = top + Vector3.down * (.024f * (1f - t / 1.1f)); yield return null; } CupTop.localPosition = top;
            var at = Briki.position; var turn = Briki.rotation; for (var t = 0f; t < 1f; t += Time.deltaTime * 2f) { var e = Mathf.SmoothStep(0f, 1f, t); Briki.SetPositionAndRotation(Vector3.Lerp(at, briki0, e) + Vector3.up * (Mathf.Sin(e * 3.14f) * .06f), Quaternion.Slerp(turn, brikiTurn0, e)); yield return null; }
            Briki.SetPositionAndRotation(briki0, brikiTurn0); Sound.At("copper", briki0, .5f); Brew.Clear(); mix = Vector4.zero; stirring = false;
            if (words != null) { Hud.Say(words + " Πάμε από την αρχή.", 5f); yield return new WaitForSeconds(1.6f); for (var t = 0f; t < .5f; t += Time.deltaTime) yield return null; CupTop.gameObject.SetActive(false); Sound.At("pour", Cup.position, .5f, 1.4f); yield break; }
            cupFull = true; Day.Poured(); Hud.Say("Με καϊμάκι. Έτσι.", 2.6f);
        }

        private IEnumerator Drink()
        {
            if (sipped > 0f) yield break; sipped = 1f; for (var i = 0; i < 3; i++) { for (var t = 0f; t < 1f; t += Time.deltaTime * 1.1f) { Hands.Raise = Mathf.Sin(t * 3.14f) * .55f; if (t > .4f && t - Time.deltaTime * 1.1f <= .4f) Sound.Here("sip", .8f); yield return null; } Hands.Raise = 0f; yield return new WaitForSeconds(.35f); }
            CupTop.gameObject.SetActive(false); cupFull = false; Day.Drunk(); Hud.Say("Στον πάτο, στο κατακάθι, ένα σπίτι πάνω σε έναν γκρεμό.", 6f); Sound.Here("low", .7f); StrangerDown.SetActive(true); Hands.Put(cup0, cupTurn0);
        }

        private IEnumerator Mirror(bool up)
        {
            if (up) { yield return new WaitForSeconds(1.1f); StrangerDown.SetActive(false); StrangerUp.SetActive(true); Day.LampUp(); Hud.Say("Την ίδια στιγμή. Με το ίδιο χέρι.", 4.5f); yield break; }
            yield return new WaitForSeconds(3.4f); Sound.Here("low", 1f); Hud.Say("Εσύ την κατέβασες. Ο άλλος όχι.", 5f); Day.LampDown(); yield return new WaitForSeconds(6f);
            for (var i = 0; i < 9; i++) { Air.Town *= .72f; foreach (var l in AcrossLights) l.intensity *= .72f; yield return new WaitForSeconds(.28f); } yield return new WaitForSeconds(1.8f); StrangerUp.SetActive(false); yield return new WaitForSeconds(1.2f); Sound.At("bell", Basket.position + Vector3.up * 1.4f, 1f); ended = true; Hud.Say("Χτύπησε πάλι το κουδούνι.\n\nΩς εδώ είναι το κομμάτι. Μείνε όσο θες.", 14f); for (var t = 0f; t < 5f; t += Time.deltaTime) { Air.Town = Mathf.MoveTowards(Air.Town, .62f, Time.deltaTime * .13f); yield return null; }
        }

        private IEnumerator Answer()
        {
            ringing = 0f; Sound.At("switch", Phone.position); Sound.Here("line", .8f); yield return new WaitForSeconds(1.8f); Hud.Say("«Παρακαλώ;» λέει κάποιος.", 3f); yield return new WaitForSeconds(3.2f); Hud.Say("Είναι η φωνή σου. Και το κλείνει.", 4.5f); Day.PhoneAnswered(); bellIn = 3f;
        }

        private void Update()
        {
            var real = LedgeInput.Read(sensitivity); var read = Pilot != null ? Pilot() : real; if (Hud == null) return;
            if (read.Menu) { if (Hud.Reading) { Hud.Close(); read.Menu = false; } else Pause(!Paused); }
            if (Paused) { if (read.Move.x != 0f) { sensitivity = Mathf.Clamp(sensitivity + read.Move.x * Time.unscaledDeltaTime, .2f, 3f); Pause(true); } Hud.Tick(true); return; }
            if (Hud.Reading) { if (read.Use || read.Drop) { Hud.Close(); Sound.Here("paper", .5f); } read = new LedgeInput(); }
            var d = Time.deltaTime; Look(read, d); Walk(read, d); Aim(read); Hands.Raise = Hands.Item == LedgeItem.Lantern ? Mathf.MoveTowards(Hands.Raise, lampPhase, d * 1.8f) : sipped > 0f && Hands.Item == LedgeItem.Cup ? Hands.Raise : 0f; if (Hands.Item != LedgeItem.Lantern) lampPhase = 0f;
            if (read.Drop) Drop(); Hands.Tick(read.Look, read.Move.magnitude * (Sitting ? 0f : 1f)); Heat_(d); Move(d); Apply(d); Hud.Goal(Day.Goal(Brew, Hands.Item == LedgeItem.Lantern)); Hud.Tick(false);
        }

        public void Pause(bool on)
        {
            Paused = on; Time.timeScale = on ? 0f : 1f; AudioListener.pause = on; Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = on; if (!on) Hud.Shade(0f);
            Hud.Pause(on ? "Παύση\n\nWASD: περπατάς     Ποντίκι: κοιτάς\nE ή αριστερό κλικ: πιάνεις, ανοίγεις, σερβίρεις\nQ: αφήνεις ό,τι κρατάς     Δεξί κλικ: κοιτάς από κοντά\n\nΕυαισθησία ποντικιού: " + sensitivity.ToString("0.0") + "   (A / D)\n\nEsc: συνέχεια     Alt+F4: έξοδος" : null);
        }

        private void Drop()
        {
            switch (Hands.Item)
            {
                case LedgeItem.Log: Hands.Put(LedgePlan.At(-1.95f, 2.72f, .32f), null, () => Log.gameObject.SetActive(false)); break;
                case LedgeItem.Lantern: LanternLight.enabled = false; Hands.Put(); break;
                case LedgeItem.None: if (Sitting) Sitting = false; break;
                case LedgeItem.Briki: Hands.Put(briki0, brikiTurn0); break;
                case LedgeItem.Cup: if (sipped <= 0f) Hands.Put(cup0, cupTurn0); break;
                default: Hands.Put(); break;
            }
        }

        private void Look(LedgeInput read, float d)
        {
            var glasses = Hands.Item == LedgeItem.Glasses && read.Near; zoom = Mathf.MoveTowards(zoom, read.Near ? 1f : 0f, d * 5f); var field = Mathf.Lerp(66f, glasses ? 9f : 34f, Mathf.SmoothStep(0f, 1f, zoom)); Eyes.fieldOfView = field; Hud.Glass(glasses && zoom > .9f); foreach (var r in Hands.GetComponentsInChildren<Renderer>()) r.enabled = !glasses;
            var k = field / 66f; Yaw += read.Look.x * k; Pitch = Mathf.Clamp(Pitch - read.Look.y * k, -78f, 78f);
        }

        private void Walk(LedgeInput read, float d)
        {
            var wish = Vector2.ClampMagnitude(read.Move, 1f);
            if (Sitting)
            {
                if (wish.sqrMagnitude > .2f) { Sitting = false; Place = new Vector2(.75f, 2.2f); return; }
                rock += d; var lean = Mathf.Sin(rock * 1.6f) * 5f; Eyes.transform.SetPositionAndRotation(Vector3.Lerp(Eyes.transform.position, LedgePlan.At(1.24f, 2.18f + lean * .007f, 1.16f), 1f - Mathf.Exp(-d * 5f)), Quaternion.Euler(Pitch + lean * .5f, Yaw, 0f)); if (Mathf.Abs(Mathf.Sin(rock * .8f)) < .01f) Sound.At("step2", Chair.position, .3f); return;
            }
            var turn = Quaternion.Euler(0f, Yaw, 0f); var go = turn * new Vector3(wish.x, 0f, wish.y) * ((read.Slow ? 1f : 2.15f) * d); var was = Place; Place = LedgePlan.Move(Place, new Vector2(-go.x, -go.z)); var far = (Place - was).magnitude; bob += far * 5.2f; stepped += far; if (stepped > .68f) { stepped = 0f; Sound.At(UnityEngine.Random.value < .3f ? "step2" : "step1", LedgePlan.At(Place.x, Place.y, 0f), .42f); }
            Eyes.transform.SetPositionAndRotation(Vector3.Lerp(Eyes.transform.position, Head(), Eyes.transform.position.y < 1.5f ? 1f - Mathf.Exp(-d * 7f) : 1f), Quaternion.Euler(Pitch, Yaw, 0f));
        }

        private void Aim(LedgeInput read)
        {
            Spot best = null; var score = 1f; var eye = Eyes.transform.position; var dir = Eyes.transform.forward;
            if (!Hud.Reading && !Hands.Busy)
                foreach (var s in Spots)
                {
                    var to = s.At() - eye; var far = to.magnitude; if (far > s.Reach) continue; var along = Vector3.Dot(to, dir); if (along < .1f) continue; var off = (to - dir * along).magnitude / s.Size; if (off > 1f || off > score) continue; if (s.Say() == null) continue; if (s.Name == "mouth" || s.Name == "rail") { if (best != null) continue; off = .99f; }
                    best = s; score = off;
                }
            Under = best; Hud.Prompt(best?.Say()); if (best == null) return; if (read.Use) best.Use?.Invoke(); if (read.Hold) best.Hold?.Invoke();
        }

        private void Heat_(float d)
        {
            if (fire > .1f) fire = Mathf.MoveTowards(fire, 1f, d * .11f); if (heat > .3f) heat = Mathf.MoveTowards(heat, 1f, d * .2f);
            if (onCoals) { if (Brew.Tick(d, heat)) { Sound.At("hiss", Tray.position, 1f); steam.Emit(30); Hud.Say("Χύθηκε.", 2.5f); } } else if (Hands.Item == LedgeItem.Briki) Brew.Tick(d, 0f);
            if (bellIn >= 0f) { bellIn -= d; if (bellIn < 0f) { if (Day.Number == 2 && Day.Step == LedgeStep.Phone) { ringing = 1f; } else Ring(); } }
            var hot = onCoals ? Mathf.Clamp01(Brew.Time / LedgeBrew.Quiet) : 0f; mix = Vector4.MoveTowards(mix, new Vector4(1f, Brew.Coffee > 0 ? 1f : 0f, Brew.Foam, hot), d * 1.4f); mix.z = Brew.Foam;
        }

        private void Ring() { Sound.At("bell", SheaveNear.position, 1f); noteWaiting = true; BasketNote.gameObject.SetActive(true); }

        private void Move(float d)
        {
            var towards = Day.Step == LedgeStep.Fetch ? -1f : Day.Step == LedgeStep.Send ? 1f : 0f; var turning = crankUsed && towards != 0f; crankUsed = false; spin = Mathf.MoveTowards(spin, turning ? 1f : 0f, d * 3f); travel = Mathf.Clamp01(travel + towards * spin * d / 6.5f); Hud.Progress(turning ? towards < 0f ? 1f - travel : travel : 0f);
            Crank.Rotate(Vector3.right, -towards * spin * 300f * d, Space.World); foreach (var s in new[] { SheaveNear, SheaveFar }) s.Rotate(Vector3.right, -towards * spin * 340f * d, Space.World); Sound.Crank.volume = spin * .7f; Sound.Rope.volume = spin * .45f;
            if (travel <= 0f && Day.Step == LedgeStep.Fetch) { Day.BasketHere(); Sound.At("wood", Basket.position, .7f); } if (travel >= 1f && Day.Step == LedgeStep.Send) { Day.BasketThere(); StartCoroutine(Across()); }
            var u = Mathf.SmoothStep(0f, 1f, travel); var hang = Vector3.Lerp(HookNear, HookFar, u) + Vector3.down * (1.1f * 4f * u * (1f - u)); var t = Time.time; var push = Mathf.Lerp(.5f, 2.2f, 4f * u * (1f - u)) + spin; Basket.SetPositionAndRotation(hang, Quaternion.Euler(Mathf.Sin(t * 1.3f) * push * 1.6f, 6f + Mathf.Sin(t * .4f) * 5f, Mathf.Sin(t * 1.07f + 1f) * push)); 
            for (var i = 0; i <= 40; i++) { var v = i / 40f; var p = Vector3.Lerp(HookNear, HookFar, v) + Vector3.up * .02f; float dip = v < u ? 1.1f * 4f * u * (1f - u) * (u > 0f ? v / u : 0f) : 1.1f * 4f * u * (1f - u) * (u < 1f ? (1f - v) / (1f - u) : 0f); line.SetPosition(i, p + Vector3.down * dip); line2.SetPosition(i, p + new Vector3(0f, .46f - .9f * 4f * v * (1f - v), 0f)); }
        }

        private IEnumerator Across()
        {
            Sound.At("bell", SheaveFar.position, .8f); yield return new WaitForSeconds(2.4f); Cup.gameObject.SetActive(false); yield return new WaitForSeconds(2.2f); answerAt = new Vector3(Day.Number == 0 ? 7.4f : -7.2f, Day.Number == 0 ? 5.4f : 4.2f, LedgePlan.Gorge - 1f);
            for (var t = 0f; t < 1f; t += Time.deltaTime * 1.4f) { answer = t * (UnityEngine.Random.value < .15f ? .3f : 1f); Air.Answer = new Vector4(answerAt.x, answerAt.y, answerAt.z, answer); Air.Town = Mathf.MoveTowards(Air.Town, .36f + .09f * (Day.Number + 1), Time.deltaTime * .1f); yield return null; } Air.Answer = new Vector4(answerAt.x, answerAt.y, answerAt.z, 1f);
            yield return new WaitForSeconds(2f); Cup.gameObject.SetActive(true); Cup.SetParent(Basket.parent, true); CupTop.gameObject.SetActive(false); Cup.SetPositionAndRotation(cup0, cupTurn0); cupFull = cupInBasket = false; Day.Answered(); replyWaiting = coinWaiting = true; Coin.gameObject.SetActive(true); BasketNote.gameObject.SetActive(true); ShiftChess(); if (Day.Step == LedgeStep.Phone) { bellIn = 1.5f; yield return new WaitForSeconds(1.6f); } else bellIn = .6f;
        }

        private void ShiftChess() { moved++; var pieces = Chess.GetComponentsInChildren<MeshRenderer>(); var n = 0; foreach (var p in pieces) { if (!p.name.Contains(moved == 1 ? "knight" : "bishop") || !p.name.Contains(moved == 1 ? "white" : "black")) continue; if (n++ > 0) break; if (moved == 1) p.transform.position += p.transform.right * .03f + Vector3.forward * .055f; else p.gameObject.SetActive(false); } }

        private void Apply(float d)
        {
            var t = Time.time; var flick = .82f + .12f * Mathf.PerlinNoise(t * 5.2f, .3f) + .14f * Mathf.PerlinNoise(t * 13f, 2f); StoveLight.enabled = fire > .05f; StoveLight.intensity = Mathf.Lerp(StoveLight.intensity, fire * 2.3f * flick, 1f - Mathf.Exp(-d * 14f)); CoalLight.enabled = heat > .05f || onCoals; CoalLight.intensity = heat * .50f * (.9f + .16f * Mathf.PerlinNoise(t * 1.6f, 7f));
            RoomLamp.enabled = lampOn; if (fill == null) fill = GameObject.Find("Room fill").GetComponent<Light>(); fill.enabled = lampOn; RoomLamp.intensity = 3.8f * (.985f + .015f * Mathf.Sin(t * 47f)); LampGlow.SetColor("_EmissionColor", lampOn ? new Color(1f, .66f, .34f) * 4f : Color.black); Coals.SetFloat("_Heat", 1f); trayCoals.SetFloat("_Heat", heat); stoveCoals.SetFloat("_Heat", fire);
            var e = flames.emission; e.rateOverTime = fire * 26f; e = sparks.emission; e.rateOverTime = heat * 2.2f; e = steam.emission; e.rateOverTime = Brew.Water ? Mathf.Clamp01(Brew.Time / 7f) * 14f : 0f; e = cupSteam.emission; e.rateOverTime = cupFull ? 7f : 0f; e = kettleSteam.emission; e.rateOverTime = Mathf.Clamp01(fire * 2f - .8f) * 12f;
            BrikiTop.gameObject.SetActive(Brew.Water || Brew.Coffee > 0); BrikiTop.localPosition = new Vector3(0f, .046f + .026f * Mathf.Clamp01(Brew.Foam), 0f); var r = Mathf.Lerp(.0315f, .0305f, Brew.Foam); if (Brew.Foam > .3f && Brew.Foam < .75f) r = .0268f; BrikiTop.localScale = new Vector3(r, 1f, r); Mixture.SetVector("_Mix", mix); cupMixture.SetVector("_Mix", cupMix);
            void Fade(AudioSource s, float to, float speed = 1f) => s.volume = Mathf.MoveTowards(s.volume, to, d * speed); Fade(Sound.Fire, fire * .75f); Fade(Sound.Coals, heat * .16f); Fade(Sound.Boil, onCoals ? Mathf.Clamp01(Brew.Time / LedgeBrew.Quiet) * .28f + Brew.Foam * .5f : 0f, 1.2f); Sound.Boil.pitch = .8f + Brew.Foam * .5f; Fade(Sound.Kettle, Mathf.Clamp01(fire * 2f - .9f) * .16f); Fade(Sound.Radio, station > 0 ? .55f : 0f, 2f); Fade(Sound.Wind, Place.y < .1f ? .40f : .15f, .6f); Fade(Sound.Town, Place.y < .1f ? .5f : .28f, .6f);
            if (ringing > 0f) { ringing += d; Sound.Phone.volume = .85f; PhoneLight.enabled = Mathf.Sin(t * 12f) > 0f && ringing % 3.2f < 1.6f; } else { Sound.Phone.volume = 0f; PhoneLight.enabled = false; if (Sound.Phone.isPlaying && Day.Step != LedgeStep.Phone) Sound.Phone.Stop(); }
            LanternLight.intensity = 2.0f * flick; if (Day.Step == LedgeStep.Wait) Air.Wind = Mathf.MoveTowards(Air.Wind, .34f, d * .02f);
        }
    }
}
