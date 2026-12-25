using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.Rim
{
    /// <summary>One small corner at the rim: walk, look, meet the creature, answer the telephone.</summary>
    public sealed class RimGame : MonoBehaviour
    {
        public static readonly string[] Calls = { "Είσαι ήδη κάτω.", "Μην κοιτάς πίσω σου. Μετράμε.", "Αυτός με το καλάθι; Όχι, δεν έφτασε ακόμα." };
        public RimWalk Walk = new RimWalk(); public RimRock Rock = new RimRock(); public RimAir Air; public Camera View; public RimCourier Hero; public RimCreature Friend; public RimPerson[] People = new RimPerson[0]; public Transform Phone, Cord; public Vector3 Start_; public RimSound Sound; public RimHud Hud;
        public Transform Courier => Hero.transform; public Transform Creature => Friend.transform; public Func<RimInput> Source; public float Yaw, Pitch = 6f; public int Answered { get; private set; } public bool Listening => _call > 0f; public bool Paused { get; private set; } public bool NearPhone { get; private set; }
        private float _aside, _face, _speed, _distance = 3.1f, _call, _swing, _swingSpeed, _wasFace, _idle; private Vector3 _eye, _phoneHome; private Quaternion _phoneRest; private float _sensitivity = 1f; private readonly Plane[] _planes = new Plane[6];

        private void Awake() { _phoneHome = Phone.position; _phoneRest = Phone.rotation; Application.targetFrameRate = -1; QualitySettings.vSyncCount = 1; _eye = Hero.transform.position + Vector3.up; if (!Application.isEditor) StartCoroutine(Fill()); }

        // Whole screen every time, whatever size the last run left behind. A larger screen is drawn at a smaller share of its size, so the speed holds.
        private IEnumerator Fill()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-screen-width") < 0) { var main = Display.main; Screen.SetResolution(main.systemWidth, main.systemHeight, FullScreenMode.FullScreenWindow); yield return null; yield return null; }
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset) asset.renderScale = RimSharp.Share(Screen.width, Screen.height);
        }
        private void OnEnable() { if (Source == null) Source = () => RimInput.Read(_sensitivity); }

        public void Pose() { Hero.Pose(0f, 0f, new Vector2(14f, -4f), 0f); Friend.Pose(0f, View.transform.position); }

        private void Update()
        {
            var read = Source(); if (read.Menu) Pause(!Paused); Cursor.lockState = Paused ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = Paused; if (Paused) return; Tick(read, Mathf.Min(.05f, Time.deltaTime));
        }

        public void Pause(bool on) { Paused = on; Time.timeScale = on ? 0f : 1f; if (Hud != null) Hud.Menu(on); AudioListener.pause = on; }

        public void Tick(RimInput read, float step)
        {
            Yaw += read.Look.x; Pitch = Mathf.Clamp(Pitch - read.Look.y, -38f, 58f); var way = Quaternion.Euler(0f, Yaw, 0f) * new Vector3(read.Move.x, 0f, read.Move.y); way = Vector3.ClampMagnitude(way, 1f); if (Listening) { way = Vector3.zero; var d = _phoneHome - Hero.transform.position; _face = Mathf.MoveTowardsAngle(_face, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, step * 300f); }
            var wish = way.magnitude * (read.Run ? 2.7f : 1.45f) * (read.Raise ? .7f : 1f); _speed = Mathf.MoveTowards(_speed, wish, step * (wish > _speed ? 7f : 10f)); if (way.sqrMagnitude > .01f) _face = Mathf.MoveTowardsAngle(_face, Quaternion.LookRotation(way).eulerAngles.y, step * 520f);
            var from = Hero.transform.position; var to = _speed > .01f ? Walk.Go(from, Quaternion.Euler(0f, _face, 0f) * Vector3.forward * (_speed * step)) : from; var gone = to - from; gone.y = 0f; var real = step > 0f ? gone.magnitude / step : 0f; to.y = Mathf.Lerp(from.y, to.y, 1f - Mathf.Exp(-16f * step)); var turn = Mathf.DeltaAngle(_wasFace, _face) / Mathf.Max(.001f, step); _wasFace = _face; Hero.transform.SetPositionAndRotation(to, Quaternion.Euler(0f, _face, 0f));
            _idle = real > .1f ? 0f : _idle + step; var look = new Vector2(Mathf.DeltaAngle(_face, Yaw), Pitch - 8f); if (Mathf.Abs(look.x) > 110f) look.x = 0f; var steps = Hero.Steps; Hero.Tick(step, real, turn, read.Raise, look, Mathf.Clamp((to.y - from.y) / Mathf.Max(.001f, step), -1f, 1f) * -.4f); if (Hero.Steps != steps && Sound != null) Sound.Step(OnWood(to), real);
            Look(step); Others(step); Telephone(read, step); Air.SetFull(Lamp, _full * (1f + .8f * Hero.Raise));
        }
        public int Lamp; private float _full = 3.2f;
        public bool OnWood(Vector3 p) => Wood.Contains(new Vector3(p.x, 0f, p.z)); public Bounds Wood;

        private void Look(float step)
        {
            var head = Hero.transform.position + new Vector3(0f, 1.22f, 0f); _eye = Vector3.Lerp(_eye, head, 1f - Mathf.Exp(-14f * step)); var turn = Quaternion.Euler(Pitch, Yaw, 0f); var side = turn * Vector3.right; _aside = Mathf.Lerp(_aside, Listening ? 1f : 0f, 1f - Mathf.Exp(-3f * step)); var room = Rock.Back(_eye, side, .42f + .55f * _aside, .14f); // step aside during a call, so the handset is seen
             var centre = _eye + side * room * .9f; var back = turn * Vector3.back; var wish = Mathf.Lerp(3.1f, 2.1f, Hero.Raise) * (Pitch < 0f ? 1f + Pitch / 90f : 1f); var free = Rock.Back(centre, back, wish, .20f); _distance = free < _distance ? free : Mathf.Lerp(_distance, free, 1f - Mathf.Exp(-3f * step));
            View.transform.SetPositionAndRotation(centre + back * _distance, turn);
        }

        public bool Seen(Vector3 p, float size) { GeometryUtility.CalculateFrustumPlanes(View, _planes); return GeometryUtility.TestPlanesAABB(_planes, new Bounds(p, Vector3.one * size)); }

        private void Others(float step)
        {
            var eye = View.transform.position; var at = Friend.transform.position + Vector3.up * .25f; var stared = Vector3.Angle(View.transform.forward, at - eye) < 9f && (at - eye).magnitude < 7f; var hops = Friend.Hops; Friend.Tick(step, Walk, Hero.transform.position - Hero.transform.right * .5f, eye, stared); if (Friend.Hops != hops && Sound != null) Sound.Hop(at);
            foreach (var p in People) if (p != null && p.Tick(step, Seen(p.transform.position + Vector3.up * .9f, 1.9f), Hero.transform.position) && Sound != null) Sound.Card(p.transform.position + Vector3.up);
        }

        private void Telephone(RimInput read, float step)
        {
            var hand = Hero.transform.position + Vector3.up * .9f; var far = Vector2.Distance(new Vector2(hand.x, hand.z), new Vector2(_phoneHome.x, _phoneHome.z)); NearPhone = far < 1.35f; _swingSpeed += (-_swing * 7f - _swingSpeed * .35f + Mathf.Sin(Time.time * .7f) * 1.4f) * step; _swing += _swingSpeed * step; Phone.rotation = Quaternion.Euler(_swing * .35f, 0f, _swing) * _phoneRest; if (Cord != null) Cord.localRotation = Quaternion.Euler(_swing * .35f, 0f, _swing);
            if (NearPhone && read.Use && !Listening) { _call = 5.2f; if (Hud != null) Hud.Say(Calls[Answered % Calls.Length], 5.2f); Answered++; _swingSpeed += 24f; if (Sound != null) Sound.Call(); } if (Listening) _call = Mathf.Max(0f, _call - step); if (Hud != null) Hud.Hint(NearPhone && !Listening ? "E  Σήκωσε το ακουστικό" : null);
        }
        public void Place(Vector3 at, float yaw) { Yaw = _face = _wasFace = yaw; at.y = Walk.Ground(at.x, at.z); Hero.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); _eye = at + Vector3.up * 1.22f; _distance = 3.1f; }
    }
}
