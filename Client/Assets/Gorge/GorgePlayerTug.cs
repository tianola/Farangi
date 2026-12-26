using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StorybookFarm.Gorge
{
    /// <summary>-gorgeTug: what hands do in a fight, with a real mouse and keyboard: pull something out of a foe, snatch back what was just taken, and pick up what got away.</summary>
    public sealed partial class GorgePlayer
    {
        private IEnumerator Tugs()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var real in InputSystem.devices.ToArray()) InputSystem.DisableDevice(real); InputSystem.AddDevice<Keyboard>().MakeCurrent(); InputSystem.AddDevice<Mouse>().MakeCurrent();
            State.clock = 480f; Alone("phone1"); yield return new WaitForSecondsRealtime(3f); State.foes.Clear();

            var foe = Beside(9); foe.act = "open"; foe.time = -6f; yield return new WaitForSecondsRealtime(.6f); yield return Offered("pull", "off-balance"); Check(GorgeGame.TugOf(Me.body) == foe.id, "E takes hold of it");
            var began = Time.unscaledTime; var shot = 0; var most = 0f; var ahead = _client.Yaw; var side = ahead + 80f;
            while (Time.unscaledTime - began < 25f && GorgeGame.TugOf(Me.body) == foe.id) { var down = (Time.unscaledTime - began) % .7f < .45f; Drag(down, false, down ? -430f : 700f); most = Mathf.Max(most, foe.pull); yield return null; if (shot < 4 && Time.unscaledTime - began > .5f + shot * .8f) { shot++; if (shot == 2) _client.Yaw = side; yield return Picture("pulling"); } }
            _client.Yaw = ahead; Drag(false, false, 0f); Check(!State.foes.Contains(foe) || foe.act == "gone", $"pulled apart after {Time.unscaledTime - began:0.0} s, {most:0.00} m came out, breath {Me.body.breath:0}, it is {foe.act}"); yield return new WaitForSecondsRealtime(.5f); yield return Picture("pulled");

            yield return Robbed("robbed"); Check(_client.Offer?.Verb == "snatch", $"what it took hangs in the air: {_client.Hud.HintText}"); yield return Press(.05f, Key.E); yield return new WaitForSecondsRealtime(.2f); Check(!Game.Missing(Me).Any(), "E snatches it back"); yield return Picture("snatched");

            yield return Robbed("robbed-again"); _thief.time = 60f; yield return new WaitForSecondsRealtime(.5f); Check(Game.Fallen().Any(), "what got away lies somewhere"); if (!Game.Fallen().Any()) yield break;
            var lies = Game.Fallen().First(); State.foes.Clear(); Me.body.At = lies.At; yield return new WaitForSecondsRealtime(3f); State.foes.Clear(); yield return Offered("reclaim", "lying-there"); yield return new WaitForSecondsRealtime(.3f); Check(!Game.Fallen().Any() && !Game.Missing(Me).Any(), "E takes it back"); yield return Picture("taken-back");
        }

        private FoeState _thief;
        private void Alone(string spot) { State.foes.Clear(); Me.body.At = Game.Place.Spot(spot).At; Me.body.breath = 100f; }
        private FoeState Beside(int life) { var way = Quaternion.Euler(0f, _client.Yaw, 0f) * Vector3.forward; return Game.Rouse(GorgeGame.Thief, Me.body.At + new P3(way.x, 0f, way.z), _client.Link.Me, life); }

        // Stands still until something is taken, and stops on the frame where the hands are free again.
        private IEnumerator Robbed(string shot)
        {
            Alone("phone1"); _thief = Beside(40); var began = Time.unscaledTime; while (Time.unscaledTime - began < 40f && _thief.act != "flee") yield return null; Check(_thief.act == "flee" && _thief.has != null, $"robbed after {Time.unscaledTime - began:0.0} s of {_thief.part}");
            began = Time.unscaledTime; while (Time.unscaledTime - began < 1.5f && _client.Offer?.Verb != "snatch") yield return null; yield return Picture(shot);
        }
    }
}
