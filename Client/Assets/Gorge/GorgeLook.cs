using System;
using System.Collections.Generic;
using StorybookFarm.Rim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.Gorge
{
    [Serializable] public struct NamedPart { public string Id; public GameObject What; }

    /// <summary>The light and the air at one height of the gorge.</summary>
    [Serializable]
    public struct GorgeMood { public float Height; [ColorUsage(false, true)] public Color Sky, Side, Deep, Back, AirMoon, AirSky, AirDeep, AirViolet, Moon; public float Thick, ThickBelow, MoonPower; }

    /// <summary>
    /// How the game looks. It holds parts by name and moves them after the state; it decides nothing.
    /// Another style is another scene that fills the same names.
    /// </summary>
    public sealed class GorgeLook : MonoBehaviour
    {
        public NamedPart[] Parts = new NamedPart[0], Templates = new NamedPart[0]; public GorgeMood[] Moods = new GorgeMood[0]; public GorgeMood Day, Dusk; public RimAir Air; public Camera View; public Volume Grade; public RimSound Sound; public GorgeCrowd Crowd; public GorgeStream Stream;
        private readonly Dictionary<string, GameObject> _parts = new Dictionary<string, GameObject>(), _templates = new Dictionary<string, GameObject>(), _live = new Dictionary<string, GameObject>(); private readonly Dictionary<string, string> _what = new Dictionary<string, string>();
        private readonly Dictionary<string, GorgeActor> _actors = new Dictionary<string, GorgeActor>(); private GorgeGame _game; private string _me; private MaterialPropertyBlock _cloth; private Vignette _vignette; private AudioLowPassFilter _muffle; private float _blank, _grey, _deaf, _tired, _now; private readonly Dictionary<string, Quaternion> _rest = new Dictionary<string, Quaternion>(); private bool _open;
        /// <summary>A foot of somebody touched the ground or left it, on the frame where it is seen. True for the player at this screen.</summary>
        public event System.Action<GorgeFootEvent, bool> Trod;

        /// <summary>The way a basket goes up to the farm: out over the gorge, up, and in at the edge.</summary>
        public static Vector3[] HoistWay(GorgePlace place, string id) { P3 a = place.Spot(id).At, b = place.Spot("hoist0").At; return new[] { new Vector3(a.x, a.y, a.z), new Vector3(a.x, a.y + 2.2f, 12.5f), new Vector3(a.x, Mathf.Max(a.y + 3f, -20f), 12.5f), new Vector3(b.x, Mathf.Max(a.y + 3f, -19f), 12.5f), new Vector3(b.x, -3f, 12.5f), new Vector3(b.x, b.y, b.z + 1.9f) }; }
        private static Vector3 Along(Vector3[] way, float k) { var all = 0f; for (var i = 1; i < way.Length; i++) all += (way[i] - way[i - 1]).magnitude; var left = k * all; for (var i = 1; i < way.Length; i++) { var l = (way[i] - way[i - 1]).magnitude; if (left <= l || i == way.Length - 1) return Vector3.Lerp(way[i - 1], way[i], left / l); left -= l; } return way[0]; }

        // Names are put together once and kept: this runs in every frame, and a new string each time would have to be swept up.
        private readonly Dictionary<(string, string), string> _names = new Dictionary<(string, string), string>(); internal string Of(string a, string b) { if (!_names.TryGetValue((a, b), out var s)) _names[(a, b)] = s = a + b; return s; } private static readonly string[] Digits = { "/0", "/1", "/2", "/3" }; private readonly Dictionary<string, Vector3[]> _ways = new Dictionary<string, Vector3[]>();

        // ---- what a level's own scene brings ----

        private readonly List<GorgeLevelView> _views = new List<GorgeLevelView>(); private GorgeRigs _rigs; private GorgeHullView _hulls; private GorgeTugView _tugs; private GorgeCragView _crags; private GorgeRopeView _ropes; private GorgeWeightView _weights; private GorgeTankView _tanks; private GorgeMachineSound _machines; private GorgeSwingView _swings; private float _press; public IEnumerable<string> Known => _parts.Keys;
        /// <summary>A copy of a shape that is made while playing, or null when nobody has drawn one.</summary>
        public GameObject Copy(string template) { if (!_templates.TryGetValue(template, out var t)) return null; var o = Instantiate(t, transform); o.name = template; return o; }

        public bool HasForm(string template) => _templates.ContainsKey(template);
        public void Add(GorgeLevelView v)
        {
            _views.Add(v); foreach (var p in v.Parts) { _parts[p.Id] = p.What; if (p.Id.StartsWith("phone/")) _rest[p.Id] = p.What.transform.rotation; } foreach (var t in v.Templates) { _templates[t.Id] = t.What; t.What.SetActive(false); } if (Air != null) { var all = new List<Light>(Air.Lamps); all.AddRange(v.Lamps); all.RemoveAll(l => l == null); Air.Lamps = all.ToArray(); } _rigs?.Clear(); Anew(v); v.Begin(this, _game);
        }
        public void Remove(GorgeLevelView v)
        {
            v.End(); _views.Remove(v); foreach (var p in v.Parts) if (_parts.TryGetValue(p.Id, out var o) && o == p.What) { _parts.Remove(p.Id); _rest.Remove(p.Id); } foreach (var t in v.Templates) if (_templates.TryGetValue(t.Id, out var o) && o == t.What) _templates.Remove(t.Id); foreach (var t in Templates) if (!_templates.ContainsKey(t.Id)) _templates[t.Id] = t.What; foreach (var other in _views) foreach (var t in other.Templates) _templates[t.Id] = t.What; Anew(v); if (Air != null) { var gone = new HashSet<Light>(v.Lamps); var all = new List<Light>(Air.Lamps); all.RemoveAll(l => l == null || gone.Contains(l)); Air.Lamps = all.ToArray(); } _rigs?.Clear();
        }

        // What stands there in a shape this level brought, or takes with it, is made again in the shape that counts now.
        private void Anew(GorgeLevelView v) { foreach (var t in v.Templates) foreach (var id in new List<string>(_what.Keys)) if (_what[id] == t.Id) { _what.Remove(id); if (_live.TryGetValue(id, out var o)) { Destroy(o); _live.Remove(id); } } }

        public GameObject Part(string id) => _parts.TryGetValue(id, out var p) ? p : null;
        public GorgeActor Actor(string key) => _actors.TryGetValue(key, out var a) ? a : null;

        // The coat of the second, third and fourth of a farm. The first keeps the coat they always had.
        private static readonly Color[] Lit = { new Color(.56f, .30f, .15f), new Color(.42f, .22f, .38f), new Color(.40f, .44f, .18f) };

        /// <summary>Shows another farm from now on: the own one, or a friend's.</summary>
        public void Use(GorgeGame game, string me)
        {
            foreach (var a in _actors.Values) { a.Courier.Flame.enabled = false; Destroy(a.gameObject); } _actors.Clear(); if (_other != null) { Destroy(_other.gameObject); _other = null; } _game = game; _me = me; (_rigs ??= new GorgeRigs(this)).Clear(); (_hulls ??= new GorgeHullView(this)).Clear(); (_tugs ??= new GorgeTugView(this)).Clear(); (_crags ??= new GorgeCragView(this)).Clear(); (_ropes ??= new GorgeRopeView(this)).Clear(); (_weights ??= new GorgeWeightView(this)).Clear(); (_tanks ??= new GorgeTankView(this)).Clear(); _machines ??= new GorgeMachineSound(transform); (_swings ??= new GorgeSwingView(this)).Clear(); foreach (var v in _views) v.Begin(this, game); Next();
        }

        private void Dress(GorgeActor a, int number)
        {
            if (number < 1) return; if (_cloth == null) _cloth = new MaterialPropertyBlock(); var c = Lit[(number - 1) % Lit.Length].linear; foreach (var r in a.GetComponentsInChildren<Renderer>(true)) if (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("coat")) { _cloth.SetColor("_Light", c); _cloth.SetColor("_Dark", c * .16f); _cloth.SetColor("_Edge", Color.Lerp(c, Color.white, .3f)); r.SetPropertyBlock(_cloth); }
        }

        public void Begin()
        {
            foreach (var p in Parts) _parts[p.Id] = p.What; foreach (var t in Templates) { _templates[t.Id] = t.What; t.What.SetActive(false); }
            if (Grade != null) Grade.profile.TryGet(out _vignette); if (View != null) { _muffle = View.gameObject.AddComponent<AudioLowPassFilter>(); _muffle.cutoffFrequency = 22000f; }
            foreach (var p in Parts) if (p.Id.StartsWith("phone/")) _rest[p.Id] = p.What.transform.rotation;
        }

        /// <summary>After every tick of the rules.</summary>
        public void Next()
        {
            Other();
            foreach (var p in _game.State.players)
            {
                if (!p.here) { if (_actors.TryGetValue(p.key, out var gone)) { Destroy(gone.gameObject); _actors.Remove(p.key); } continue; }
                if (!_actors.TryGetValue(p.key, out var a)) { var o = Instantiate(_templates["player"], transform); o.name = "Player " + p.name; o.SetActive(true); _actors[p.key] = a = o.GetComponent<GorgeActor>(); var self = p.key == _me; a.Stride.Stepped = e => Trod?.Invoke(e, self); if (Air != null) { if (p.key == _me) Air.Courier = o.transform; var all = new List<Light>(Air.Lamps) { a.Courier.Flame }; all.RemoveAll(l => l == null); Air.Lamps = all.ToArray(); } Dress(a, _game.State.players.IndexOf(p)); } a.Next(p.body);
            }
        }

        // Riders stand on the car as it is drawn, side by side when there are more than one.
        private Vector3? Seat(PlayerState p)
        {
            if (_game.Aboard(p.body) != null) return _hulls.Seat(_game, p.body);
            if (p.body.mode != Mode.Ride || Part(Of("car/", p.body.on)) is not { } car) return null; int all = 0, own = 0; foreach (var o in _game.State.players) if (o.here && o.body.mode == Mode.Ride && o.body.on == p.body.on) { if (o == p) own = all; all++; }
            return car.transform.position + (all < 2 ? Vector3.zero : new Vector3(own % 2 == 0 ? -.38f : .38f, 0f, all < 3 ? 0f : own < 2 ? .38f : -.38f));
        }

        public void Show(string me, float part, float step, float yaw, float pitch, bool raise, Body preview = null)
        {
            var s = _game.State;
            foreach (var x in s.cars)
            {
                var partObject = Part(Of("car/", x.id));
                if (partObject == null || _game.RideOf(x.id) != null) continue;

                var at = GorgeReach.V(_game.CarAt(x));
                var position = partObject.transform.position;
                float smoothing = 1f - Mathf.Exp(-14f * step);
                partObject.transform.position = (at - position).sqrMagnitude > 9f ? at : Vector3.Lerp(position, at, smoothing);
                partObject.transform.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.1f) * 1.2f, 0f, Mathf.Sin(Time.time * .8f + 1f) * 1.6f);
            }
            _hulls.Show(_game, View.transform.position, step); _crags.Show(_game, View.transform.position, me, preview, step); _ropes.Show(_game, View.transform.position, me, preview, step); _weights.Show(_game, View.transform.position); _tanks.Show(_game, View.transform.position); _machines.Show(_game, View.transform.position, step);
            foreach (var p in s.players) if (_actors.TryGetValue(p.key, out var a))
            {
                var mine = p.key == me;
                var projected = mine && preview != null;
                var body = projected ? preview : p.body;
                var pulls = body.mode == Mode.Grip; var tugs = GorgeTugView.Foe(_game, body) != null;
                var rock = body.mode == Mode.Crag ? _game.Place.Crag(body.on) : null; a.Rock = rock; a.FootL = rock != null ? GorgeCragView.Foot(rock, body, true) : null; a.FootR = rock != null ? GorgeCragView.Foot(rock, body, false) : null; var rope = body.mode == Mode.Climb ? _game.Place.Climb(body.on) : null; a.Holds = p.holding != null && body.mode == Mode.Walk && rope == null; if (rope != null) { a.FootL = GorgeRopeView.Foot(rope, body, true); a.FootR = GorgeRopeView.Foot(rope, body, false); }
                a.HandR = a.Holds ? GorgeRopeView.Holds(body, false) : rope != null ? GorgeRopeView.Hand(rope, body, false) : rock != null ? GorgeCragView.Hand(rock, body, false) : pulls ? _hulls.Hand(_game, body, false) ?? GorgeReach.Hand(_game, body, false) : tugs ? GorgeTugView.Hand(body, false) : null;
                a.HandL = a.Holds ? GorgeRopeView.Holds(body, true) : rope != null ? GorgeRopeView.Hand(rope, body, true) : rock != null ? GorgeCragView.Hand(rock, body, true) : pulls ? _hulls.Hand(_game, body, true) ?? GorgeReach.Hand(_game, body, true) : tugs ? GorgeTugView.Hand(body, true) : null;
                a.Tugs(tugs, _tugs.Show(_game, p.key, body, step));
                var swings = _swings.Pose(_game, p.key, p.body, part, step, out var right, out var left, out var twist) && !pulls && !tugs; a.Swings(swings, right, left, twist);
                a.Sits(GorgeHullView.Sits(_game, body), _game.Place.Grip(body.on)?.Kind == Grip.Oar ? body.hy : 0f);
                a.Ground = _game.Ground; a.Load = GorgeItems.Weight(p.basket); a.Show(body, _game.Place.Climb(body.on), part, step, mine ? yaw : body.yaw, mine ? pitch : 8f, mine && raise, Seat(p), projected); _swings.Place(p.key, a.transform);
                a.Wear(_game.Built("frame"), s.hunt.by == p.key, _game.Built("coat"));
            }
            foreach (var x in s.shifts) for (var v = 0; Part(Of(Of("shift/", x.id), Digits[v])) is { } o; v++) if (o.activeSelf != (x.now == v)) o.SetActive(x.now == v);
            foreach (var x in s.hoists) { var o = Part(Of("hoist/", x.id)); if (o == null) continue; if (!_ways.TryGetValue(x.id, out var way)) _ways[x.id] = way = HoistWay(_game.Place, x.id); var whole = x.whole > 0f ? x.whole : 10f - way[0].y / 1.2f; o.transform.position = Along(way, x.left > 0f ? Mathf.SmoothStep(0f, 1f, 1f - x.left / whole) : 0f); }
            foreach (var x in s.people) { var o = Part(Of("person/", x.id)); if (o == null) continue; foreach (var d in _game.Place.People) if (d.Id == x.id) { var at = d.Places[Mathf.Min(x.place, d.Places.Length - 1)]; var to = new Vector3(at.x, at.y, at.z); if ((o.transform.position - to).sqrMagnitude > .01f || Time.frameCount < 5) { o.transform.position = to; if (_actors.TryGetValue(me, out var a)) { var f = a.At - to; f.y = 0f; if (f.sqrMagnitude > .1f) o.transform.rotation = Quaternion.LookRotation(f); } } } }
            foreach (var b in s.beds) { var crop = System.Array.Find(GorgeItems.Crops, c => c.Id == b.crop); var stage = crop == null ? null : Of(Of("crop/", b.crop), Digits[b.days >= crop.Days ? 2 : b.days > 0 ? 1 : 0]); Put(Of("bed/", b.id), stage, b.id); var wet = Part(Of("wet/", b.id)); if (wet != null && wet.activeSelf != b.wet) wet.SetActive(b.wet); }
            foreach (var f in _game.Place.Spots) if (f.Kind == "find") { string item = null; foreach (var x in s.finds) if (x.spot == f.Id) item = x.item; Put(f.Id, item == null ? null : Of("find/", item), f.Id); }
            foreach (var v in s.voices) if (Part(Of("mimic/", v.id)) is { } o && o.TryGetComponent<RimCreature>(out var animal) && _actors.TryGetValue(me, out var who)) { var to = who.At - o.transform.position; to.y = 0f; var far = to.magnitude; if (far < 40f) { animal.Stare.Tick(!v.quiet && far < 6f, step); if (far < 14f && far > .2f) o.transform.rotation = Quaternion.Slerp(o.transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-(v.quiet ? 1f : 3f) * step)); animal.Pose(step, who.At + Vector3.up * 1.3f); } }
            foreach (var l in _game.Place.Spots) if (l.Kind == "lever" && Part(Of("lever/", l.Id)) is { } o) { var on = s.Has(Of("on.", l.Data)) || l.Id == "bell" && s.Has("rung"); var to = l.Id == "bell" ? Quaternion.Euler(Mathf.Sin(Time.time * (on ? 2.6f : .7f)) * (on ? 22f : 3f), 0f, 0f) : Quaternion.Euler(on ? 42f : -42f, 0f, 0f); o.transform.rotation = Quaternion.Slerp(o.transform.rotation, to, 1f - Mathf.Exp(-6f * step)); }
            Lit_("car/boat3", _game.Open("boat3")); Lit_("rope/whole", _game.Ending != GorgeGame.Cut); Lit_("rope/cut", _game.Ending == GorgeGame.Cut); Lit_("home/lamp", s.Has("lamp")); foreach (var w in GorgeGame.Works) Lit_(Of("home/", w.Id), _game.Built(w.Id)); Lit_("job/box", s.hunt.to != null && s.hunt.by == null); Hunter(); Returned(me, step); if (_other != null) _other.Show(_double, null, part, step, _double.yaw, 8f, false);
            var swing = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * 3f, 0f, Mathf.Sin(Time.time * .9f) * 7f); foreach (var r in _rest) _parts[r.Key].transform.rotation = swing * r.Value;
            if (Crowd != null) Crowd.Show(s.clock, _now = Mathf.Abs(s.day * 1440f + s.clock - _now) > .5f ? s.day * 1440f + s.clock : Mathf.Lerp(_now + step, s.day * 1440f + s.clock, .05f), step, _actors.TryGetValue(me, out var near) ? near.At : Vector3.down * 999f);
            var own = _game.Find(me); if (own != null) { Toll(own.body, step); if (Sound != null) Sound.Place(_game.Place.LayerAt(own.body.At), _other != null ? _other.transform : null, step); } Settle(View.transform.position, _game.State.clock); var stand = _actors.TryGetValue(me, out var here) ? here.At : View.transform.position; _rigs.Show(_game, me, stand, step); foreach (var v in _views) v.Show(stand, step);
            if (Sound != null && own != null && own.body.open != _open) { _open = own.body.open; Sound.Cloth(View.transform.position, _open); }
        }

        // The tags on their nails, the six who are back, and what answered a whistle.
        private readonly List<(GameObject what, float from)> _glints = new List<(GameObject, float)>();
        private void Returned(string me, float step)
        {
            foreach (var who in GorgeGame.Forgotten) { Lit_(Of("name/", who), _game.Hangs(who)); var back = _game.Back(who); Lit_(Of("back/", who), back); if (back && Part(Of("back/", who)) is { } o && _actors.TryGetValue(me, out var a)) { var to = a.At - o.transform.position; to.y = 0f; if (to.sqrMagnitude < 36f && to.sqrMagnitude > .1f) o.transform.rotation = Quaternion.Slerp(o.transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-3f * step)); } } Lit_("name/own", _game.Hangs(GorgeGame.Own));
            if (Air != null) Air.Wind = Mathf.MoveTowards(Air.Wind, _game.State.wind ? 2.1f : 1f, step * .4f); if (Sound != null) { Sound.Gale = _game.State.wind ? 1f : 0f; var singer = _game.Place.Spot("n." + GorgeGame.Singer).At; Sound.Song(_game.Singing, new Vector3(singer.x, singer.y + 1.2f, singer.z), step); }
            for (var i = _glints.Count - 1; i >= 0; i--) { var (o, from) = _glints[i]; var t = (Time.time - from) / 3.2f; if (t >= 1f) { Destroy(o); _glints.RemoveAt(i); continue; } o.transform.localScale = Vector3.one * (.4f + 1.6f * Mathf.Sin(t * Mathf.PI)); foreach (var l in o.GetComponentsInChildren<Light>()) l.intensity = 4f * Mathf.Sin(t * Mathf.PI); }
        }

        private void Lit_(string id, bool on) { var o = Part(id); if (o != null && o.activeSelf != on) o.SetActive(on); }

        // Somebody with the same coat, the same basket and no colour, who carries no lamp.
        private GorgeActor _other; private readonly Body _double = new Body();
        private void Other()
        {
            var d = _game.State.other; if (!d.on) { if (_other != null) { Destroy(_other.gameObject); _other = null; } return; } _double.At = d.at; _double.yaw = d.yaw; _double.mode = Mode.Walk;
            if (_other == null) { var o = Instantiate(_templates["player"], transform); o.name = "The other one"; o.SetActive(true); _other = o.GetComponent<GorgeActor>(); foreach (var l in o.GetComponentsInChildren<Light>(true)) l.enabled = false; var pale = new MaterialPropertyBlock(); pale.SetColor("_Light", new Color(.62f, .66f, .68f)); pale.SetColor("_Dark", new Color(.13f, .15f, .17f)); pale.SetColor("_Edge", new Color(.86f, .88f, .88f)); pale.SetFloat("_Paint", 0f); pale.SetColor("_Core", new Color(.05f, .06f, .07f)); pale.SetColor("_Rim", Color.black); foreach (var r in o.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(pale); }
            _other.Next(_double);
        }

        // A tall paper man in one dark colour. He is only ever seen standing; what one hears is his paper, when nobody looks.
        private Vector3 _heard; private bool _dark;
        private void Hunter()
        {
            var h = _game.State.hunt; Lit_("hunter", h.on); if (!h.on || Part("hunter") is not { } o) return; var at = new Vector3(h.at.x, h.at.y, h.at.z);
            if (!_dark) { _dark = true; var ink = new MaterialPropertyBlock(); ink.SetColor("_Light", new Color(.36f, .36f, .40f)); ink.SetColor("_Dark", new Color(.02f, .02f, .03f)); ink.SetColor("_Edge", new Color(.62f, .62f, .64f)); var r = o.GetComponent<Renderer>(); for (var i = 0; i < r.sharedMaterials.Length; i++) if (r.sharedMaterials[i].name != "edge") r.SetPropertyBlock(ink, i); }
            o.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, h.yaw, 0f)); if ((at - _heard).sqrMagnitude > 1f) { _heard = at; if (Sound != null) Sound.Card(at + Vector3.up); }
        }

        private void Put(string id, string what, string spot)
        {
            _what.TryGetValue(id, out var now); if (now == what) return; _what[id] = what; if (_live.TryGetValue(id, out var old)) { Destroy(old); _live.Remove(id); }
            if (what == null) return; if (!_templates.TryGetValue(what, out var t)) { _what.Remove(id); return; } /* the level that knows this shape may still be on its way */ var at = _game.Place.Spot(spot).At; var o = Instantiate(t, transform); o.transform.position = new Vector3(at.x, at.y, at.z); o.transform.rotation = Quaternion.Euler(0f, Mathf.Repeat(at.x * 77f + at.z * 31f, 360f), 0f); o.SetActive(true); _live[id] = o;
        }

        // What the way up took is missing from the picture and from the sound, not from a bar.
        private void Toll(Body b, float step)
        {
            var k = 1f - Mathf.Exp(-1.6f * step); _grey = Mathf.Lerp(_grey, b.loss[Sense.Colour], k); _deaf = Mathf.Lerp(_deaf, b.loss[Sense.Sound], k); _tired = Mathf.Lerp(_tired, 1f - b.breath / GorgeWalk.FullBreath, k * 2f);
            _blank = Mathf.Lerp(_blank, b.loss[Sense.Faces], k); _press = Mathf.Lerp(_press, GorgeToll.Press(b), k * 1.5f); Shader.SetGlobalFloat("_RimFaces", _blank); Shader.SetGlobalFloat("_RimGrey", _grey); if (_muffle != null) _muffle.cutoffFrequency = Mathf.Lerp(22000f, 260f, Mathf.Pow(Mathf.Max(_deaf, _press * .22f), .35f)); if (_vignette != null) _vignette.intensity.Override(.28f + .30f * _tired + .03f * _tired * Mathf.Sin(Time.time * (4f + 5f * _tired)) + _press * (.10f + .05f * Mathf.Sin(Time.time * 2.4f)));
        }

        /// <summary>The light at a height and an hour. Day reaches the farm and thins out on the way down; below the town it is always the same.</summary>
        public void Settle(Vector3 at, float clock)
        {
            if (Moods.Length == 0 || Air == null) return; var y = at.y; var i = 0; while (i + 1 < Moods.Length && y < Moods[i + 1].Height) i++; var m = Moods[i]; if (i + 1 < Moods.Length) m = Between(m, Moods[i + 1], Mathf.InverseLerp(m.Height, Moods[i + 1].Height, y));
            float Rise(float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from * 60f, to * 60f, clock)); var up = Mathf.InverseLerp(-44f, -4f, y); var day = Rise(6.5f, 9f) * (1f - Rise(16.5f, 19f)) * up; var dusk = (Rise(5f, 6.2f) * (1f - Rise(7f, 9.5f)) + Rise(16f, 18f) * (1f - Rise(19f, 21f))) * up; m = Between(Between(m, Day, day), Dusk, dusk * .85f);
            foreach (var v in _views) if (v.Lit) { var deep = Within(v.Level, at); m = Between(m, v.Mood, deep); day *= 1f - deep; dusk *= 1f - deep; }
            Air.Sky = m.Sky; Air.Side = m.Side; Air.Deep = m.Deep; Air.Back = m.Back; Air.AirMoon = m.AirMoon; Air.AirSky = m.AirSky; Air.AirDeep = m.AirDeep; Air.AirViolet = m.AirViolet; Air.Shape = new Vector4(m.Thick, m.ThickBelow, Air.Shape.z, Air.Shape.w); if (Air.Moon != null) { Air.Moon.color = m.Moon; Air.Moon.intensity = m.MoonPower; }
            var sky = Vector4.Lerp(new Vector4(.10f, .21f, .22f, 1f) * day, new Vector4(.40f, .15f, .09f, .8f), dusk * .7f); Shader.SetGlobalVector("_RimDay", sky);
        }

        // How far inside a level somebody is: 0 at its border, 1 where only its own light counts.
        private static float Within(string level, Vector3 at) { var p = new P3(at.x, at.y, at.z); var best = 0f; foreach (var r in GorgeMap.Place.Realms) if (r.Level.Id == level) best = Mathf.Max(best, r.Weight(p)); return best; }
        /// <summary>For pictures from the editor, where no game runs: the light and the lamps of a level's scene.</summary>
        public void Preview(GorgeLevelView v) { _views.Add(v); var all = new List<Light>(Air.Lamps); all.AddRange(v.Lamps); Air.Lamps = all.ToArray(); }

        private static GorgeMood Between(GorgeMood a, GorgeMood b, float k) => new GorgeMood { Height = a.Height, Sky = Color.Lerp(a.Sky, b.Sky, k), Side = Color.Lerp(a.Side, b.Side, k), Deep = Color.Lerp(a.Deep, b.Deep, k), Back = Color.Lerp(a.Back, b.Back, k), AirMoon = Color.Lerp(a.AirMoon, b.AirMoon, k), AirSky = Color.Lerp(a.AirSky, b.AirSky, k), AirDeep = Color.Lerp(a.AirDeep, b.AirDeep, k), AirViolet = Color.Lerp(a.AirViolet, b.AirViolet, k), Moon = Color.Lerp(a.Moon, b.Moon, k), Thick = Mathf.Lerp(a.Thick, b.Thick, k), ThickBelow = Mathf.Lerp(a.ThickBelow, b.ThickBelow, k), MoonPower = Mathf.Lerp(a.MoonPower, b.MoonPower, k) };

        public void Happened(GorgeEvent e)
        {
            foreach (var v in _views) v.Happened(e);
            if (e.kind == "land" && e.who != null && _actors.TryGetValue(e.who, out var faller)) faller.Fell(e.key == "roll");
            var at = new Vector3(e.at.x, e.at.y + 1f, e.at.z); if (e.kind == "echo" && _templates.TryGetValue("glint", out var g)) { var o = Instantiate(g, transform); o.transform.position = at; o.SetActive(true); _glints.Add((o, Time.time)); } if (Sound == null) return;
            if (e.kind == "paper" || e.kind == "turn") Sound.Card(at); else if (e.kind == "fetched") Sound.Hop(at); else if (e.kind == "whistle") Sound.Whistle(at); else if (e.kind == "carStop" && _game.RideOf(e.key) != null) Sound.Lever(at); else if (e.kind == "echo") Sound.Echo(at, e.key == "voice"); else if (e.kind == "back") Sound.Card(at); else if (e.kind == "did" && e.key == "answer") Sound.Call(); else if (e.kind == "did" && e.key == "lever" || e.kind == "gripHigh" || e.kind == "gripLow") Sound.Lever(at); else if (e.kind == "voice") Sound.Voice(at); else if (e.kind == "did" && e.key == "build") { Sound.Hop(at); Sound.Card(at); } else if (e.kind == "caught") { Sound.Card(at); Sound.Hop(at); } else if (e.kind == "did" && e.key == "feed") Sound.Hop(at);
        }
        private void OnDestroy() { Shader.SetGlobalFloat("_RimGrey", 0f); Shader.SetGlobalFloat("_RimFaces", 0f); Shader.SetGlobalVector("_RimPeek", Vector4.zero); }
    }
}
