using System;
using UnityEngine;
using UnityEngine.UI;

namespace StorybookFarm.Cliff
{
    // Plain text on dark strips. The telephone's orange marks only what to press and where to go.
    public sealed class CliffHud
    {
        private static readonly Color Ink = new Color(.93f, .92f, .88f), Quiet = new Color(.72f, .72f, .69f), Back = new Color(.06f, .06f, .06f, .74f), Accent = new Color(1f, .45f, .16f);
        private readonly Font font; private readonly RectTransform root;
        private readonly Text clock, debt, goal, load, prompt, says, chase, mark, title, body, options; private readonly Image promptBack, saysBack, chaseBack, chaseBar, panel, shade; private readonly RectTransform arrow;
        private float saysLeft; private Action<int> chosen; private int count;
        public bool Open => panel.gameObject.activeSelf;

        public CliffHud()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var made = new GameObject("Screen", typeof(Canvas), typeof(CanvasScaler)); var canvas = made.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scale = made.GetComponent<CanvasScaler>(); scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scale.referenceResolution = new Vector2(1920f, 1080f); scale.matchWidthOrHeight = 1f;
            root = (RectTransform)made.transform;
            shade = Block("Shade", root, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            var corner = Block("Day", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -36f), new Vector2(640f, 186f), Back).rectTransform; corner.pivot = new Vector2(0f, 1f);
            clock = Line("Clock", corner, 28, Quiet, 18f, 12f, 40f); debt = Line("Debt", corner, 28, Ink, 18f, 50f, 40f); goal = Line("Goal", corner, 28, Ink, 18f, 100f, 76f);
            load = Label("Load", root, 24, Ink, TextAnchor.UpperRight); Place(load.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -36f), new Vector2(620f, 220f)); Outline(load);
            promptBack = Block("Prompt", root, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 150f), new Vector2(760f, 58f), Back); prompt = Fill("Text", promptBack.rectTransform, 28, Ink, 14f);
            saysBack = Block("Says", root, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 234f), new Vector2(1120f, 92f), Back); says = Fill("Text", saysBack.rectTransform, 28, Ink, 16f);
            chaseBack = Block("Chase", root, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -36f), new Vector2(620f, 76f), Back); chaseBack.rectTransform.pivot = new Vector2(.5f, 1f); chase = Fill("Text", chaseBack.rectTransform, 28, Ink, 10f);
            chaseBar = Block("Bar", chaseBack.rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(0f, 6f), Accent); chaseBar.rectTransform.pivot = Vector2.zero;
            mark = Label("Mark", root, 24, Accent, TextAnchor.LowerCenter); arrow = mark.rectTransform; Place(arrow, Vector2.zero, new Vector2(.5f, 0f), Vector2.zero, new Vector2(320f, 70f)); Outline(mark);
            panel = Block("Panel", root, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1040f, 640f), new Color(.06f, .06f, .06f, 1f));
            title = Line("Title", panel.rectTransform, 44, Ink, 48f, 40f, 64f); body = Line("Body", panel.rectTransform, 28, Ink, 48f, 120f, 330f); body.lineSpacing = 1.15f; options = Line("Options", panel.rectTransform, 28, Accent, 48f, 462f, 150f); options.lineSpacing = 1.25f;
            panel.gameObject.SetActive(false); saysBack.gameObject.SetActive(false); chaseBack.gameObject.SetActive(false);
        }

        private Image Block(string name, RectTransform parent, Vector2 least, Vector2 most, Vector2 at, Vector2 size, Color colour)
        {
            var made = new GameObject(name, typeof(Image)).GetComponent<Image>(); made.transform.SetParent(parent, false); made.color = colour; made.raycastTarget = false;
            var r = made.rectTransform; r.anchorMin = least; r.anchorMax = most; r.anchoredPosition = at; r.sizeDelta = size; return made;
        }

        private static void Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 at, Vector2 size) { r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = at; r.sizeDelta = size; }

        private Text Label(string name, RectTransform parent, int size, Color colour, TextAnchor anchor)
        {
            var made = new GameObject(name, typeof(Text)).GetComponent<Text>(); made.transform.SetParent(parent, false); made.font = font; made.fontSize = size; made.color = colour; made.alignment = anchor; made.raycastTarget = false; made.supportRichText = true; return made;
        }

        private Text Line(string name, RectTransform parent, int size, Color colour, float left, float top, float high)
        {
            var made = Label(name, parent, size, colour, TextAnchor.UpperLeft); var r = made.rectTransform; r.anchorMin = new Vector2(0f, 1f); r.anchorMax = new Vector2(1f, 1f); r.pivot = new Vector2(.5f, 1f); r.offsetMin = new Vector2(left, -top - high); r.offsetMax = new Vector2(-left, -top); return made;
        }

        private Text Fill(string name, RectTransform parent, int size, Color colour, float edge)
        {
            var made = Label(name, parent, size, colour, TextAnchor.MiddleCenter); var r = made.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(edge, 4f); r.offsetMax = new Vector2(-edge, -4f); return made;
        }

        private static void Outline(Text text) { var line = text.gameObject.AddComponent<Outline>(); line.effectColor = new Color(0f, 0f, 0f, .8f); line.effectDistance = new Vector2(1.5f, -1.5f); }

        public static string Key(string key) => "<color=#FF7329><b>" + key + "</b></color>  ";

        public void Day(string time, string owes, string next, string carried) { clock.text = time; debt.text = owes; goal.text = next; load.text = carried; }

        public void Prompt(string text) { promptBack.gameObject.SetActive(!string.IsNullOrEmpty(text) && !Open); prompt.text = text ?? ""; }

        public void Say(string text, float seconds = 5f) { says.text = text; saysLeft = seconds; }

        public void Chase(string text, float held)
        {
            chaseBack.gameObject.SetActive(text != null); if (text == null) return;
            chase.text = text; chaseBar.rectTransform.sizeDelta = new Vector2(620f * Mathf.Clamp01(held), 6f);
        }

        public void Mark(Camera eye, Vector3? target, string text)
        {
            mark.gameObject.SetActive(target.HasValue && !Open); if (!target.HasValue) return;
            var p = eye.WorldToViewportPoint(target.Value); if (p.z < 0f) { p.x = p.x < .5f ? 1f : 0f; p.y = .3f; }
            var size = root.rect.size; arrow.anchoredPosition = new Vector2(Mathf.Clamp(p.x, .08f, .92f) * size.x, Mathf.Clamp(p.y, .32f, .7f) * size.y); mark.text = text + "\n●";
        }

        public void Ask(string heading, string text, string[] choices, Action<int> then)
        {
            title.text = heading; body.text = text; count = choices.Length; chosen = then; var list = "";
            for (var i = 0; i < choices.Length; i++) list += (choices.Length == 1 ? "E" : (i + 1).ToString()) + "   " + choices[i] + "\n";
            options.text = list; panel.gameObject.SetActive(true); saysLeft = 0f;
        }

        // One choice closes with E, more need their number.
        public void Answer(CliffInput input)
        {
            var pick = count == 1 && (input.Use || input.Start) ? 1 : input.Choice; if (pick < 1 || pick > count) return;
            panel.gameObject.SetActive(false); var then = chosen; chosen = null; then?.Invoke(pick);
        }

        public void Close() { panel.gameObject.SetActive(false); chosen = null; }

        public void Tick(float dt, float dark)
        {
            saysLeft -= dt; saysBack.gameObject.SetActive(saysLeft > 0f && !Open); shade.color = new Color(0f, 0f, 0f, dark);
        }
    }
}
