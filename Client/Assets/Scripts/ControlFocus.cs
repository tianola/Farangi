using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StorybookFarm.Client
{
    [RequireComponent(typeof(Outline))]
    public sealed class ControlFocus : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        private Outline border;

        private void SetFocus(bool selected)
        {
            if (border == null) border = GetComponent<Outline>();
            border.effectColor = new Color(.12f, .15f, .12f, 1f);
            border.effectDistance = new Vector2(3f, -3f);
            border.useGraphicAlpha = false;
            border.enabled = selected;
        }

        private void OnEnable() => SetFocus(
            EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject);
        private void OnDisable() { if (border != null) border.enabled = false; }
        public void OnSelect(BaseEventData data) => SetFocus(true);
        public void OnDeselect(BaseEventData data) => SetFocus(false);
    }
}
