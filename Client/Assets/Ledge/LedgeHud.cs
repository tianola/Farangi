using UnityEngine;
using UnityEngine.UI;

namespace StorybookFarm.Ledge
{
    // One line for what to do, one for what is under your eyes, and the paper with somebody's handwriting.
    public sealed class LedgeHud
    {
        private readonly Text goal, prompt, line, note, pause; private readonly Image dot, ring, paper, shade, lens, goalBack, lineBack; private readonly RectTransform paperAt; private readonly CanvasGroup goalGroup, lineGroup; private float lineUntil, noteOpen; private string shown = string.Empty;
        public bool Reading { get; private set; }

        public LedgeHud(Transform root, Font print, Font hand, Sprite sheet)
        {
            var canvas = new GameObject("Screen").AddComponent<Canvas>(); canvas.transform.SetParent(root, false); canvas.renderMode = RenderMode.ScreenSpaceOverlay; var scale = canvas.gameObject.AddComponent<CanvasScaler>(); scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scale.referenceResolution = new Vector2(1920f, 1080f); scale.matchWidthOrHeight = 1f;
            Image Picture(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size, Color colour, Sprite sprite = null) { var i = new GameObject(name).AddComponent<Image>(); i.transform.SetParent(parent, false); var r = i.rectTransform; r.anchorMin = r.anchorMax = anchor; r.anchoredPosition = at; r.sizeDelta = size; i.color = colour; i.sprite = sprite; i.raycastTarget = false; return i; }
            Text Words(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size, int points, Font font, TextAnchor align, Color colour, bool shadow) { var t = new GameObject(name).AddComponent<Text>(); t.transform.SetParent(parent, false); var r = t.rectTransform; r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = at; r.sizeDelta = size; t.font = font; t.fontSize = points; t.alignment = align; t.color = colour; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; if (shadow) { var s = t.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0f, 0f, 0f, .85f); s.effectDistance = new Vector2(1.5f, -1.5f); var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0f, 0f, 0f, .35f); o.effectDistance = new Vector2(2f, 2f); } return t; }
            var c = canvas.transform; var bright = new Color(.95f, .92f, .85f); lens = Picture("Lens", c, Vector2.one * .5f, Vector2.zero, new Vector2(2600f, 1300f), Color.black, Lens()); lens.enabled = false;
            goalBack = Picture("Goal back", c, Vector2.zero, new Vector2(330f, 92f), new Vector2(1250f, 420f), Color.clear, Soft()); lineBack = Picture("Line back", c, new Vector2(.5f, 0f), new Vector2(0f, 250f), new Vector2(1500f, 300f), Color.clear, goalBack.sprite); goal = Words("Goal", c, Vector2.zero, new Vector2(64f, 56f), new Vector2(760f, 120f), 34, print, TextAnchor.LowerLeft, bright, true); goalGroup = goal.gameObject.AddComponent<CanvasGroup>();
            prompt = Words("Prompt", c, new Vector2(.5f, .5f), new Vector2(0f, -128f), new Vector2(900f, 60f), 32, print, TextAnchor.MiddleCenter, bright, true);
            line = Words("Line", c, new Vector2(.5f, 0f), new Vector2(0f, 210f), new Vector2(1100f, 120f), 38, print, TextAnchor.LowerCenter, bright, true); lineGroup = line.gameObject.AddComponent<CanvasGroup>(); lineGroup.alpha = 0f;
            dot = Picture("Dot", c, Vector2.one * .5f, Vector2.zero, Vector2.one * 6f, new Color(1f, 1f, 1f, .7f), Round()); ring = Picture("Ring", c, Vector2.one * .5f, Vector2.zero, Vector2.one * 46f, new Color(1f, .72f, .42f, .9f), Ring()); ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = 2; ring.fillAmount = 0f;
            paper = Picture("Paper", c, Vector2.one * .5f, Vector2.zero, new Vector2(760f, 860f), Color.white, sheet); paperAt = paper.rectTransform; paperAt.localRotation = Quaternion.Euler(0f, 0f, -1.6f); note = Words("Note", paper.transform, Vector2.one * .5f, new Vector2(8f, 10f), new Vector2(620f, 720f), 46, hand, TextAnchor.MiddleLeft, new Color(.10f, .10f, .16f), false); note.lineSpacing = 1.12f; paper.gameObject.SetActive(false);
            shade = Picture("Shade", c, Vector2.one * .5f, Vector2.zero, new Vector2(4000f, 2400f), new Color(0f, 0f, 0f, 0f)); pause = Words("Pause", c, Vector2.one * .5f, Vector2.zero, new Vector2(1100f, 700f), 38, print, TextAnchor.MiddleCenter, bright, false); pause.enabled = false;
        }

        private static Sprite Draw(int w, int h, System.Func<float, float, float> alpha) { var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var p = new Color[w * h]; for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) p[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha((x + .5f) / w * 2f - 1f, (y + .5f) / h * 2f - 1f))); t.SetPixels(p); t.Apply(); return Sprite.Create(t, new Rect(0, 0, w, h), Vector2.one * .5f); }
        private static Sprite Soft() => Draw(128, 64, (x, y) => { var k = Mathf.Clamp01(1f - x * x - y * y); return k * k; });
        private static Sprite Round() => Draw(32, 32, (x, y) => (1f - Mathf.Sqrt(x * x + y * y)) * 8f);
        private static Sprite Ring() => Draw(96, 96, (x, y) => (.12f - Mathf.Abs(Mathf.Sqrt(x * x + y * y) - .84f)) * 24f);
        private static Sprite Lens() => Draw(520, 260, (x, y) => { float a = Mathf.Sqrt((x * 2f - .36f) * (x * 2f - .36f) + y * y), b = Mathf.Sqrt((x * 2f + .36f) * (x * 2f + .36f) + y * y); return (Mathf.Min(a, b) - .72f) * 9f; });

        public void Goal(string words) { if (words == shown) return; shown = words; goal.text = words; goalGroup.alpha = 0f; }
        public void Prompt(string words) { prompt.text = words ?? string.Empty; dot.color = new Color(1f, 1f, 1f, string.IsNullOrEmpty(words) ? .35f : .95f); }
        public void Say(string words, float seconds = 5f) { line.text = words; lineUntil = Time.time + seconds; }
        public void Progress(float amount) => ring.fillAmount = amount;
        public void Glass(bool on) => lens.enabled = on;
        public void Read(string words) { note.text = words; Reading = true; noteOpen = 0f; paper.gameObject.SetActive(true); }
        public void Close() { Reading = false; }
        public void Shade(float amount) => shade.color = new Color(0f, 0f, 0f, amount);
        public void Pause(string words) { pause.enabled = words != null; pause.text = words ?? string.Empty; if (words != null) shade.color = new Color(.02f, .02f, .025f, .82f); }

        public void Tick(bool quiet)
        {
            var d = Time.unscaledDeltaTime; goalGroup.alpha = Mathf.MoveTowards(goalGroup.alpha, Reading || quiet ? 0f : .95f, d * 1.6f); lineGroup.alpha = Mathf.MoveTowards(lineGroup.alpha, Time.time < lineUntil && !quiet && !Reading ? 1f : 0f, d * 2.5f); goalBack.color = new Color(.02f, .02f, .03f, goalGroup.alpha * .66f); lineBack.color = new Color(.02f, .02f, .03f, lineGroup.alpha * .62f);
            prompt.enabled = dot.enabled = !Reading && !quiet && !lens.enabled; noteOpen = Mathf.MoveTowards(noteOpen, Reading ? 1f : 0f, d * 4f); var e = 1f - (1f - noteOpen) * (1f - noteOpen); paperAt.anchoredPosition = new Vector2(330f, -1080f + 1070f * e); if (!Reading && noteOpen <= 0f && paper.gameObject.activeSelf) paper.gameObject.SetActive(false);
        }
    }
}
