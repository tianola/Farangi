using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    // How a foe gets to somebody: straight on while it can, and around whatever stands between.
    public sealed partial class GorgeGame
    {
        private const float Cell = .4f, Look_ = 16f, Rethink = .8f; private const int MostCells = 1400, AtOnce_ = 60;
        /// <summary>The way one foe is on: its corners, the last one first.</summary>
        internal sealed class FoeWay { public readonly List<P3> Corners = new List<P3>(); public P3 For; public double Again; public float Still; }
        private struct Spot_ { public int X, Z, From; public P3 At; public float Cost; public bool Done; }
        private const int Half = (int)(Look_ / Cell), Wide_ = Half * 2 + 1; private Spot_[] _spots; private int[] _cellOf; private (float worth, int spot)[] _heap; private int _spotsUsed, _heaped; // all of it is made once and used again

        private FoeState _thinks; private P3 _start; private int _best, _done; // one foe at a time looks for its way, a little in every tick

        internal void Toward(FoeState f, P3 to, float pace)
        {
            var l = P3.Flat(f.at, to); if (l < .05f) return; var w = f.way ??= new FoeWay();
            if (w.Corners.Count > 0 && P3.Flat(w.For, to) > 1.2f && Now >= w.Again) Plan(f, w, to);
            if (w.Corners.Count > 0)
            {
                var next = w.Corners[w.Corners.Count - 1]; if (P3.Flat(f.at, next) < .2f) { w.Corners.RemoveAt(w.Corners.Count - 1); w.Still = 0f; if (w.Corners.Count == 0) return; next = w.Corners[w.Corners.Count - 1]; }
                var was = f.at; Pace(f, next, pace); w.Still = P3.Flat(f.at, was) < pace * Tick * .3f ? w.Still + Tick : 0f; if (w.Still > .4f) { w.Corners.Clear(); w.Still = 0f; } return;
            }
            var before = f.at; Pace(f, to, pace); if (l - P3.Flat(f.at, to) > MathF.Min(l, pace * Tick) * .35f || Now < w.Again) return; f.at = before; Plan(f, w, to);
        }

        private void Pace(FoeState f, P3 to, float pace) { var d = to - f.at; var l = MathF.Sqrt(d.x * d.x + d.z * d.z); if (l < 1e-4f) return; var k = MathF.Min(1f, pace * Tick / l); Stride(f, d.x * k, d.z * k); }

        private float Left(P3 at) => P3.Flat(at, _thinks.way.For) + MathF.Abs(at.y - _thinks.way.For.y);
        private void Plan(FoeState f, FoeWay w, P3 to)
        {
            if (_thinks != null) return; w.For = to; w.Again = Now + Rethink; _thinks = f; _start = f.at; _best = _done = _heaped = 0; _spots ??= new Spot_[Wide_ * Wide_]; _heap ??= new (float, int)[Wide_ * Wide_ * 8]; _cellOf ??= new int[Wide_ * Wide_]; Array.Clear(_cellOf, 0, _cellOf.Length); _spots[0] = new Spot_ { From = -1, At = _start }; _spotsUsed = 1; _cellOf[Half * Wide_ + Half] = 1; Push(Left(_start), 0);
        }

        // Looks for the way over the floor around the foe, cell by cell. When there is none it goes as close as it gets.
        private void Think()
        {
            if (_thinks == null) return; if (_thinks.act == "gone" || !State.foes.Contains(_thinks)) { _thinks = null; return; }
            for (var many = 0; many < AtOnce_; many++)
            {
                if (_heaped == 0 || _done++ >= MostCells) { Decide(); return; } var n = Pop(); if (_spots[n].Done) continue; _spots[n].Done = true; var c = _spots[n]; if (Left(c.At) < Left(_spots[_best].At)) _best = n; if (Left(c.At) < Cell * 1.5f) { Decide(); return; }
                for (var dx = -1; dx <= 1; dx++) for (var dz = -1; dz <= 1; dz++)
                    {
                        if (dx == 0 && dz == 0) continue; int x = c.X + dx, z = c.Z + dz; if (Math.Abs(x) > Half || Math.Abs(z) > Half) continue; var cell = (z + Half) * Wide_ + x + Half; var i = _cellOf[cell] - 1; if (i >= 0 && _spots[i].Done) continue; var cost = c.Cost + (dx != 0 && dz != 0 ? Cell * 1.414f : Cell); if (i >= 0 && _spots[i].Cost <= cost) continue;
                        if (!Walk(c.At, new P3(_start.x + x * Cell, c.At.y, _start.z + z * Cell), out var end)) continue; if (i < 0) { i = _spotsUsed++; _cellOf[cell] = i + 1; }
                        _spots[i] = new Spot_ { X = x, Z = z, From = n, Cost = cost, At = end }; Push(cost + Left(end), i);
                    }
            }
        }

        private void Push(float worth, int spot) { if (_heaped == _heap.Length) return; var i = _heaped++; while (i > 0) { var up = (i - 1) / 2; if (_heap[up].worth <= worth) break; _heap[i] = _heap[up]; i = up; } _heap[i] = (worth, spot); }
        private int Pop() { var top = _heap[0].spot; var last = _heap[--_heaped]; var i = 0; while (true) { var k = i * 2 + 1; if (k >= _heaped) break; if (k + 1 < _heaped && _heap[k + 1].worth < _heap[k].worth) k++; if (_heap[k].worth >= last.worth) break; _heap[i] = _heap[k]; i = k; } _heap[i] = last; return top; }

        // Keeps only the corners. A foe that was pushed meanwhile walks to the first of them from where it is.
        private void Decide()
        {
            var w = _thinks.way; w.Corners.Clear(); w.Still = 0f; w.Again = Now + Rethink; var near = Left(_spots[_best].At) < Left(_start) - .3f; _thinks = null; if (!near) { w.Again = Now + Rethink * 3f; return; } var at = _best; w.Corners.Add(_spots[at].At);
            while (_spots[at].From >= 0) { var back = _spots[at].From; while (_spots[back].From >= 0 && Walk(_spots[_spots[back].From].At, _spots[at].At, out _)) back = _spots[back].From; at = back; if (_spots[at].From >= 0) w.Corners.Add(_spots[at].At); }
        }

        // Whether feet get from one point to another in a straight line, and at which height they arrive.
        private bool Walk(P3 from, P3 to, out P3 end)
        {
            end = from; var far = P3.Flat(from, to); var n = Math.Max(1, (int)MathF.Ceiling(far / .2f)); for (var i = 1; i <= n; i++) { float x = from.x + (to.x - from.x) * i / n, z = from.z + (to.z - from.z) * i / n; if (!Ground.Stand(x, end.y, z, out var h)) return false; end = new P3(x, h, z); } return true;
        }
    }
}
