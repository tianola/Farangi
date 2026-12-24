using NUnit.Framework;
using UnityEngine;

namespace StorybookFarm.Ledge.Tests
{
    public sealed class LedgeDayTests
    {
        private static LedgeBrew Pot(int sugar) => new LedgeBrew { Water = true, Coffee = 1, Sugar = sugar };
        private static bool Boil(LedgeBrew brew, float seconds) { var over = false; for (var t = 0f; t < seconds; t += .05f) over |= brew.Tick(.05f, 1f); return over; }

        [Test] public void CoffeeRisesOnlyAfterItHasBeenQuiet() { var pot = Pot(1); Boil(pot, LedgeBrew.Quiet - .5f); Assert.That(pot.Foam, Is.EqualTo(0f)); Boil(pot, 5f); Assert.That(pot.Risen); Assert.That(pot.Judge(1), Is.Null); }
        [Test] public void CoffeeLeftAloneBoilsOverOnce() { var pot = Pot(0); Assert.That(Boil(pot, 20f)); Assert.That(pot.Spilled); Assert.That(pot.Risen, Is.False); Assert.That(Boil(pot, 5f), Is.False); Assert.That(pot.Judge(0), Is.Not.Null); }
        [Test] public void ColdCoalsDoNothing() { var pot = Pot(0); for (var i = 0; i < 400; i++) pot.Tick(.05f, 0f); Assert.That(pot.Foam, Is.EqualTo(0f)); }
        [Test] public void WaterAloneNeverRises() { var pot = new LedgeBrew { Water = true }; Assert.That(Boil(pot, 30f), Is.False); Assert.That(pot.Foam, Is.EqualTo(0f)); }
        [TestCase(0, 1)] [TestCase(2, 1)] public void WrongSugarIsNoticed(int put, int wanted) { var pot = Pot(put); Boil(pot, 13f); Assert.That(pot.Judge(wanted), Is.Not.Null); }
        [Test] public void LiftedEarlyHasNoFoam() { var pot = Pot(0); Boil(pot, 8.5f); Assert.That(pot.Judge(0), Is.Not.Null); }

        [Test]
        public void TheEveningGoesFromTheFirstLogToTheLantern()
        {
            var day = new LedgeDay(); Assert.That(day.CoalsReady(), Is.False); Assert.That(day.FireLit()); Assert.That(day.FireLit(), Is.False); Assert.That(day.CoalsReady());
            for (var i = 0; i < 2; i++) { Assert.That(day.BasketHere()); Assert.That(day.NoteRead()); Assert.That(day.Poured()); Assert.That(day.Step, Is.EqualTo(LedgeStep.Load)); Assert.That(day.CupInBasket()); Assert.That(day.BasketThere()); Assert.That(day.Answered()); if (i == 1) Assert.That(day.PhoneAnswered()); }
            Assert.That(day.Coins, Is.EqualTo(4)); Assert.That(day.BasketHere()); Assert.That(day.NoteRead()); Assert.That(day.Poured()); Assert.That(day.Step, Is.EqualTo(LedgeStep.Drink)); Assert.That(day.Drunk()); Assert.That(day.LampUp()); Assert.That(day.LampDown()); Assert.That(day.Step, Is.EqualTo(LedgeStep.End));
        }

        [Test]
        public void EveryStepSaysWhatToDo()
        {
            var day = new LedgeDay(); var brew = new LedgeBrew(); Assert.That(day.Goal(brew, false), Is.Not.Empty); day.FireLit(); day.CoalsReady(); day.BasketHere(); day.NoteRead(); var water = day.Goal(brew, false); brew.Water = true; var coffee = day.Goal(brew, false); brew.Coffee = 1; var sugar = day.Goal(brew, false); brew.Sugar = 1; var fire = day.Goal(brew, false); Assert.That(new[] { water, coffee, sugar, fire }, Is.Unique);
        }

        [Test]
        public void YouCanWalkFromTheCounterToTheBasketAndNotOffTheEdge()
        {
            var at = new Vector2(-.45f, 1.42f); Assert.That(LedgePlan.Free(at));
            foreach (var to in new[] { new Vector2(.6f, 1.2f), new Vector2(1.7f, .95f), new Vector2(1.7f, -.35f), new Vector2(0f, -1.35f), new Vector2(-3f, -1.85f) }) { for (var i = 0; i < 400 && (to - at).magnitude > .06f; i++) at = LedgePlan.Move(at, (to - at).normalized * .04f); Assert.That((to - at).magnitude, Is.LessThan(.1f), "to " + to); }
            for (var i = 0; i < 400; i++) at = LedgePlan.Move(at, new Vector2(0f, -.1f)); Assert.That(at.y, Is.GreaterThan(-2.7f)); for (var i = 0; i < 400; i++) at = LedgePlan.Move(at, new Vector2(.1f, 0f)); Assert.That(at.x, Is.LessThan(4.5f));
        }

        [Test]
        public void EverySoundIsHeardAndNoneIsClipped()
        {
            var root = new GameObject("sound"); var sound = new LedgeSound(root.transform, root.transform); var n = 0;
            foreach (var clip in sound.All)
            {
                var d = new float[clip.samples]; clip.GetData(d, 0); float peak = 0f, sum = 0f, mean = 0f; foreach (var v in d) { Assert.That(float.IsNaN(v), Is.False, clip.name); peak = Mathf.Max(peak, Mathf.Abs(v)); sum += v * v; mean += v; }
                Debug.Log($"[Ledge] sound {clip.name}: {clip.length:0.00} s, peak {peak:0.00}, loudness {Mathf.Sqrt(sum / d.Length):0.000}, step at the loop {Mathf.Abs(d[0] - d[d.Length - 1]):0.000}"); Assert.That(peak, Is.InRange(.05f, 1f), clip.name); Assert.That(Mathf.Abs(mean / d.Length), Is.LessThan(.05f), clip.name); n++;
            }
            Object.DestroyImmediate(root); Assert.That(n, Is.GreaterThan(10));
        }
    }
}
