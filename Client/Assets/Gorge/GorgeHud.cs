using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace StorybookFarm.Gorge
{
    /// <summary>A line of a list. With Write it is a line to write on, and Value is what stands there already.</summary>
    public sealed class PanelRow { public string Text, Value, Small; public Action Do; public Action<string> Write; public int Most = 40; public bool Off; }

    /// <summary>Words on the screen: the day, what is within reach, a list to choose from, a note to read. Rows are tall enough for a thumb.</summary>
    public sealed class GorgeHud : MonoBehaviour
    {
        private static readonly Color Bone = new Color(.94f, .93f, .84f), Quiet = new Color(.72f, .76f, .72f), Red = new Color(1f, .42f, .36f), Night = new Color(.015f, .045f, .055f, .93f), Lit = new Color(.10f, .20f, .21f, 1f);
        public Font Font; public bool Open => _panel.gameObject.activeSelf; public bool Reading => _paper.gameObject.activeSelf; public string Line => _line.text; public string HintText => _hint.text; public Rect Safe => Screen.safeArea;
        private RectTransform _root, _panel, _rows, _paper; private Text _day, _due, _hint, _line, _title, _under, _note, _noteEnd; private Text _sign, _signUnder; private CanvasGroup _hintGroup, _lineGroup, _signGroup; private float _signFrom = -99f; private Image _breath, _breathBack, _shade; private float _until; private string _want; private readonly Queue<(string, float)> _lines = new Queue<(string, float)>(); private readonly List<GameObject> _made = new List<GameObject>(); private Action _close; private ScrollRect _scroll;

        private void Awake()
        {
            if (FindAnyObjectByType<EventSystem>() == null) { var e = new GameObject("Hands").AddComponent<EventSystem>(); e.gameObject.AddComponent<InputSystemUIInputModule>(); }
            var c = new GameObject("Screen").AddComponent<Canvas>(); c.transform.SetParent(transform, false); c.renderMode = RenderMode.ScreenSpaceOverlay; c.gameObject.AddComponent<GraphicRaycaster>(); var s = c.gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920f, 1080f); s.matchWidthOrHeight = 1f;
            _shade = Box("Shade", (RectTransform)c.transform, Color.clear); Fill(_shade.rectTransform); _root = new GameObject("Inside", typeof(RectTransform)).GetComponent<RectTransform>(); _root.SetParent(c.transform, false); Fill(_root);
            _day = Words("Day", _root, new Vector2(0f, 1f), new Vector2(44f, -34f), new Vector2(900f, 50f), 34, TextAnchor.UpperLeft, Bone); _due = Words("Due", _root, new Vector2(0f, 1f), new Vector2(44f, -78f), new Vector2(900f, 44f), 28, TextAnchor.UpperLeft, Quiet);
            _hint = Words("Hint", _root, new Vector2(.5f, 0f), new Vector2(0f, 120f), new Vector2(1300f, 60f), 34, TextAnchor.LowerCenter, Bone); _hintGroup = _hint.gameObject.AddComponent<CanvasGroup>(); _hintGroup.alpha = 0f; _line = Words("Line", _root, new Vector2(.5f, 0f), new Vector2(0f, 205f), new Vector2(1400f, 220f), 38, TextAnchor.LowerCenter, Bone); _lineGroup = _line.gameObject.AddComponent<CanvasGroup>(); _lineGroup.alpha = 0f;
            _sign = Words("Level", _root, new Vector2(.5f, 1f), new Vector2(0f, -190f), new Vector2(1500f, 110f), 84, TextAnchor.UpperCenter, Bone); _signUnder = Words("First words", _sign.rectTransform, new Vector2(.5f, 0f), new Vector2(0f, -72f), new Vector2(1300f, 60f), 34, TextAnchor.UpperCenter, Quiet); _signGroup = _sign.gameObject.AddComponent<CanvasGroup>(); _signGroup.alpha = 0f;
            _breathBack = Box("Breath behind", _root, new Color(0f, 0f, 0f, .45f)); At(_breathBack.rectTransform, new Vector2(.5f, 0f), new Vector2(0f, 92f), new Vector2(320f, 6f)); _breath = Box("Breath", _breathBack.rectTransform, Bone); At(_breath.rectTransform, new Vector2(0f, .5f), Vector2.zero, new Vector2(320f, 6f));
            _panel = Box("List", _root, Night, true).rectTransform; At(_panel, new Vector2(.5f, .5f), Vector2.zero, new Vector2(900f, 860f)); _title = Words("Title", _panel, new Vector2(0f, 1f), new Vector2(44f, -34f), new Vector2(812f, 56f), 42, TextAnchor.UpperLeft, Bone); _under = Words("Under", _panel, new Vector2(0f, 1f), new Vector2(44f, -92f), new Vector2(812f, 72f), 28, TextAnchor.UpperLeft, Quiet);
            var hole = Box("Hole", _panel, new Color(0f, 0f, 0f, .01f), true); At(hole.rectTransform, new Vector2(.5f, 0f), new Vector2(0f, 26f), new Vector2(852f, 660f)); hole.gameObject.AddComponent<RectMask2D>(); _rows = new GameObject("Rows", typeof(RectTransform)).GetComponent<RectTransform>(); _rows.SetParent(hole.transform, false); _rows.anchorMin = new Vector2(0f, 1f); _rows.anchorMax = Vector2.one; _rows.pivot = new Vector2(.5f, 1f); _rows.sizeDelta = Vector2.zero; _scroll = hole.gameObject.AddComponent<ScrollRect>(); _scroll.content = _rows; _scroll.horizontal = false; _scroll.movementType = ScrollRect.MovementType.Clamped; _scroll.scrollSensitivity = 40f; _panel.gameObject.SetActive(false);
            _paper = Box("Note", _root, new Color(.80f, .74f, .59f, 1f), true).rectTransform; At(_paper, new Vector2(.5f, .5f), Vector2.zero, new Vector2(960f, 640f)); _note = Words("Written", _paper, new Vector2(.5f, .5f), new Vector2(0f, 24f), new Vector2(820f, 480f), 36, TextAnchor.MiddleLeft, new Color(.13f, .09f, .07f), false); _noteEnd = Words("End", _paper, new Vector2(.5f, 0f), new Vector2(0f, 26f), new Vector2(820f, 40f), 26, TextAnchor.LowerRight, new Color(.35f, .27f, .20f), false); _paper.gameObject.AddComponent<Button>().onClick.AddListener(Close); _paper.gameObject.SetActive(false);
        }

        private static void Fill(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        private static void At(RectTransform r, Vector2 anchor, Vector2 at, Vector2 size) { r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = at; r.sizeDelta = size; }
        public static Image Box(string name, RectTransform under, Color colour, bool touch = false) { var i = new GameObject(name).AddComponent<Image>(); i.transform.SetParent(under, false); i.color = colour; i.raycastTarget = touch; return i; }
        public Text Words(string name, RectTransform under, Vector2 anchor, Vector2 at, Vector2 size, int points, TextAnchor align, Color colour, bool dark = true)
        {
            var t = new GameObject(name).AddComponent<Text>(); t.transform.SetParent(under, false); At(t.rectTransform, anchor, at, size); t.font = Font; t.fontSize = points; t.alignment = align; t.lineSpacing = 1.2f; t.color = colour; t.raycastTarget = false; t.verticalOverflow = VerticalWrapMode.Overflow; if (dark) { var o = t.gameObject.AddComponent<Shadow>(); o.effectColor = new Color(0f, .02f, .03f, .9f); o.effectDistance = new Vector2(2f, -2f); } return t;
        }
        public RectTransform Root => _root;

        // ---- what the client says ----

        public void Day(string day, string due, bool urgent) { if (_day.text != day) _day.text = day; if (_due.text != due) _due.text = due; _due.color = urgent ? Red : Quiet; }
        private string _hintFor;
        public void Hint(string words) => _want = words;
        public void Say(string words, float seconds = 4f, bool now = false) { if (now) { _lines.Clear(); _until = 0f; _lineGroup.alpha = 0f; } if (string.IsNullOrEmpty(words) || _lineGroup.alpha > .5f && _line.text == words && Time.unscaledTime < _until) return; if (_lines.Count < 4) _lines.Enqueue((words, seconds)); }
        /// <summary>The name of the level somebody has just come into, and the first time a line under it.</summary>
        public void Sign(string name, string under) { _sign.text = name; _signUnder.text = under ?? ""; _signFrom = Time.unscaledTime; }
        public string SignText => _signGroup.alpha > .2f ? _sign.text : null;
        public void Breath(float share, bool show) { var on = show && !Open && !Reading; if (_breathBack.gameObject.activeSelf != on) _breathBack.gameObject.SetActive(on); if (on) { _breath.rectTransform.sizeDelta = new Vector2(320f * Mathf.Clamp01(share), 6f); _breath.color = share < .22f ? Red : Bone; } }

        public void List(string title, string under, List<PanelRow> rows, Action close)
        {
            var kept = _panel.gameObject.activeSelf && _title.text == title ? _scroll.verticalNormalizedPosition : 1f; var chosen = EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null ? _made.IndexOf(EventSystem.current.currentSelectedGameObject) : 0; foreach (var o in _made) Destroy(o); _made.Clear(); _close = close; _title.text = title; _under.text = under; _panel.gameObject.SetActive(true); const float tall = 78f; var y = 0f;
            foreach (var row in rows)
            {
                var b = Box("Row", _rows, Color.white, true); var r = b.rectTransform; r.anchorMin = new Vector2(0f, 1f); r.anchorMax = Vector2.one; r.pivot = new Vector2(.5f, 1f); r.anchoredPosition = new Vector2(0f, -y); r.sizeDelta = new Vector2(0f, tall - 4f); y += tall; _made.Add(b.gameObject); var button = b.gameObject.AddComponent<Button>(); button.interactable = !row.Off && (row.Do != null || row.Write != null); var k = button.colors; k.normalColor = new Color(.06f, .12f, .13f, .85f); k.highlightedColor = k.selectedColor = Lit; k.pressedColor = new Color(.16f, .30f, .30f, 1f); k.disabledColor = new Color(.04f, .07f, .08f, .55f); k.fadeDuration = .06f; button.colors = k; var act = row.Do; if (act != null) button.onClick.AddListener(() => act());
                Words("Name", r, new Vector2(0f, .5f), new Vector2(24f, row.Small == null ? 0f : 13f), new Vector2(560f, 60f), 32, TextAnchor.MiddleLeft, row.Off ? Quiet * new Color(1f, 1f, 1f, .7f) : Bone, false); r.GetChild(0).GetComponent<Text>().text = row.Text; if (row.Small != null) Words("Small", r, new Vector2(0f, .5f), new Vector2(24f, -19f), new Vector2(690f, 34f), 22, TextAnchor.MiddleLeft, Quiet, false).text = row.Small; if (row.Write != null) Pen(r, row, button); else if (row.Value != null) { var v = Words("Value", r, new Vector2(1f, .5f), new Vector2(-24f, 0f), new Vector2(330f, 60f), 28, TextAnchor.MiddleRight, Quiet, false); v.text = row.Value; }
            }
            _rows.sizeDelta = new Vector2(0f, y); Canvas.ForceUpdateCanvases(); _scroll.verticalNormalizedPosition = kept; if (_made.Count > 0 && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_made[Mathf.Clamp(chosen, 0, _made.Count - 1)]);
        }

        private void Pen(RectTransform r, PanelRow row, Button button)
        {
            var paper = Box("Paper", r, new Color(0f, .02f, .03f, .8f), true); At(paper.rectTransform, new Vector2(1f, .5f), new Vector2(-14f, 0f), new Vector2(400f, 54f)); var words = Words("Written", paper.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(372f, 46f), 28, TextAnchor.MiddleLeft, Bone, false); words.verticalOverflow = VerticalWrapMode.Truncate; words.supportRichText = false;
            var pen = paper.gameObject.AddComponent<InputField>(); pen.textComponent = words; pen.lineType = InputField.LineType.SingleLine; pen.characterLimit = row.Most; pen.text = row.Value ?? ""; pen.caretColor = Bone; pen.customCaretColor = true; pen.selectionColor = new Color(.3f, .5f, .5f, .6f); pen.onValueChanged.AddListener(s => row.Write(s)); button.onClick.AddListener(() => pen.ActivateInputField());
        }
        /// <summary>Somebody is writing, so letters are letters and not keys.</summary>
        public bool Writing { get { var o = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null; return Open && o != null && o.TryGetComponent<InputField>(out var pen) && pen.isFocused; } }

        private readonly List<Text> _names = new List<Text>();
        /// <summary>Names over the heads of friends. A place outside the picture is left out by the caller.</summary>
        public void Names(List<(Vector2 at, string name, float strength)> friends)
        {
            while (_names.Count < friends.Count) { var t = Words("Name of a friend", _root, new Vector2(.5f, .5f), Vector2.zero, new Vector2(500f, 40f), 26, TextAnchor.MiddleCenter, Bone); t.supportRichText = false; t.transform.SetAsFirstSibling(); _names.Add(t); }
            for (var i = 0; i < _names.Count; i++) { var on = i < friends.Count && !Open && !Reading; if (_names[i].gameObject.activeSelf != on) _names[i].gameObject.SetActive(on); if (!on) continue; var f = friends[i]; if (_names[i].text != f.name) _names[i].text = f.name; _names[i].rectTransform.position = f.at; _names[i].color = new Color(Bone.r, Bone.g, Bone.b, f.strength); }
        }

        public void Note(string words, string how) { _note.text = words; _noteEnd.text = how; _paper.gameObject.SetActive(true); }
        public void Close() { if (Reading) { _paper.gameObject.SetActive(false); return; } if (!Open) return; _panel.gameObject.SetActive(false); if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null); var c = _close; _close = null; c?.Invoke(); }
        public void Shade(float dark) => _shade.color = new Color(0f, .02f, .03f, dark);
        public int Rows => _made.Count; public string Title => _title.text; public Vector2 RowAt(int row) { var c = new Vector3[4]; ((RectTransform)_made[row].transform).GetWorldCorners(c); return (c[0] + c[2]) * .5f; }
        public void Press(int row) { if (Open && row < _made.Count) { var b = _made[row].GetComponent<Button>(); if (b.interactable) b.onClick.Invoke(); } }

        private void Update()
        {
            var since = Time.unscaledTime - _signFrom; var lasts = _signUnder.text.Length > 0 ? 6f : 3.6f; _signGroup.alpha = Open || Reading ? 0f : Mathf.Clamp01(since / .9f) * Mathf.Clamp01((lasts - since) / 1.2f);
            var safe = Screen.safeArea; _root.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height); _root.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            var d = Time.unscaledDeltaTime; var want = Open || Reading ? null : _want; if (want != null && (_hintGroup.alpha <= .01f || _hint.text.Length == 0)) _hint.text = want; else if (want != null && _hint.text != want) { _hint.text = want; } _hintGroup.alpha = Mathf.MoveTowards(_hintGroup.alpha, want != null ? 1f : 0f, d * 6f); if (_hintFor != _hint.text) { _hintFor = _hint.text; _line.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Max(205f, 120f + _hint.preferredHeight + 24f)); } // a long hint moves what is said above it
            if (Time.unscaledTime > _until && _lineGroup.alpha <= .01f && _lines.Count > 0) { var (words, seconds) = _lines.Dequeue(); _line.text = words; _until = Time.unscaledTime + seconds; } _lineGroup.alpha = Mathf.MoveTowards(_lineGroup.alpha, Time.unscaledTime < _until && !Open && !Reading ? 1f : 0f, d * 4f);
        }
    }
}
