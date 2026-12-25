using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StorybookFarm.Rim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.Gorge
{
    public struct GorgeHands { public Vector2 Move, Look; public bool Run, Use, Raise, Menu, Bag, Eye; }

    /// <summary>Hands and eyes: it turns keys into inputs, shows what the rules answer and never decides anything itself.</summary>
    public sealed class GorgeClient : MonoBehaviour
    {
        public GorgeLook Look; public GorgeHud Hud; public Font Font;
        public IGorgeLink Link { get; private set; } public Func<GorgeHands> Source; public Func<GorgeInput?> Puppet; public float Yaw, Pitch = 8f; public int Speed = 1; public bool Close_ { get; private set; } public GorgeOffer Offer { get; private set; }
        private float _rest, _distance = 3.2f, _sensitivity, _dark = 1f, _aside = .42f; private Vector3 _eye; private int _seq, _day; private GorgeHands _now; private bool _paused; private string _open;
        private GorgeGame Game => Link.Game; private PlayerState Me => Game.Find(Link.Me); public bool Paused => _paused;

        public static string Arg(string name) { var a = Environment.GetCommandLineArgs(); var i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        public static bool Has(string name) => Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;

        private void Awake()
        {
            QualitySettings.vSyncCount = 1; Application.targetFrameRate = -1; _sensitivity = PlayerPrefs.GetFloat("gorge.look", 1f); AudioListener.volume = PlayerPrefs.GetFloat("gorge.sound", .8f); Close_ = PlayerPrefs.GetInt("gorge.eyes", 0) == 1;
            Link = new GorgeAlone(Arg("-gorgeSave") ?? Path.Combine(Application.persistentDataPath, "gorge", "farm.json"), "Εσύ"); Look.Begin(Game); Look.Next(); var b = Me.body; Yaw = b.yaw; _eye = new Vector3(b.x, b.y + 1.25f, b.z); _day = Game.State.day; if (Source == null) Source = Read; if (!Application.isEditor) StartCoroutine(Fill());
        }
        private void Start() { if (Link.Trouble != null) Hud.Say(Link.Trouble, 8f); if (Game.State.notes.Count == 0) Hud.Say("Χτυπάει το κόκκινο τηλέφωνο, στην άκρη του γκρεμού.", 7f); Hud.Hint(null); }

        private IEnumerator Fill()
        {
            if (!Has("-screen-width") && !Application.isMobilePlatform) { var main = Display.main; Screen.SetResolution(main.systemWidth, main.systemHeight, FullScreenMode.FullScreenWindow); yield return null; yield return null; }
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset) asset.renderScale = RimSharp.Share(Screen.width, Screen.height);
        }

        private GorgeHands Read()
        {
            var r = RimInput.Read(_sensitivity); var k = Keyboard.current; var p = Gamepad.current; var click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !(k != null && k.eKey.wasPressedThisFrame);
            return new GorgeHands { Move = r.Move, Look = r.Look, Run = r.Run, Use = r.Use && !(click && (Hud.Open || Hud.Reading)), Raise = r.Raise, Menu = r.Menu, Bag = k != null && k.tabKey.wasPressedThisFrame || p != null && p.buttonNorth.wasPressedThisFrame, Eye = k != null && k.vKey.wasPressedThisFrame || p != null && p.rightStickButton.wasPressedThisFrame };
        }

        // ---- every frame ----

        private void Update()
        {
            _now = Source(); var step = Mathf.Min(.1f, Time.unscaledDeltaTime); var busy = Hud.Open || Hud.Reading;
            if (_now.Menu) { if (busy) Hud.Close(); else Pause(); } else if (_now.Bag) { if (busy) Hud.Close(); else Bag(); } else if (_now.Use) { if (Hud.Reading) Hud.Close(); else if (!busy) Use(); }
            if (_now.Eye) { Close_ = !Close_; PlayerPrefs.SetInt("gorge.eyes", Close_ ? 1 : 0); } busy = Hud.Open || Hud.Reading; Cursor.lockState = busy ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = busy;
            if (!busy && Puppet == null) { Yaw += _now.Look.x; Pitch = Mathf.Clamp(Pitch - _now.Look.y, -50f, 66f); }
            if (!_paused || !Link.Alone) { _rest += step * Speed; var most = Speed * 4; while (_rest >= GorgeGame.Tick && most-- > 0) { _rest -= GorgeGame.Tick; Tick(busy); } if (most <= 0) _rest = 0f; }
            Look.Show(Link.Me, Mathf.Clamp01(_rest / GorgeGame.Tick), _paused && Link.Alone ? 0f : step, Yaw, Pitch, _now.Raise); Eyes(step); Words(step);
        }

        private void Tick(bool busy)
        {
            var b = Me.body; GorgeInput input; var led = Puppet?.Invoke();
            if (led.HasValue) { input = led.Value; Yaw = Mathf.LerpAngle(Yaw, input.yaw, .06f); input.pitch = Pitch; }
            else { var m = busy ? Vector2.zero : Vector2.ClampMagnitude(_now.Move, 1f); var way = Quaternion.Euler(0f, Yaw, 0f) * new Vector3(m.x, 0f, m.y); input = new GorgeInput { mx = way.x, mz = way.z, run = _now.Run, up = b.mode == Mode.Climb ? Mathf.Abs(m.y) > .3f ? Mathf.Sign(m.y) : 0f : 0f, yaw = Yaw, pitch = Pitch, seq = ++_seq }; }
            Link.Step(input); Look.Next(); foreach (var e in Link.Take()) Happened(e); Offer = Game.Offer(Link.Me); if (Game.State.day != _day) { _day = Game.State.day; _dark = 1.35f; Yaw = Me.body.yaw; }
        }

        private void Happened(GorgeEvent e)
        {
            Look.Happened(e); var mine = e.who == null || e.who == Link.Me; var thing = e.kind == "join" || e.kind == "leave" ? Game.Find(e.who)?.name : e.key;
            if (e.kind == "morning") { if (Game.State.rain) Hud.Say(GorgeText.Of("is.rain")); return; } if (e.kind == "join" && mine || !GorgeText.Has("is." + e.kind) || !mine && e.kind != "join" && e.kind != "leave") return; Hud.Say(GorgeText.Of("is." + e.kind, thing));
        }

        private void Eyes(float step)
        {
            var self = Look.Actor(Link.Me); if (self == null) return; var b = Me.body; var view = Look.View.transform; var turn = Quaternion.Euler(Pitch, Yaw, 0f); self.Hide(Close_ && b.mode != Mode.Sleep);
            var head = self.At + Vector3.up * (b.mode == Mode.Sleep ? .8f : 1.25f); if ((head - _eye).sqrMagnitude > 9f) _eye = head; _eye = Vector3.Lerp(_eye, head, 1f - Mathf.Exp(-16f * step)); if (Close_ && b.mode != Mode.Sleep) { view.SetPositionAndRotation(_eye + Vector3.up * .08f, turn); return; }
            var side = turn * Vector3.right; var room = Free(_eye, side, .5f); _aside = Mathf.Lerp(_aside, Mathf.Min(.42f, room), 1f - Mathf.Exp(-8f * step)); var centre = _eye + side * _aside; var wish = Mathf.Lerp(b.mode == Mode.Climb ? 3.9f : 3.2f, 2.2f, self.Courier.Raise) * (Pitch < 0f ? 1f + Pitch / 90f : 1f); var free = Free(centre, turn * Vector3.back, wish); _distance = free < _distance ? free : Mathf.Lerp(_distance, free, 1f - Mathf.Exp(-3.5f * step)); view.SetPositionAndRotation(centre + turn * Vector3.back * _distance, turn);
        }
        private static float Free(Vector3 from, Vector3 way, float wish) => Physics.SphereCast(from, .17f, way, out var hit, wish) ? Mathf.Max(.05f, hit.distance - .03f) : wish;

        private void Words(float step)
        {
            var s = Game.State; var minutes = (int)s.clock % 1440; var d = s.debt; var left = d.day - s.day; var due = d.left < 1 ? "Χωρίς χρέος" : d.due < 1 ? "Δόση πληρωμένη" : $"Δόση {d.due}, " + (left <= 0 ? "ως απόψε" : left == 1 ? "ως αύριο" : $"σε {left} μέρες"); Hud.Day($"Μέρα {s.day}   {minutes / 60:00}:{minutes / 10 * 10 % 60:00}   {s.coins} λεφτά", due, d.due > 0 && left <= 0);
            _dark = Mathf.MoveTowards(_dark, 0f, step * .55f); Hud.Shade(Mathf.Max(Mathf.Clamp01(_dark), Hud.Open ? .45f : 0f)); var b = Me.body; Hud.Breath(b.breath / GorgeWalk.FullBreath, b.mode == Mode.Climb || b.breath < GorgeWalk.MostBreath(b) - 25f);
            string hint = null; if (Me.holding != null) hint = "E  Άφησε το σκοινί"; else if (b.mode == Mode.Climb) hint = b.slipping ? "Γλιστράς" : b.breath < 25f ? "Η ανάσα σου τελειώνει" : null; else if (Offer != null) hint = "E  " + Say(Offer); Hud.Hint(hint);
        }

        public string Say(GorgeOffer o)
        {
            if (o.Verb == "climb") { var c = Game.Place.Climb(o.Target); return GorgeText.Of(Mathf.Abs(Me.body.y - c.Foot.y) < 1f ? "do.climbUp" : "do.climbDown") + (c.Kind == "rope" ? " από το σκοινί" : " τη σκάλα"); }
            var words = GorgeText.Of("do." + o.Verb); if (o.Item == GorgeItems.Coffee) return words + " έναν ζεστό καφέ, 9 λεφτά"; return o.Item != null ? words + ": " + GorgeText.Of(o.Item) : words;
        }

        // ---- doing things ----

        public void Use()
        {
            if (Me.holding != null) { Act("holdRope", Me.holding); return; } var o = Offer; if (o == null) return; if (!o.Ok) { Hud.Say(GorgeText.Of(o.Why), 2.5f); return; }
            switch (o.Verb) { case "chest": Chest(o.Target); return; case "shop": Shop(o.Target); return; case "cook": Stove(o.Target); return; case "hoist": Hoist(o.Target); return; case "pay": Lender(o.Target); return; default: Act(o.Verb, o.Target, o.Item); return; }
        }

        private void Act(string verb, string target = null, string item = null, int n = 1, Action then = null) => Link.Do(new GorgeAct { verb = verb, target = target, item = item, n = n }, r =>
        {
            if (r.Ok && verb == "read") Hud.Note(GorgeText.Of(r.Key), "E  Δίπλωσέ το"); else if (!string.IsNullOrEmpty(r.Key)) Hud.Say(GorgeText.Of(r.Key), verb == "answer" ? 6f : 3f); then?.Invoke();
        });

        private void Panel(string id, string title, string under, List<PanelRow> rows) { _open = id; if (rows.Count == 0) rows.Add(new PanelRow { Text = "Δεν υπάρχει τίποτα εδώ.", Off = true }); rows.Add(new PanelRow { Text = "Κλείσε", Do = Hud.Close }); Hud.List(title, under, rows, () => { _open = null; _paused = false; AudioListener.pause = false; }); }
        private string Load => $"Καλάθι {GorgeItems.Weight(Me.basket)} από {GorgeItems.Room}"; private static string Times(int n) => n > 1 ? "×" + n : null;
        private static bool Food(string id) { var k = GorgeItems.Of(id)?.Kind; return k == "food" || k == "crop"; }

        public void Bag()
        {
            var rows = new List<PanelRow>(); foreach (var s in Me.basket.ToArray())
            {
                var id = s.id; if (Food(id)) rows.Add(new PanelRow { Text = "Φάε: " + GorgeText.Of(id), Value = Times(s.n), Do = () => Act("eat", null, id, 1, Bag) }); else if (id == GorgeItems.Coffee) rows.Add(new PanelRow { Text = "Πιες: " + GorgeText.Of(id), Value = Times(s.n), Do = () => Act("drink", null, id, 1, Bag) });
                else if (id == GorgeItems.Parcel) foreach (var x in Game.State.parcels) { if (x.by == Link.Me) rows.Add(new PanelRow { Text = "Δέμα: " + House(x.to), Value = x.left > 0f ? $"{Mathf.CeilToInt(x.left)} λεπτά" : "άργησε", Off = true }); } else rows.Add(new PanelRow { Text = GorgeText.Of(id), Value = Times(s.n), Off = true });
            }
            Panel("bag", "Το καλάθι σου", Load + (Me.fed ? ". Έχεις φάει δικό σου φαγητό σήμερα." : ". Σήμερα δεν έχεις φάει κάτι δικό σου."), rows);
        }
        public string House(string spot) => spot == "houseA" ? "απέναντι, το αριστερό σπίτι" : spot == "houseB" ? "απέναντι, δίπλα στη σκάλα" : spot == "houseC" ? "απέναντι, το χαμηλό" : spot == "houseD" ? "στο σοκάκι, κάτω από την πλατεία" : "απέναντι, με το κάτω τελεφερίκ";

        private void Chest(string at)
        {
            var rows = new List<PanelRow>(); foreach (var s in Me.basket.ToArray()) { var id = s.id; if (id == GorgeItems.Parcel) continue; var n = s.n; rows.Add(new PanelRow { Text = "Βάλε: " + GorgeText.Of(id), Value = Times(n), Do = () => Act("put", at, id, n, () => Chest(at)) }); }
            foreach (var s in Game.State.chest.ToArray()) { var id = s.id; rows.Add(new PanelRow { Text = "Πάρε: " + GorgeText.Of(id), Value = Times(s.n), Do = () => Act("take", at, id, 1, () => Chest(at)) }); } Panel("chest", "Μπαούλο", Load, rows);
        }

        private void Shop(string at)
        {
            var rows = new List<PanelRow>(); foreach (var s in Me.basket.ToArray()) { var id = s.id; var price = Game.Price(id); if (price < 1) continue; var n = s.n; rows.Add(new PanelRow { Text = "Πούλησε: " + GorgeText.Of(id), Value = n > 1 ? $"{n} × {price} λεφτά" : $"{price} λεφτά", Do = () => Act("sell", at, id, n, () => Shop(at)) }); }
            foreach (var d in GorgeItems.All.Where(i => i.Cost > 0)) { var id = d.Id; rows.Add(new PanelRow { Text = "Αγόρασε: " + GorgeText.Of(id), Value = $"{d.Cost} λεφτά", Off = Game.State.coins < d.Cost, Do = () => Act("buy", at, id, 1, () => Shop(at)) }); } Panel("shop", "Μαγαζί", $"Έχεις {Game.State.coins} λεφτά. {Load}.", rows);
        }

        private void Stove(string at)
        {
            var rows = new List<PanelRow>(); foreach (var d in GorgeItems.Dishes) { var id = d.Id; var short_ = d.Needs.Any(n => GorgeItems.Count(Me.basket, n.id) + GorgeItems.Count(Game.State.chest, n.id) < n.n); rows.Add(new PanelRow { Text = GorgeText.Of(id), Value = string.Join(", ", d.Needs.Select(n => n.n + " " + GorgeText.Of(n.id))), Off = short_, Do = () => Act("cook", at, id, 1, () => Stove(at)) }); } Panel("stove", "Κουζίνα", "Παίρνεις τα υλικά από το καλάθι και το μπαούλο.", rows);
        }

        private void Hoist(string at)
        {
            var h = Game.State.hoists.First(x => x.id == at); if (h.left > 0f) { Hud.Close(); return; } var rows = new List<PanelRow>(); if (h.load.Count > 0) rows.Add(new PanelRow { Text = "Στείλε το πάνω", Value = string.Join(", ", h.load.Select(s => GorgeText.Of(s.id))), Do = () => Act("send", at, null, 1, Hud.Close) });
            foreach (var s in Me.basket.ToArray()) { var id = s.id; if (id == GorgeItems.Parcel) continue; rows.Add(new PanelRow { Text = "Φόρτωσε: " + GorgeText.Of(id), Value = Times(s.n), Do = () => Act("load", at, id, 1, () => Hoist(at)) }); } foreach (var s in h.load.ToArray()) { var id = s.id; rows.Add(new PanelRow { Text = "Βγάλε: " + GorgeText.Of(id), Value = Times(s.n), Do = () => Act("unload", at, id, 1, () => Hoist(at)) }); }
            var risk = Game.Risk(at); Panel("hoist", "Αναβατόριο", risk > 0f ? "Φτάνει μόνο του στη φάρμα. Στον δρόμο μπορεί κάποιος να πάρει κάτι." : "Κάποιος δικός σου περιμένει πάνω. Θα φτάσουν όλα.", rows);
        }

        private void Lender(string at)
        {
            var d = Game.State.debt; var rows = new List<PanelRow>(); if (d.due > 0) rows.Add(new PanelRow { Text = "Πλήρωσε τη δόση", Value = $"{d.due} λεφτά", Off = Game.State.coins < d.due, Do = () => Act("pay", at, null, d.due, () => Lender(at)) });
            foreach (var n in new[] { 20, 100 }) { var k = Mathf.Min(n, d.left); if (d.left > 0) rows.Add(new PanelRow { Text = "Δώσε απέναντι στο χρέος", Value = $"{k} λεφτά", Off = Game.State.coins < k, Do = () => Act("pay", at, null, k, () => Lender(at)) }); } Panel("pay", "Ο δανειστής", d.left > 0 ? $"Χρωστάς {d.left} λεφτά. Έχεις {Game.State.coins}." : "Δεν χρωστάς τίποτα.", rows);
        }

        public void Pause()
        {
            _paused = true; AudioListener.pause = Link.Alone; string Share(float v) => Mathf.RoundToInt(v * 100f) + "%"; void Turn(string key, float now, float[] steps, Action<float> set) { var i = Array.FindIndex(steps, v => v > now + .01f); var v = steps[i < 0 ? 0 : i]; PlayerPrefs.SetFloat(key, v); set(v); Pause(); }
            var rows = new List<PanelRow> { new PanelRow { Text = "Κάμερα", Value = Close_ ? "από τα μάτια σου" : "πίσω σου", Do = () => { Close_ = !Close_; PlayerPrefs.SetInt("gorge.eyes", Close_ ? 1 : 0); Pause(); } }, new PanelRow { Text = "Ταχύτητα ματιάς", Value = Share(_sensitivity), Do = () => Turn("gorge.look", _sensitivity, new[] { .4f, .7f, 1f, 1.4f, 2f }, v => _sensitivity = v) }, new PanelRow { Text = "Ήχος", Value = Share(AudioListener.volume), Do = () => Turn("gorge.sound", AudioListener.volume, new[] { 0f, .25f, .5f, .8f, 1f }, v => AudioListener.volume = v) }, new PanelRow { Text = "Βγες από το παιχνίδι", Value = "αποθηκεύεται", Do = Application.Quit } };
            Panel("pause", "Παύση", "WASD περπάτημα, Shift τρέξιμο, E ό,τι βλέπεις μπροστά σου, Tab το καλάθι, V κάμερα, δεξί κλικ η λάμπα.", rows);
        }

        private void OnApplicationPause(bool away) { if (away && Link != null) Link.Close(); }
        private void OnApplicationQuit() => Link?.Close();
    }
}
