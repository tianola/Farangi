using UnityEngine;
using UnityEngine.UI;

namespace StorybookFarm.Rim
{
    /// <summary>Words only when they are needed: how to move, what is within reach, what the telephone said.</summary>
    public sealed class RimHud : MonoBehaviour
    {
        public const string Controls = "WASD  περπάτημα\nShift  τρέξιμο\nΠοντίκι  κοίταγμα\nΔεξί κλικ  σήκωμα της λάμπας\nE  σήκωμα του ακουστικού\nEsc  παύση"; public Font Font; private Text _hint, _line, _menu; private Image _shade; private CanvasGroup _hintGroup, _lineGroup; private float _until, _start = 9f; private string _want;

        private void Awake()
        {
            var c = new GameObject("Screen").AddComponent<Canvas>(); c.transform.SetParent(transform, false); c.renderMode = RenderMode.ScreenSpaceOverlay; var s = c.gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920f, 1080f); s.matchWidthOrHeight = 1f; _shade = new GameObject("Shade").AddComponent<Image>(); _shade.transform.SetParent(c.transform, false); _shade.rectTransform.sizeDelta = new Vector2(5000f, 3000f); _shade.color = Color.black; _shade.raycastTarget = false;
            Text Words(string name, Vector2 anchor, Vector2 at, int size, TextAnchor align) { var t = new GameObject(name).AddComponent<Text>(); t.transform.SetParent(c.transform, false); var r = t.rectTransform; r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = at; r.sizeDelta = new Vector2(1300f, 560f); t.font = Font; t.fontSize = size; t.alignment = align; t.lineSpacing = 1.25f; t.color = new Color(.94f, .93f, .84f); t.raycastTarget = false; var o = t.gameObject.AddComponent<Shadow>(); o.effectColor = new Color(0f, .02f, .03f, .9f); o.effectDistance = new Vector2(2f, -2f); return t; }
            _hint = Words("Hint", new Vector2(.5f, 0f), new Vector2(0f, 120f), 32, TextAnchor.LowerCenter); _hintGroup = _hint.gameObject.AddComponent<CanvasGroup>(); _hintGroup.alpha = 0f; _line = Words("Line", new Vector2(.5f, 0f), new Vector2(0f, 200f), 42, TextAnchor.LowerCenter); _lineGroup = _line.gameObject.AddComponent<CanvasGroup>(); _lineGroup.alpha = 0f; _menu = Words("Menu", new Vector2(.5f, .5f), Vector2.zero, 38, TextAnchor.MiddleCenter); _menu.enabled = false;
        }
        public void Hint(string words) => _want = words; public void Say(string words, float seconds) { _line.text = words; _until = Time.time + seconds; } public string Line => _line.text;
        public void Menu(bool on) { _menu.enabled = on; _menu.text = Controls + "\n\nAlt+F4  έξοδος"; _shade.color = new Color(0f, .02f, .03f, on ? .72f : 0f); }
        private void Update()
        {
            var d = Time.deltaTime; _start -= d; if (_shade.color.a > 0f && !_menu.enabled) _shade.color = new Color(0f, .02f, .03f, Mathf.MoveTowards(_shade.color.a, 0f, d * .6f)); var want = _want ?? (_start > 0f && _start < 7.5f ? "WASD και ποντίκι  ·  Shift τρέξιμο  ·  δεξί κλικ η λάμπα" : null); if (want != null && _hintGroup.alpha <= .01f) _hint.text = want; _hintGroup.alpha = Mathf.MoveTowards(_hintGroup.alpha, want != null && want == _hint.text ? .95f : 0f, d * 3f); _lineGroup.alpha = Mathf.MoveTowards(_lineGroup.alpha, Time.time < _until ? 1f : 0f, d * 2.4f);
        }
    }
}
