using NUnit.Framework;
using UnityEngine;

namespace StorybookFarm.Cliff.Tests
{
    public sealed class CliffDayTests
    {
        private static CliffDay Worked()
        {
            var day = new CliffDay(); day.ReadLetter();
            for (var i = 0; i < CliffDay.FirstBeds; i++) { Assert.IsTrue(day.Harvest(i)); Assert.IsTrue(day.Load()); Assert.IsTrue(day.Plant(i)); }
            day.TakeParcels(); day.Sell(Buyer.Middle, true); day.Sell(Buyer.Deep, true); for (var i = 0; i < 3; i++) day.Deliver(i);
            return day;
        }

        [Test]
        public void A_perfect_day_still_falls_a_little_short_until_the_evening()
        {
            var day = Worked(); Assert.That(day.Cash, Is.InRange(200, 239));
            day.Tick(.1f, false); Assert.AreEqual(Evening.Ringing, day.Evening); Assert.AreEqual(CliffDay.EveningHour, day.Hour, .01f);
            day.AnswerPhone(); day.TakeRush(); day.DeliverRush(); Assert.GreaterOrEqual(day.Cash, 240);
        }

        [Test]
        public void The_box_pays_more_than_the_rush_but_an_arrest_leaves_less_than_the_debt()
        {
            var honest = Worked(); honest.Tick(.1f, false); honest.AnswerPhone(); honest.TakeRush(); honest.DeliverRush();
            var box = Worked(); box.Tick(.1f, false); box.AnswerPhone(); box.TakeBox(); box.DeliverBox(); Assert.Greater(box.Cash, honest.Cash);
            var caught = Worked(); caught.Tick(.1f, false); caught.AnswerPhone(); caught.TakeBox(); caught.Arrest(); caught.Pay();
            Assert.IsFalse(caught.AllPaid); Assert.GreaterOrEqual(caught.Paid * 2, caught.Due); var (carried, tagged) = caught.Sleep(); Assert.Greater(carried, 0); Assert.IsFalse(tagged);
        }

        [Test]
        public void Paying_opens_one_upgrade_and_sleep_opens_the_bottom()
        {
            var day = Worked(); day.Tick(.1f, false); day.AnswerPhone(); day.TakeBox(); day.DeliverBox(); Assert.IsFalse(day.TakeGift(Upgrade.Beds));
            day.Pay(); Assert.IsTrue(day.TakeGift(Upgrade.Beds)); Assert.IsFalse(day.TakeGift(Upgrade.Net)); Assert.IsFalse(day.BottomOpen);
            day.Sleep(); Assert.IsTrue(day.BottomOpen); Assert.AreEqual(300, day.Due); Assert.AreEqual(CliffDay.MostBeds, day.Beds.Count); Assert.IsTrue(day.Beds.TrueForAll(b => b == BedState.Ripe));
        }

        [Test]
        public void Nothing_paid_seals_two_beds_and_the_bank_closes()
        {
            var day = new CliffDay(); day.ReadLetter(); for (var i = 0; i < 3000; i++) day.Tick(1f, false);
            Assert.IsTrue(day.DeadlinePassed); Assert.AreEqual(0, day.Pay()); var (carried, tagged) = day.Sleep(); Assert.AreEqual(264, carried); Assert.IsTrue(tagged); Assert.IsFalse(day.Harvest(0)); Assert.IsTrue(day.Harvest(2));
        }

        [Test]
        public void The_clock_waits_for_the_letter_for_a_chase_and_a_while_for_the_work()
        {
            var day = new CliffDay(); day.Tick(60f, false); Assert.AreEqual(CliffDay.WakeHour, day.Hour); day.ReadLetter(); day.Tick(50f, true); Assert.AreEqual(CliffDay.WakeHour, day.Hour);
            for (var i = 0; i < 460; i++) day.Tick(1f, false); Assert.AreEqual(Evening.NotYet, day.Evening);
            for (var i = 0; i < 300; i++) day.Tick(1f, false); Assert.AreNotEqual(Evening.NotYet, day.Evening);
        }

        [Test]
        public void The_road_goes_down_without_steps_and_a_car_always_has_room()
        {
            for (var s = 0f; s < CliffRoad.Length - 1f; s += 1f)
            {
                Assert.Less(Mathf.Abs(CliffRoad.At(s + 1f).y - CliffRoad.At(s).y), .25f, "steep at " + s);
                CliffRoad.Room(s, 0f, CliffTruck.Half, out var least, out var most); Assert.Greater(most - least, 1f, "narrow at " + s);
                Assert.AreEqual(s, CliffRoad.Nearest(CliffRoad.At(s), out var side), .2f); Assert.AreEqual(0f, side, .05f);
            }
        }
    }
}
