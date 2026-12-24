using System;
using System.Text;
using StorybookFarm.Protocol;
using UnityEngine;
using UnityEngine.UI;

namespace StorybookFarm.Client.Sample
{
    // Stand-in until task 6: what the server says, as lines, and a camera button for touch.
    public sealed class TextHud : IHud
    {
        private readonly Text lines;
        private readonly GameObject cameraButton;
        private readonly StringBuilder text = new StringBuilder();
        private FarmSnapshot shown;

        public TextHud(Transform root, Action nextCamera)
        {
            var canvas = new GameObject("Sample HUD stand-in").AddComponent<Canvas>();
            canvas.transform.SetParent(root, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            canvas.gameObject.AddComponent<CanvasScaler>();
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            lines = Label(canvas.transform, new Vector2(0f, .5f), new Vector2(170f, 0f), new Vector2(320f, 220f));
            lines.alignment = TextAnchor.MiddleLeft;

            cameraButton = new GameObject("Camera button");
            var place = cameraButton.AddComponent<RectTransform>();
            place.SetParent(canvas.transform, false);
            place.anchorMin = place.anchorMax = new Vector2(1f, 1f);
            place.anchoredPosition = new Vector2(-60f, -120f);
            place.sizeDelta = new Vector2(96f, 48f);
            cameraButton.AddComponent<Image>().color = new Color(0f, 0f, 0f, .55f);
            cameraButton.AddComponent<Button>().onClick.AddListener(() => nextCamera());
            Label(place, new Vector2(.5f, .5f), Vector2.zero, place.sizeDelta).text = Texts.Get("camera");
        }

        public void Show(FarmSnapshot farm, PlayerSnapshot local, IInputMap input, bool driving)
        {
            var touch = input.Device == DeviceKind.Touch;
            if (cameraButton.activeSelf != touch) cameraButton.SetActive(touch);
            if (ReferenceEquals(farm, shown)) return;
            shown = farm;
            text.Clear();
            if (farm.story != null) text.AppendLine(Texts.Get("goal", farm.story.nowId, farm.story.nowCount, farm.story.nowGoal));
            if (local != null) text.AppendLine(Texts.Get("cash", local.cash));
            if (local?.chase != null && !string.IsNullOrEmpty(local.chase.mode)) text.AppendLine(Texts.Get("chase", local.chase.mode));
            if (driving) text.AppendLine(Texts.Get("getOut", input.Prompt(GameAction.GetOut)));
            if (!touch) text.AppendLine(Texts.Get("camera", input.Prompt(GameAction.Camera)));
            lines.text = text.ToString();
        }

        private static Text Label(Transform parent, Vector2 anchor, Vector2 at, Vector2 size)
        {
            var place = new GameObject("Text").AddComponent<RectTransform>();
            place.SetParent(parent, false);
            place.anchorMin = place.anchorMax = anchor;
            place.anchoredPosition = at;
            place.sizeDelta = size;
            var label = place.gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 14;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }
    }
}
