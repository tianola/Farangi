using NUnit.Framework;
using StorybookFarm.Client.Sample;
using StorybookFarm.Client.World;
using UnityEngine;

namespace StorybookFarm.Client.Tests
{
    public sealed class CameraRigTests
    {
        private const float Frame = 1f / 60f;
        private Camera camera;
        private GameObject wall;
        private int foot, car;

        [SetUp] public void Build()
        {
            foot = PlayerPrefs.GetInt("sample.camera.foot", 0);
            car = PlayerPrefs.GetInt("sample.camera.car", 0);
            WorldGen.Sample = false;
            camera = new GameObject("Rig test camera").AddComponent<Camera>();
        }

        [TearDown] public void Clear()
        {
            PlayerPrefs.SetInt("sample.camera.foot", foot);
            PlayerPrefs.SetInt("sample.camera.car", car);
            Object.DestroyImmediate(camera.gameObject);
            if (wall != null) Object.DestroyImmediate(wall);
        }

        [Test] public void Each_camera_stands_where_the_design_says()
        {
            var rig = Rig(CameraMode.First, out var player);
            Settle(rig, player);
            Assert.That(camera.transform.position, Is.EqualTo(new Vector3(0f, 1.62f, 0f)).Using<Vector3>(Near));
            Assert.That(camera.fieldOfView, Is.EqualTo(60f).Within(.01f));
            Assert.That(rig.BodyShown, Is.False);

            rig = Rig(CameraMode.Close, out player);
            Settle(rig, player);
            Assert.That(camera.transform.position, Is.EqualTo(new Vector3(.55f, 1.75f, -2.2f)).Using<Vector3>(Near));
            Assert.That(rig.BodyShown, Is.True);

            rig = Rig(CameraMode.Far, out player);
            Settle(rig, player);
            Assert.That(camera.transform.position, Is.EqualTo(new Vector3(.7f, 2.75f, -5f)).Using<Vector3>(Near));
            Assert.That(camera.transform.eulerAngles.x, Is.EqualTo(12f).Within(.01f));
        }

        [Test] public void The_stick_follows_the_camera()
        {
            var rig = Rig(CameraMode.First, out _);
            rig.Look(new Vector2(90f, 0f), false);
            var ahead = rig.ToWorld(Vector2.up);
            Assert.That(ahead.x, Is.EqualTo(1f).Within(.001f));
            Assert.That(ahead.y, Is.EqualTo(0f).Within(.001f));
            var right = rig.ToWorld(Vector2.right);
            Assert.That(right.y, Is.EqualTo(-1f).Within(.001f));
        }

        [Test] public void The_head_stops_at_seventy_five_degrees()
        {
            var rig = Rig(CameraMode.First, out _);
            rig.Look(new Vector2(0f, -500f), false);
            Assert.That(rig.Pitch, Is.EqualTo(75f));
            rig.Look(new Vector2(0f, 500f), false);
            Assert.That(rig.Pitch, Is.EqualTo(-75f));
        }

        [Test] public void A_wall_behind_the_player_pulls_the_camera_in_at_once_and_lets_it_out_slowly()
        {
            var rig = Rig(CameraMode.Far, out var player);
            Settle(rig, player);
            Wall(new Vector3(0f, 2f, -2f));
            rig.Tick(camera, player, Frame);
            Assert.That(camera.transform.position.z, Is.GreaterThan(-1.9f), "The first frame is already in front of the wall.");

            Object.DestroyImmediate(wall);
            Physics.SyncTransforms();
            rig.Tick(camera, player, Frame);
            Assert.That(camera.transform.position.z, Is.GreaterThan(-2.5f), "It must not jump back.");
            Settle(rig, player);
            Assert.That(camera.transform.position.z, Is.EqualTo(-5f).Within(.01f));
        }

        [Test] public void A_post_between_the_head_and_the_camera_does_not_move_it()
        {
            var rig = Rig(CameraMode.Far, out var player);
            Settle(rig, player);
            Wall(new Vector3(0f, 2f, -2f));
            wall.transform.localScale = new Vector3(.22f, 6f, .22f);
            Settle(rig, player);
            Assert.That(camera.transform.position.z, Is.EqualTo(-5f).Within(.01f));
        }

        [Test] public void Walking_past_the_corner_of_a_house_never_throws_the_camera()
        {
            foreach (var mode in new[] { CameraMode.Close, CameraMode.Far })
            {
                var rig = Rig(mode, out var player);
                player.Feet = new Vector3(-6f, 0f, 0f);
                rig.Snap(player);
                Wall(new Vector3(4f, 2f, -1.5f));
                Settle(rig, player);
                var last = camera.transform.position;
                var farthest = 0f;
                for (var t = 0f; t < 3f; t += Frame)
                {
                    player.Feet += Vector3.right * (3.5f * Frame);
                    rig.Tick(camera, player, Frame);
                    farthest = Mathf.Max(farthest, Vector3.Distance(last, camera.transform.position));
                    last = camera.transform.position;
                    Assert.That(last.x > .1f && last.z < -1.45f, Is.False, mode + " looked from behind the wall");
                }
                Assert.That(farthest / Frame, Is.LessThan(CameraProbeMetric.PosSpeedLimit(3.5f) + 6f), mode.ToString());
                Object.DestroyImmediate(wall);
            }
        }

        [Test] public void Pressed_against_a_wall_the_body_steps_out_of_the_picture()
        {
            var rig = Rig(CameraMode.Close, out var player);
            Wall(new Vector3(0f, 2f, -.7f));
            Settle(rig, player);
            Assert.That(rig.BodyShown, Is.False);
            Assert.That(camera.transform.position.z, Is.GreaterThan(-.65f));
        }

        [Test] public void Changing_the_camera_is_a_short_move_and_not_a_cut()
        {
            var rig = Rig(CameraMode.First, out var player);
            Settle(rig, player);
            rig.Next(false);
            var last = camera.transform.position;
            var farthest = 0f;
            for (var t = 0f; t < CameraTuning.ChangeSeconds; t += Frame)
            {
                rig.Tick(camera, player, Frame);
                farthest = Mathf.Max(farthest, Vector3.Distance(last, camera.transform.position));
                last = camera.transform.position;
            }
            Assert.That(farthest, Is.LessThan(.3f));
            rig.Tick(camera, player, Frame);
            Assert.That(camera.transform.position.z, Is.EqualTo(-2.2f).Within(.05f));
        }

        [Test] public void The_choice_is_kept_apart_for_foot_and_car()
        {
            CameraChoice.Keep(false, CameraMode.First);
            CameraChoice.Keep(true, CameraMode.Far);
            var rig = new PlayerCamera();
            var player = new CameraSubject { TopSpeed = 3.5f };
            rig.Snap(player);
            rig.Tick(camera, player, Frame);
            Assert.That(rig.Mode, Is.EqualTo(CameraMode.First));
            player.Driving = true;
            rig.Tick(camera, player, Frame);
            Assert.That(rig.Mode, Is.EqualTo(CameraMode.Far));
            Assert.That(new PlayerCamera().Mode, Is.EqualTo(CameraMode.First), "A restart finds the same camera.");
        }

        [Test] public void Only_a_stick_player_gets_the_camera_swung_behind_and_never_in_first_person()
        {
            Assert.That(TurnedAfterWalkingEast(CameraMode.Close, true), Is.GreaterThan(60f));
            Assert.That(TurnedAfterWalkingEast(CameraMode.Close, false), Is.EqualTo(0f).Within(.01f));
            Assert.That(TurnedAfterWalkingEast(CameraMode.First, true), Is.EqualTo(0f).Within(.01f));
        }

        [Test] public void Comfort_never_leaves_the_allowed_field_of_view()
        {
            var before = CameraChoice.WiderBy;
            try
            {
                CameraChoice.WiderBy = 30f;
                var rig = Rig(CameraMode.First, out var player);
                Settle(rig, player);
                Assert.That(camera.fieldOfView, Is.EqualTo(80f).Within(.01f));
                CameraChoice.WiderBy = -20f;
                Settle(rig, player);
                Assert.That(camera.fieldOfView, Is.EqualTo(45f).Within(.01f));
            }
            finally { CameraChoice.WiderBy = before; }
        }

        private float TurnedAfterWalkingEast(CameraMode mode, bool swings)
        {
            var rig = Rig(mode, out var player);
            player.Heading = 90f; player.Speed = 3.5f;
            for (var t = 0f; t < 4f; t += Frame)
            {
                rig.Look(Vector2.zero, swings);
                rig.Tick(camera, player, Frame);
            }
            return rig.Yaw;
        }

        private static PlayerCamera Rig(CameraMode mode, out CameraSubject player)
        {
            CameraChoice.Keep(false, mode);
            var rig = new PlayerCamera();
            player = new CameraSubject { TopSpeed = 3.5f };
            rig.Snap(player);
            return rig;
        }

        private void Settle(PlayerCamera rig, CameraSubject player)
        {
            Physics.SyncTransforms();
            for (var i = 0; i < 90; i++) rig.Tick(camera, player, Frame);
        }

        private void Wall(Vector3 at)
        {
            wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = at;
            wall.transform.localScale = new Vector3(8f, 6f, .1f);
            wall.layer = CameraObstacles.Layer;
            Physics.SyncTransforms();
        }

        private static int Near(Vector3 a, Vector3 b) => (a - b).magnitude < .01f ? 0 : 1;
    }
}
