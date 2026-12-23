using System;
using System.Collections.Generic;
using StorybookFarm.Client.World;
using StorybookFarm.Protocol;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace StorybookFarm.Client
{
    // The small builders every panel is made of.
    public sealed partial class FarmUi
    {
        private void FieldLabel(GameObject card, string label, Vector2 pos)
        {
            var text = Text(card, label, 14, new Color(.38f, .32f, .23f), pos);
            ((RectTransform)text.transform).sizeDelta = new Vector2(460, 20);
            text.alignment = TextAnchor.MiddleLeft;
        }

        private RectTransform Stretch(string name, Transform parent)
        {
            var rt = new GameObject(name).AddComponent<RectTransform>();
            rt.SetParent(parent, false); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero; return rt;
        }

        private GameObject Pill(string name, Transform parent, Vector2 anchor, Vector2 size, Vector2 pos, Color color)
        {
            var rt = new GameObject(name).AddComponent<RectTransform>();
            rt.SetParent(parent, false); rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size; rt.anchoredPosition = pos;
            var image = rt.gameObject.AddComponent<Image>();
            // A capsule is right for a button and wrong for a page: past roughly a button's
            // height the shape becomes a lozenge, so anything bigger gets the page corner.
            image.sprite = color == HudPlate ? hud : size.y > 110f || size.x > 620f ? page : size.y < 30f ? chip : pill;
            image.type = Image.Type.Sliced;
            image.color = color;
            // A soft drop shadow lifts plates and buttons off any ground; chips and dots stay flat.
            if (size.y >= 28f && color.a > .7f)
            {
                var lift = rt.gameObject.AddComponent<Shadow>();
                lift.effectColor = new Color(.12f, .08f, .04f, .38f); lift.effectDistance = new Vector2(0f, -3f);
            }
            return rt.gameObject;
        }

        private Button Button(string label, Transform parent, Vector2 anchor, Vector2 size, Vector2 pos, Color color,
            int fontSize, out Text text, out Image image)
        {
            var go = Pill(label + " button", parent, anchor, size, pos, color);
            image = go.GetComponent<Image>();
            text = Text(go, label, fontSize, TextOn(color));
            return go.AddComponent<Button>();
        }

        private InputField Field(string label, Transform parent, string value, Vector2 pos)
        {
            var go = Pill(label, parent, new Vector2(.5f, .5f), new Vector2(460, 54), pos, new Color(1f, 1f, .97f, 1f));
            var field = go.AddComponent<InputField>();
            var area = Text(go, value, 20, Ink);
            ((RectTransform)area.transform).sizeDelta = new Vector2(420, 44);
            area.alignment = TextAnchor.MiddleLeft;
            field.textComponent = area;
            field.targetGraphic = go.GetComponent<Image>();
            field.text = value;
            return field;
        }

        private Text Text(GameObject parent, string value, int size, Color color, Vector2? pos = null)
        {
            var rt = new GameObject("Text").AddComponent<RectTransform>();
            rt.SetParent(parent.transform, false); rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(520, size + 14); rt.anchoredPosition = pos ?? Vector2.zero;
            var text = rt.gameObject.AddComponent<Text>();
            text.font = font; text.text = value; text.fontSize = size; text.color = color;
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            return text;
        }

        private static void Set(ref string cache, Text label, string value)
        {
            if (label == null || value == null || cache == value) return;
            cache = value; label.text = value;
        }
    }
}
