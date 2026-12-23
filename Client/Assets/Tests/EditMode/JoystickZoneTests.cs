using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StorybookFarm.Client.Tests
{
    public sealed class JoystickZoneTests
    {
        [Test] public void CancellingAnInterruptedGestureStopsMovementAndReleasesItsPointer()
        {
            var root = new GameObject("Joystick test", typeof(RectTransform));
            try
            {
                var zone = root.AddComponent<JoystickZone>();
                zone.Stick = new PointerStick();
                zone.Handle = new GameObject("Handle", typeof(RectTransform)).GetComponent<RectTransform>();
                zone.Handle.SetParent(root.transform);
                zone.Stick.Begin(4);
                zone.Stick.Drag(4, Vector2.up);
                zone.Handle.anchoredPosition = new Vector2(0, 40);
                zone.Cancel();
                Assert.That(zone.Stick.Axes, Is.EqualTo(Vector2.zero));
                Assert.That(zone.Handle.anchoredPosition, Is.EqualTo(Vector2.zero));
                Assert.That(zone.Stick.Begin(9), Is.True);
                Assert.That(zone.Stick.Drag(4, Vector2.right), Is.False);
                Assert.That(zone.Stick.End(4), Is.False);
                Assert.That(zone.Stick.Drag(9, Vector2.left), Is.True);
                Assert.That(zone.Stick.Axes, Is.EqualTo(Vector2.left));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test] public void AnotherFingerCannotReleaseTheHandle()
        {
            var root = new GameObject("Joystick test", typeof(RectTransform));
            var eventRoot = new GameObject("Events");
            try
            {
                var events = eventRoot.AddComponent<EventSystem>();
                var zone = root.AddComponent<JoystickZone>();
                zone.Stick = new PointerStick();
                zone.Handle = new GameObject("Handle", typeof(RectTransform)).GetComponent<RectTransform>();
                zone.Handle.SetParent(root.transform);
                zone.Stick.Begin(4); zone.Stick.Drag(4, Vector2.up);
                zone.Handle.anchoredPosition = new Vector2(0, 40);
                zone.OnPointerUp(new PointerEventData(events) { pointerId = 9 });
                Assert.That(zone.Stick.Axes, Is.EqualTo(Vector2.up));
                Assert.That(zone.Handle.anchoredPosition.y, Is.EqualTo(40));
                zone.OnPointerUp(new PointerEventData(events) { pointerId = 4 });
                Assert.That(zone.Stick.Axes, Is.EqualTo(Vector2.zero));
                Assert.That(zone.Handle.anchoredPosition, Is.EqualTo(Vector2.zero));
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(eventRoot); }
        }
    }
}
