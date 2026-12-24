using System;
using System.Linq;
using NUnit.Framework;
using StorybookFarm.Client.Sample;
using StorybookFarm.Client.World;
using StorybookFarm.Protocol.Sample;
using UnityEngine;

namespace StorybookFarm.Client.Tests
{
    public sealed class InputTableTests
    {
        [Test] public void Every_action_can_be_reached_on_all_three_devices()
        {
            foreach (GameAction action in Enum.GetValues(typeof(GameAction)))
            {
                var line = InputTable.Lines.Single(candidate => candidate.Action == action);
                Assert.That(line.Keys, Is.Not.Empty, action + " has no key");
                Assert.That(line.Pad, Is.Not.Empty, action + " has no gamepad button");
                Assert.That(line.Touch, Is.Not.Empty, action + " has no touch control");
                Assert.That(line.OnFoot || line.Driving, action + " is never available");
            }
        }

        [Test] public void No_button_does_two_things_at_once()
        {
            foreach (var driving in new[] { false, true })
            {
                var paths = InputTable.Lines.Where(line => driving ? line.Driving : line.OnFoot)
                    .SelectMany(line => line.Keys.Concat(line.Pad)).ToArray();
                Assert.That(paths, Is.Unique, driving ? "driving" : "on foot");
            }
        }

        [Test] public void A_changed_key_survives_a_restart()
        {
            var saved = PlayerPrefs.GetString("sample.input.Camera.Keys", string.Empty);
            try
            {
                using (var map = new InputMap(null)) map.Rebind(GameAction.Camera, DeviceKind.KeyboardMouse, "<Keyboard>/k");
                using (var map = new InputMap(null)) Assert.That(map.Prompt(GameAction.Camera), Is.EqualTo("K"));
            }
            finally { PlayerPrefs.SetString("sample.input.Camera.Keys", saved); }
        }

        [Test] public void The_shared_scenery_uses_the_same_names_as_the_client()
        {
            Assert.That(Enum.GetNames(typeof(RegionId)), Is.EqualTo(Enum.GetNames(typeof(BiomeId))));
            Assert.That(Enum.GetNames(typeof(SceneryKind)), Is.EqualTo(Enum.GetNames(typeof(PropKind))));
        }

        [Test] public void The_grey_city_stands_where_the_layout_says()
        {
            var root = new GameObject("City test");
            try
            {
                new GreyCity(root.transform);
                foreach (var building in LayoutData.Buildings)
                {
                    var box = root.transform.Find("Sample stand-ins/" + building.Id);
                    Assert.That(box, Is.Not.Null, building.Id);
                    Assert.That(box.position.x, Is.EqualTo(building.X).Within(.01f));
                    Assert.That(box.position.z, Is.EqualTo(building.Z).Within(.01f));
                    Assert.That(box.position.y - building.Height * .5f,
                        Is.EqualTo(Ground.At(building.X, building.Z)).Within(.05f));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
