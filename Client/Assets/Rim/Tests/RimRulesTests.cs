using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StorybookFarm.Rim
{
    public sealed class RimRulesTests
    {
        // Ten metres of ground that climbs to the right, open only where x is below 6.
        private static RimWalk Slope() { var w = new RimWalk { X0 = 0f, Z0 = 0f, Step = .1f, Nx = 101, Nz = 101 }; w.Height = Enumerable.Range(0, 101 * 101).Select(i => i / 101 * .01f).ToArray(); w.Open = Enumerable.Range(0, 101 * 101).Select(i => i / 101 < 60).ToArray(); return w; }

        [Test] public void Ground_is_read_between_the_points() => Assert.AreEqual(.325f, Slope().Ground(3.25f, 4f), 1e-3f);
        [Test] public void A_step_stays_on_the_ground() { var p = Slope().Go(new Vector3(2f, 9f, 5f), new Vector3(1f, 0f, 0f)); Assert.AreEqual(3f, p.x, .01f); Assert.AreEqual(.3f, p.y, .01f); }
        [Test] public void A_long_step_does_not_jump_the_edge() { var p = Slope().Go(new Vector3(5f, 0f, 5f), new Vector3(20f, 0f, 0f)); Assert.Less(p.x, 6f); Assert.Greater(p.x, 5.7f); }
        [Test] public void The_edge_lets_you_slide_along_it() { var p = Slope().Go(new Vector3(5.9f, 0f, 5f), new Vector3(.5f, 0f, .5f)); Assert.Less(p.x, 6f); Assert.Greater(p.z, 5.2f); }
        [Test] public void Outside_the_grid_is_closed() => Assert.IsFalse(Slope().Free(-1f, 5f));

        // Rock fills everything beyond x = 4.
        private static RimRock Wall() { var r = new RimRock { Low = Vector3.zero, Nx = 33, Ny = 33, Nz = 33, Step = .25f }; r.Far = Enumerable.Range(0, 33 * 33 * 33).Select(i => 4f - i / (33 * 33) * .25f).ToArray(); return r; }
        [Test] public void The_camera_stops_before_rock() { var d = Wall().Back(new Vector3(2f, 4f, 4f), Vector3.right, 3f, .2f); Assert.Less(d, 1.85f); Assert.Greater(d, 1.4f); }
        [Test] public void The_camera_goes_all_the_way_back_in_the_open() => Assert.AreEqual(1.5f, Wall().Back(new Vector3(3f, 4f, 4f), Vector3.left, 1.5f, .2f), 1e-4f);

        [Test] public void The_creature_freezes_only_after_a_long_stare() { var s = new RimStare(); s.Tick(true, 1f); Assert.IsFalse(s.Frozen); s.Tick(true, 1f); Assert.IsTrue(s.Frozen); Assert.Greater(s.Wide, 0f); s.Tick(true, 9f); Assert.AreEqual(1f, s.Wide, 1e-4f); }
        [Test] public void The_creature_calms_down_when_you_look_away() { var s = new RimStare(); s.Tick(true, 9f); s.Tick(false, 3f); Assert.IsFalse(s.Frozen); Assert.AreEqual(0f, s.Wide); }

        [Test] public void Paper_never_moves_while_seen() { var p = new RimPaper { Places = 4 }; for (var i = 0; i < 100; i++) Assert.IsFalse(p.Tick(true, 9f, 1f)); Assert.AreEqual(0, p.Place); }
        [Test] public void Paper_comes_one_place_closer_unseen() { var p = new RimPaper { Places = 4 }; Assert.IsFalse(p.Tick(false, 9f, 4.8f)); Assert.IsTrue(p.Tick(false, 9f, .5f)); Assert.AreEqual(1, p.Place); Assert.IsFalse(p.Tick(false, 9f, .5f)); }
        [Test] public void A_glance_starts_the_wait_again() { var p = new RimPaper { Places = 4 }; p.Tick(false, 9f, 3f); p.Tick(true, 9f, .1f); Assert.IsFalse(p.Tick(false, 9f, 3f)); }
        [Test] public void Paper_does_not_touch_you_and_stops_at_the_last_place() { var p = new RimPaper { Places = 2 }; Assert.IsFalse(p.Tick(false, 1f, 9f)); Assert.IsTrue(p.Tick(false, 9f, 9f)); Assert.IsFalse(p.Tick(false, 9f, 9f)); }
        [Test] public void A_wide_screen_costs_no_more_than_the_budget() { Assert.AreEqual(.8f, RimSharp.Share(1920, 1080), 1e-4f); var wide = RimSharp.Share(3440, 1440); Assert.Less(wide, .6f); Assert.AreEqual(RimSharp.Points, wide * wide * 3440f * 1440f, 1e3f); }
        [Test] public void The_telephone_has_more_than_one_thing_to_say() => Assert.Greater(RimGame.Calls.Distinct().Count(), 2);
    }
}
