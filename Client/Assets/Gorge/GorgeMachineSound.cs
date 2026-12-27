using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>What a machine sounds like for as long as it moves: the cable, the crank, the brake that rubs and the water. Pitch and loudness come from its own speed, so a cabin that runs away is heard before it is seen.</summary>
    public sealed class GorgeMachineSound
    {
        private sealed class Voice { public string Clip; public AudioSource Source; public float Want, Pitch = 1f, Best; public Vector3 At; public bool Tried; }
        private readonly Transform _under; private readonly Voice _cable = new Voice { Clip = "Things/cable_run_loop" }, _crank = new Voice { Clip = "Hands/crank_loop" }, _strain = new Voice { Clip = "Hands/rope_strain_loop" }, _water = new Voice { Clip = "Hands/water_hull_loop" };
        public GorgeMachineSound(Transform under) { _under = under; }

        private static void Heard(Voice v, Vector3 ear, Vector3 at, float loud, float pitch) { var near = loud / (1f + (at - ear).magnitude * .12f); if (near <= v.Best) return; v.Best = near; v.At = at; v.Want = loud; v.Pitch = pitch; }

        public void Show(GorgeGame game, Vector3 ear, float step)
        {
            foreach (var v in new[] { _cable, _crank, _strain, _water }) { v.Best = 0f; v.Want = 0f; }
            foreach (var g in game.Place.Grips)
            {
                var s = game.GripOf(g.Id); if (s == null) continue; var fast = Mathf.Abs(s.speed);
                if (g.Brake != null)
                {
                    var at = Vector3.zero; foreach (var c in game.State.cars) if (c.id == g.On) at = GorgeReach.V(game.CarAt(c)) + Vector3.up * 2.4f; if (fast > .03f) Heard(_cable, ear, at, Mathf.Clamp01(.14f + fast * .17f), .72f + Mathf.Min(fast, 6f) * .13f);
                    var pressed = 1f - Mathf.Clamp01(game.Turned(g.Brake) / GorgeCabin.Free); if (fast > .15f && pressed > .03f) Heard(_strain, ear, at, Mathf.Clamp01(pressed * fast * .55f), .8f + fast * .1f);
                }
                else if (g.Endless && fast > .08f) Heard(_crank, ear, GorgeReach.V(game.GripAt(g)) + Vector3.up, Mathf.Clamp01(.12f + fast * .3f), .75f + fast * .3f);
                else if (g.Feeds != null && game.Turned(g.Id) > .08f && game.Place.Car(g.Feeds) is { } lift) Heard(_water, ear, GorgeReach.V(lift.Stops[0]), Mathf.Clamp01(.25f + game.Turned(g.Id) * .6f), .85f + .3f * game.GripOf(game.Turned(GorgeCabin.Line(lift.Id)) < .5f ? GorgeTank.Own(lift.Id) : GorgeTank.Far(lift.Id)).at / GorgeTank.Full);
            }
            foreach (var v in new[] { _cable, _crank, _strain, _water }) Play(v, step);
        }

        private void Play(Voice v, float step)
        {
            if (v.Source == null)
            {
                if (v.Want <= 0f || v.Tried) return; v.Tried = true; var clip = GorgeSounds.One(v.Clip); if (clip == null) return; var go = new GameObject("machine"); go.transform.SetParent(_under, false);
                v.Source = go.AddComponent<AudioSource>(); v.Source.playOnAwake = false; v.Source.clip = clip; v.Source.loop = true; v.Source.volume = 0f; v.Source.spatialBlend = 1f; v.Source.rolloffMode = AudioRolloffMode.Linear; v.Source.minDistance = 3f; v.Source.maxDistance = 45f; v.Source.dopplerLevel = 0f;
            }
            if (v.Want > 0f) v.Source.transform.position = v.At; v.Source.volume = Mathf.MoveTowards(v.Source.volume, v.Want, step * 2.5f); v.Source.pitch = Mathf.Lerp(v.Source.pitch, v.Pitch, 1f - Mathf.Exp(-9f * step));
            if (v.Source.volume > 0f && !v.Source.isPlaying) v.Source.Play(); else if (v.Source.volume <= 0f && v.Source.isPlaying) v.Source.Stop();
        }
    }
}
