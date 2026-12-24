using System;
using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Cliff
{
    // The town as plain grey solids. Nothing here is the final look.
    public sealed class CliffWorld
    {
        public const float FarmY = 0f, StationZ0 = 40f, StationZ1 = 92f, StationZ2 = 40f, CabinX = -9f;
        public static readonly Vector3 BedPlace = new Vector3(4.6f, 0f, 88.4f), Letter = new Vector3(1.2f, .95f, 88.6f), Gift = new Vector3(-3.6f, 0f, 86f);
        public static readonly Vector3 WakePlace = new Vector3(3f, .1f, 86.8f);

        public readonly Transform Root;
        public readonly Material Light, Mid, Dark, Darker, Glow, Orange, Leaf, Crop, Soil, Red, Card, Wood, Screen, Siren;
        public readonly Transform Cabin;
        public readonly GameObject Gate;
        public readonly GameObject[] CropViews = new GameObject[CliffDay.MostBeds], SproutViews = new GameObject[CliffDay.MostBeds], TagViews = new GameObject[CliffDay.MostBeds], BedViews = new GameObject[CliffDay.MostBeds];
        public readonly List<Vector3> Phones = new List<Vector3>();
        private readonly System.Random random = new System.Random(1970);

        public static Vector3 Bed(int index) => new Vector3(-5.4f + index % 4 * 3.7f, 0f, 69f + index / 4 * 4.4f);
        public static float StationZ(int level) => level == 1 ? StationZ1 : StationZ0;
        public static Vector3 CabinAt(int level) => new Vector3(CabinX, -CliffRoad.Drop * level, StationZ(level));

        // Street furniture is given by level, by how far along the street, and by side: -1 the rock, 1 the gorge.
        public static Vector3 Street(int level, float z, float side) => CliffRoad.At(CliffRoad.Street(level, z), side);

        public CliffWorld(Transform root)
        {
            Root = root;
            var plain = Resources.Load<Material>("Cliff/Plain"); var glow = Resources.Load<Material>("Cliff/Glow");
            Material Of(Material from, Color colour) { var made = new Material(from); made.SetColor("_BaseColor", colour); return made; }
            Light = Of(plain, new Color(.62f, .62f, .60f)); Mid = Of(plain, new Color(.42f, .42f, .41f)); Dark = Of(plain, new Color(.24f, .24f, .24f)); Darker = Of(plain, new Color(.12f, .12f, .12f));
            Wood = Of(plain, new Color(.40f, .36f, .31f)); Leaf = Of(plain, new Color(.30f, .42f, .22f)); Crop = Of(plain, new Color(.80f, .45f, .18f)); Soil = Of(plain, new Color(.22f, .17f, .13f));
            Orange = Of(plain, new Color(1f, .46f, .12f)); Red = Of(plain, new Color(.70f, .10f, .06f));
            Glow = Of(glow, new Color(.90f, .89f, .82f)); Screen = Of(glow, new Color(.55f, .75f, .66f)); Siren = Of(glow, new Color(1f, 1f, 1f));
            Card = Resources.Load<Material>("Cliff/Card");
            Road(); Tunnels(); Walls(); Ends(); Farm();
            Cabin = MakeCabin(); Stations(); Shops(); Gate = MakeGate();
        }

        private float Next(float least, float most) => least + (float)random.NextDouble() * (most - least);

        private static bool OnSide(Vector3 p) => Mathf.Abs(Mathf.Abs(p.x) - CliffRoad.SideX) < .3f;

        private static bool Opening(float s)
        {
            var p = CliffRoad.At(s);
            if (p.x > 0f || !OnSide(p)) return false;
            var level = CliffRoad.LevelOf(p.y);
            if (Mathf.Abs(p.y + level * CliffRoad.Drop) > .2f) return false;
            return level == 0 && p.z > 58.5f && p.z < 65.5f || level < 3 && Mathf.Abs(p.z - StationZ(level)) < 2.2f;
        }

        private void Road()
        {
            CliffShape deck = new CliffShape(), rail = new CliffShape(), bars = new CliffShape(), wall = new CliffShape(), glow = new CliffShape(), dark = new CliffShape();
            Vector3[] Cut(int i, float a, float b, float low, float high)
            {
                var s = CliffRoad.Along(i); var p = CliffRoad.Point(i); var r = CliffRoad.Right(s); Vector3 down = Vector3.up * low, up = Vector3.up * high;
                return new[] { p + r * a + down, p + r * a + up, p + r * b + up, p + r * b + down };
            }
            for (var i = 0; i < CliffRoad.Count - 1; i++)
            {
                var s = (CliffRoad.Along(i) + CliffRoad.Along(i + 1)) * .5f; var p = CliffRoad.Point(i); var side = OnSide(p);
                void Strip(CliffShape into, float a, float b, float low, float high) => into.Slice(Cut(i, a, b, low, high), Cut(i + 1, a, b, low, high));
                Strip(deck, -CliffRoad.LeftEdge - .3f, CliffRoad.RightEdge + .3f, -.7f, 0f);
                void Fence(float a, float b)
                {
                    Strip(rail, a, b, -.2f, 1.15f); var middle = (a + b) * .5f; Strip(bars, middle - .04f, middle + .04f, 1.05f, 1.15f); Strip(bars, middle - .02f, middle + .02f, .55f, .59f);
                    if (i % 2 == 0) { var foot = p + CliffRoad.Right(s) * middle; bars.Box(foot + Vector3.up * .55f, new Vector3(.05f, 1.1f, .05f)); }
                }
                if (!Opening(s)) Fence(CliffRoad.RightEdge, CliffRoad.RightEdge + .3f);
                var tunnel = CliffRoad.Tunnel(s);
                var open = tunnel < 0f && tunnel + CliffRoad.TunnelHalf > -CliffRoad.LeftEdge && tunnel - CliffRoad.TunnelHalf < -CliffRoad.LeftEdge;
                if (!open && side) Strip(wall, -CliffRoad.LeftEdge - .3f, -CliffRoad.LeftEdge, -.2f, 3.4f);
                else if (!open) Fence(-CliffRoad.LeftEdge - .3f, -CliffRoad.LeftEdge);
                else Strip(wall, -CliffRoad.LeftEdge - .3f, -CliffRoad.LeftEdge, 3.1f, 3.9f);
                if (side && tunnel >= 0f && i % 8 == 0)
                {
                    var right = CliffRoad.Right(s); var at = p - right * (CliffRoad.LeftEdge - .02f) + Vector3.up * 1.9f;
                    (i % 24 == 0 ? dark : glow).Disc(at, right, i % 24 == 0 ? 1f : .5f);
                }
            }
            for (var s = 9f; s < CliffRoad.Length; s += 18f) // lamps, so that the slope can be read from afar
            {
                if (CliffRoad.Tunnel(s) < 0f) continue;
                var p = CliffRoad.At(s, -CliffRoad.LeftEdge + .2f);
                dark.Round(p, p + Vector3.up * 3.6f, .05f, .05f, 5); glow.Ball(p + Vector3.up * 3.7f, Vector3.one * .19f, 7, 5);
            }
            deck.Build("Road", Mid, Root, true); rail.Build("Rail", Dark, Root, true).GetComponent<MeshRenderer>().enabled = false; bars.Build("Rail bars", Darker, Root); wall.Build("Street wall", Light, Root, true);
            glow.Build("Street lights", Glow, Root, false, false); dark.Build("Street doors", Darker, Root, false, false);
        }

        private void Tunnels()
        {
            CliffShape floor = new CliffShape(), rock = new CliffShape(), glow = new CliffShape();
            foreach (var start in CliffRoad.TunnelStarts)
                for (var t = 0f; t < CliffRoad.TunnelLength; t += 1f)
                {
                    float a = start + t, b = a + 1f, o = CliffRoad.Tunnel(a), q = CliffRoad.Tunnel(b);
                    void Strip(CliffShape into, float left, float right, float low, float high) => into.Slice(
                        new[] { CliffRoad.At(a, o + left) + Vector3.up * low, CliffRoad.At(a, o + left) + Vector3.up * high, CliffRoad.At(a, o + right) + Vector3.up * high, CliffRoad.At(a, o + right) + Vector3.up * low },
                        new[] { CliffRoad.At(b, q + left) + Vector3.up * low, CliffRoad.At(b, q + left) + Vector3.up * high, CliffRoad.At(b, q + right) + Vector3.up * high, CliffRoad.At(b, q + right) + Vector3.up * low });
                    if (o - 3f > -CliffRoad.LeftEdge) continue;
                    Strip(floor, -3.3f, 3.3f, -.7f, -.02f); Strip(rock, -3.3f, -3f, -.2f, 4.8f);
                    if (o + 3f < -CliffRoad.LeftEdge) { Strip(rock, 3f, 3.3f, -.2f, 4.8f); Strip(rock, -3.3f, 3.3f, 4.6f, 5f); }
                    if (Mathf.Repeat(t, 14f) < 1f && o + 3f < -CliffRoad.LeftEdge) glow.Box(CliffRoad.At(a, o) + Vector3.up * 4.4f, new Vector3(.2f, .12f, 1.4f));
                }
            floor.Build("Tunnel floor", Dark, Root, true); rock.Build("Tunnel rock", Darker, Root, true); glow.Build("Tunnel lamps", Glow, Root, false, false);
        }

        // House on house on both cliffs. Where a road passes they leave room for it.
        private void Walls()
        {
            const float Column = 7.4f;
            for (var side = -1; side <= 1; side += 2)
            {
                var backing = new CliffShape(); backing.Box(new Vector3(side * 38f, -30f, 125f), new Vector3(5f, 290f, 430f)); backing.Build("Rock", Darker, Root);
                for (var group = 0; group < 9; group++)
                {
                    CliffShape light = new CliffShape(), mid = new CliffShape(), roof = new CliffShape(), glow = new CliffShape(), dark = new CliffShape();
                    for (var c = 0; c < 6; c++)
                    {
                        var z = -60f + (group * 6 + c) * Column; var y = -150f + Next(0f, 5f); var busy = Busy(side, z, Column * .5f);
                        while (y < 88f)
                        {
                            float high = Next(3.2f, 7f), top = Next(2.4f, 4.4f), whole = high + top * .55f; var blocked = false;
                            foreach (var (low, up) in busy) if (y < up && y + high + top > low) { y = up + .05f; blocked = true; break; }
                            if (blocked) continue;
                            House(side, z + Next(-.4f, .4f), y, Next(6f, 7.3f), high, top, random.Next(3) == 0 ? mid : light, roof, glow, dark);
                            y += whole + Next(0f, .9f);
                        }
                    }
                    light.Build("Houses", Light, Root); mid.Build("Houses", Mid, Root); roof.Build("Roofs", Dark, Root); glow.Build("Windows", Glow, Root, false, false); dark.Build("Doors", Darker, Root, false, false);
                }
            }
        }

        private static List<(float, float)> Busy(int side, float z, float half)
        {
            var found = new List<(float, float)>();
            if (z < CliffRoad.FrontZ - 8f || z > CliffRoad.BackZ + 8f) return found;
            for (var i = 0; i < CliffRoad.Count; i += 4)
            {
                var p = CliffRoad.Point(i);
                if (p.x * side < 5f || Mathf.Abs(p.z - z) > half + 2f) continue;
                var tunnel = CliffRoad.Tunnel(CliffRoad.Along(i)) < 0f; float low = p.y - 1f, up = p.y + (tunnel ? 5.2f : 3.5f);
                if (found.Count > 0 && Mathf.Abs(found[found.Count - 1].Item1 - low) < 6f) { var last = found[found.Count - 1]; found[found.Count - 1] = (Mathf.Min(last.Item1, low), Mathf.Max(last.Item2, up)); }
                else found.Add((low, up));
            }
            return found;
        }

        private void House(int side, float z, float y, float wide, float high, float top, CliffShape body, CliffShape roof, CliffShape glow, CliffShape dark)
        {
            var front = side * Next(22.2f, 24f); var deep = 11f; var out_ = new Vector3(-side, 0f, 0f); var centre = new Vector3(front + side * deep * .5f, y + high * .5f, z);
            body.Box(centre, new Vector3(deep, high, wide));
            float x0 = front - side * .45f, x1 = front + side * deep, z0 = z - wide * .5f - .35f, z1 = z + wide * .5f + .35f, e = y + high - .1f;
            var peak = new Vector3(front + side * Next(2f, 4f), y + high + top, z + Next(-1.4f, 1.4f));
            Vector3 a = new Vector3(x0, e, z0), b = new Vector3(x0, e, z1), c = new Vector3(x1, e, z1), d = new Vector3(x1, e, z0);
            foreach (var (p, q) in new[] { (a, b), (b, c), (c, d), (d, a) }) roof.Out(p, q, peak, centre);
            roof.Out(a, b, c, peak); roof.Out(a, c, d, peak);
            for (var floor = 0; floor * 3f + 2.4f < high; floor++)
                for (var w = -1; w <= 1; w += 2)
                {
                    if (random.Next(5) == 0) continue;
                    (random.Next(4) == 0 ? dark : glow).Disc(new Vector3(front - side * .03f, y + 1.5f + floor * 3f, z + w * wide * .24f), out_, Next(.42f, .85f), 12);
                }
            if (random.Next(3) == 0) body.Box(new Vector3(front - side * .7f, y + .1f, z), new Vector3(1.6f, .2f, wide * .8f));
        }

        private void Ends()
        {
            CliffShape glow = new CliffShape(), dark = new CliffShape(), light = new CliffShape();
            var moon = new Vector3(2f, 34f, 236f); glow.Disc(moon, Vector3.back, 13f, 48); // a paper moon on two wires
            foreach (var x in new[] { -8f, 8f }) dark.Round(moon + new Vector3(x, 10f, 0f), moon + new Vector3(x, 120f, 0f), .1f, .1f, 4, false);
            for (var level = 0; level < 4; level++)
                for (var z = 14f; z < 185f; z += 28f)
                {
                    if (level == 0 && z > 48f && z < 96f) continue;
                    var p = new Vector3(1.5f * Mathf.Sin(z), 15f - level * CliffRoad.Drop, z);
                    light.Box(p + Vector3.up * .15f, new Vector3(.5f, .16f, 5f)); glow.Box(p, new Vector3(.22f, .16f, 4.6f));
                    foreach (var q in new[] { -2f, 2f }) dark.Round(p + new Vector3(0f, .2f, q), p + new Vector3(0f, level == 0 ? 90f : 11f, q), .03f, .03f, 3, false);
                }
            // two house fronts with nothing behind them, held up by planks
            foreach (var (x, y, z) in new[] { (9f, -20f, 128f), (-4f, -44f, 24f) })
            {
                light.Box(new Vector3(x, y + 3f, z), new Vector3(5f, 7f, .14f)); dark.Tri(new Vector3(x - 3f, y + 6.5f, z), new Vector3(x + 1f, y + 11f, z), new Vector3(x + 3f, y + 6.5f, z)); dark.Tri(new Vector3(x + 3f, y + 6.5f, z), new Vector3(x + 1f, y + 11f, z), new Vector3(x - 3f, y + 6.5f, z));
                glow.Disc(new Vector3(x - 1f, y + 4f, z - .09f), Vector3.back, .8f); foreach (var q in new[] { -2f, 2f }) { dark.Round(new Vector3(x + q, y + 5f, z), new Vector3(x + q, y + 95f, z), .04f, .04f, 3, false); dark.Round(new Vector3(x + q, y + 5f, z + .1f), new Vector3(x + q, y, z + 3f), .09f, .09f, 4); }
            }
            glow.Build("Moon and tubes", Glow, Root, false, false); dark.Build("Wires", Darker, Root, false, false); light.Build("Fronts", Light, Root);
        }

        private void Farm()
        {
            CliffShape wood = new CliffShape(), light = new CliffShape(), dark = new CliffShape(), glow = new CliffShape(), stop = new CliffShape(), bars = new CliffShape();
            wood.Box(new Vector3(0f, -.5f, 73f), new Vector3(20f, 1f, 42f)); wood.Box(new Vector3(-12.2f, -.35f, 62f), new Vector3(5.2f, .7f, 6.4f));
            void Rail(Vector3 centre, Vector3 size)
            {
                stop.Box(centre + Vector3.up * .55f, size + Vector3.up * 1.1f); foreach (var y in new[] { .55f, 1.08f }) bars.Box(centre + Vector3.up * y, new Vector3(Mathf.Max(.06f, size.x), .06f, Mathf.Max(.06f, size.z)) - new Vector3(size.x < .2f ? .06f : 0f, 0f, size.z < .2f ? .06f : 0f));
                var length = Mathf.Max(size.x, size.z); var way = size.x > size.z ? Vector3.right : Vector3.forward; for (var t = -length * .5f; t <= length * .5f; t += 2f) bars.Box(centre + way * t + Vector3.up * .55f, new Vector3(.06f, 1.1f, .06f));
            }
            Rail(new Vector3(9.9f, 0f, 73f), new Vector3(.12f, 0f, 42f)); Rail(new Vector3(0f, 0f, 52.1f), new Vector3(20f, 0f, .12f)); Rail(new Vector3(0f, 0f, 93.9f), new Vector3(20f, 0f, .12f));
            Rail(new Vector3(-9.9f, 0f, 55.4f), new Vector3(.12f, 0f, 6.7f)); Rail(new Vector3(-9.9f, 0f, 79.6f), new Vector3(.12f, 0f, 28.7f)); Rail(new Vector3(-12.2f, 0f, 58.85f), new Vector3(4.6f, 0f, .12f)); Rail(new Vector3(-12.2f, 0f, 65.15f), new Vector3(4.6f, 0f, .12f));
            foreach (var x in new[] { -9.7f, 9.7f }) foreach (var z in new[] { 53f, 73f, 93f }) dark.Round(new Vector3(x, -.5f, z), new Vector3(x * 1.4f, 90f, z), .07f, .07f, 4, false);
            // the open house: bed, table and the bank's letter
            light.Box(new Vector3(3f, .05f, 88.5f), new Vector3(8f, .1f, 6f)); light.Box(new Vector3(3f, 1.8f, 91.4f), new Vector3(8f, 3.4f, .25f)); light.Box(new Vector3(-.9f, 1.8f, 88.5f), new Vector3(.25f, 3.4f, 6f)); light.Box(new Vector3(6.9f, 1.8f, 88.5f), new Vector3(.25f, 3.4f, 6f));
            Vector3 peak = new Vector3(4.2f, 7.6f, 89f), a = new Vector3(-1.6f, 3.4f, 85f), b = new Vector3(-1.6f, 3.4f, 92f), c = new Vector3(7.6f, 3.4f, 92f), d = new Vector3(7.6f, 3.4f, 85f);
            var room = new Vector3(3f, 2f, 88.5f); foreach (var (p, q) in new[] { (a, b), (b, c), (c, d), (d, a) }) dark.Out(p, q, peak, room); dark.Out(a, b, c, peak); dark.Out(a, c, d, peak);
            wood.Box(new Vector3(5.6f, .35f, 89.6f), new Vector3(1.5f, .5f, 2.6f)); light.Box(new Vector3(5.6f, .66f, 89.4f), new Vector3(1.4f, .14f, 2.2f)); wood.Box(new Vector3(1.2f, .45f, 88.9f), new Vector3(1.5f, .8f, .9f));
            glow.Box(new Vector3(1.2f, .88f, 88.7f), new Vector3(.34f, .02f, .24f)); glow.Ball(new Vector3(3f, 3f, 87f), Vector3.one * .16f, 7, 5);
            wood.Box(Gift + Vector3.up * .45f, new Vector3(1.4f, .9f, .9f));
            foreach (var z in new[] { 67.5f, 74.5f }) { light.Box(new Vector3(0f, 4.6f, z), new Vector3(9f, .12f, .4f)); glow.Box(new Vector3(0f, 4.5f, z), new Vector3(8.6f, .1f, .18f)); foreach (var x in new[] { -4f, 4f }) dark.Round(new Vector3(x, 4.6f, z), new Vector3(x, 90f, z), .03f, .03f, 3, false); }
            wood.Build("Farm floor", Wood, Root, true); light.Build("Farm house", Light, Root, true); dark.Build("Farm roof", Dark, Root, true); stop.Build("Farm rail", Dark, Root, true).GetComponent<MeshRenderer>().enabled = false; bars.Build("Farm bars", Darker, Root); glow.Build("Farm lamps", Glow, Root, false, false);
            for (var i = 0; i < CliffDay.MostBeds; i++)
            {
                var at = Bed(i); CliffShape soil = new CliffShape(), crop = new CliffShape(), sprout = new CliffShape(), tag = new CliffShape();
                soil.Box(at + Vector3.up * .13f, new Vector3(2.9f, .26f, 1.7f)); BedViews[i] = soil.Build("Bed", Soil, Root, true);
                for (var k = 0; k < 3; k++) { var p = at + new Vector3(-1f + k, .26f, 0f); crop.Ball(p + Vector3.up * .26f, new Vector3(.36f, .28f, .36f)); sprout.Round(p, p + new Vector3(.05f, .3f, 0f), .1f, 0f, 5); }
                tag.Box(at + new Vector3(0f, .8f, 0f), new Vector3(.9f, .5f, .05f)); tag.Box(at + new Vector3(0f, .4f, 0f), new Vector3(.06f, .6f, .05f));
                CropViews[i] = crop.Build("Crop", Crop, Root); SproutViews[i] = sprout.Build("Sprout", Leaf, Root); TagViews[i] = tag.Build("Tag", Red, Root);
            }
        }

        private Transform MakeCabin()
        {
            var root = new GameObject("Cable cabin").transform; root.SetParent(Root, false); CliffShape body = new CliffShape(), glow = new CliffShape();
            body.Box(new Vector3(0f, -.08f, 0f), new Vector3(2.4f, .16f, 3f)); body.Box(new Vector3(0f, 2.5f, 0f), new Vector3(2.4f, .14f, 3f)); body.Box(new Vector3(1.15f, .5f, 0f), new Vector3(.1f, 1f, 3f));
            foreach (var z in new[] { -1.45f, 1.45f }) { body.Box(new Vector3(0f, .5f, z), new Vector3(2.4f, 1f, .1f)); foreach (var x in new[] { -1.15f, 1.15f }) body.Box(new Vector3(x, 1.2f, z), new Vector3(.1f, 2.5f, .1f)); }
            body.Box(new Vector3(0f, 3f, 0f), new Vector3(.12f, 1f, .12f)); glow.Box(new Vector3(0f, 2.4f, 0f), new Vector3(.2f, .08f, 1.6f));
            body.Build("Cabin", Mid, root, true); glow.Build("Cabin lamp", Glow, root, false, false); root.position = CabinAt(0);
            return root;
        }

        private void Stations()
        {
            CliffShape deck = new CliffShape(), dark = new CliffShape();
            for (var level = 0; level < 3; level++)
            {
                var at = CabinAt(level);
                deck.Box(at + new Vector3(-3.1f, -.3f, 0f), new Vector3(3.8f, .6f, 4.6f));
                foreach (var z in new[] { -2.25f, 2.25f }) dark.Box(at + new Vector3(-3.1f, .55f, z), new Vector3(3.8f, 1.1f, .1f));
                dark.Box(at + new Vector3(-3.6f, 1.7f, 2.1f), new Vector3(.2f, 3.4f, .2f)); dark.Box(at + new Vector3(-2.4f, 3.5f, 2.1f), new Vector3(3.4f, .2f, .2f));
                if (level == 0) continue;
                var up = CabinAt(level - 1); dark.Round(up + Vector3.up * 3.5f, at + Vector3.up * 3.5f, .05f, .05f, 5, false);
            }
            deck.Build("Station", Mid, Root, true); dark.Build("Station rails", Dark, Root, true);
        }

        public Transform Person(string name, Vector3 at, float yaw, Material cloth, float tall = 2.1f, bool hat = true)
        {
            var root = new GameObject(name).transform; root.SetParent(Root, false); root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            CliffShape body = new CliffShape(), head = new CliffShape(), dark = new CliffShape(); var neck = tall * .74f;
            body.Round(Vector3.zero, Vector3.up * neck, .30f, .13f, 10); body.Round(new Vector3(-.17f, neck * .95f, 0f), new Vector3(-.33f, neck * .45f, .06f), .06f, .05f, 6); body.Round(new Vector3(.17f, neck * .95f, 0f), new Vector3(.33f, neck * .45f, .06f), .06f, .05f, 6);
            head.Ball(Vector3.up * (neck + .15f), new Vector3(.15f, .19f, .15f)); foreach (var x in new[] { -.06f, .06f }) dark.Ball(new Vector3(x, neck + .18f, .135f), Vector3.one * .028f, 6, 4);
            if (hat) { dark.Round(Vector3.up * (neck + .30f), Vector3.up * (neck + .33f), .27f, .27f, 12); dark.Round(Vector3.up * (neck + .32f), Vector3.up * (neck + .68f), .15f, .17f, 12); }
            body.Build("Cloth", cloth, root); head.Build("Head", Light, root); dark.Build("Hat", Darker, root);
            return root;
        }

        public static readonly (Buyer buyer, int level, float z)[] Buyers = { (Buyer.Top, 0, 156f), (Buyer.Middle, 1, 48f), (Buyer.Deep, 2, 160f), (Buyer.Bottom, 3, 100f) };
        public static readonly (int level, float z)[] Doors = { (1, 24f), (1, 160f), (2, 56f) };
        public const float LockUpZ = 16f, BankZ = 34f, DepotZ = 172f, DockZ = 26f, LoneDoorZ = 150f, RushLevelZ = 70f;

        private void Shops()
        {
            CliffShape wood = new CliffShape(), dark = new CliffShape(), glow = new CliffShape(), screen = new CliffShape(), orange = new CliffShape(), light = new CliffShape();
            CliffRoad.ClearStands();
            void Stall(int level, float z)
            {
                CliffRoad.Stand(level, z, 2.4f, -2f, false);
                var p = Street(level, z, -3.1f); wood.Box(p + Vector3.up * .5f, new Vector3(.8f, 1f, 3.2f)); wood.Box(p + new Vector3(.2f, 2.7f, 0f), new Vector3(2f, .1f, 3.6f)); glow.Box(p + new Vector3(.2f, 2.55f, 0f), new Vector3(.2f, .1f, 2.4f));
                foreach (var q in new[] { -1.6f, 1.6f }) dark.Box(p + new Vector3(.9f, 1.35f, q), new Vector3(.08f, 2.7f, .08f));
            }
            foreach (var (_, level, z) in Buyers) { Stall(level, z); Person("Buyer", Street(level, z, -3.75f), 90f, Dark, 2.2f); }
            Stall(0, DepotZ); Person("Nella", Street(0, DepotZ, -3.75f), 90f, Mid, 1.9f, false);
            CliffRoad.Stand(2, DockZ + 1f, 2.4f, -2.6f, false); CliffRoad.Stand(3, LoneDoorZ, 1f, .8f, false);
            foreach (var (level, z) in new[] { (0, 150f), (1, 70f), (2, 60f) }) CliffRoad.Stand(level, z, .8f, 2.7f, true);
            Person("Rook", Street(2, DockZ, -3.2f), 90f, Darker, 2.6f); wood.Box(Street(2, DockZ + 2f, -3.3f) + Vector3.up * .4f, new Vector3(.8f, .8f, .8f));
            var bank = Street(0, BankZ, -3.7f); light.Box(bank + Vector3.up * 1.1f, new Vector3(.7f, 2.2f, 1.1f)); screen.Box(bank + new Vector3(.36f, 1.5f, 0f), new Vector3(.02f, .5f, .7f));
            void DoorAt(Vector3 p, float wide) { dark.Disc(p + new Vector3(.12f, 1.25f, 0f), Vector3.right, wide, 20); glow.Disc(p + new Vector3(.14f, 1.6f, 0f), Vector3.right, .24f, 12); }
            foreach (var (level, z) in Doors) DoorAt(Street(level, z, -4.05f), 1.2f);
            DoorAt(Street(2, RushLevelZ, -4.05f), 1.2f); DoorAt(Street(0, LockUpZ, -4.05f), 2.2f);
            // a door that belongs to no house
            var lone = Street(3, LoneDoorZ, 0f); foreach (var x in new[] { -.65f, .65f }) wood.Box(lone + new Vector3(x, 1.2f, 0f), new Vector3(.14f, 2.4f, .2f)); wood.Box(lone + Vector3.up * 2.4f, new Vector3(1.5f, .14f, .2f)); glow.Box(lone + Vector3.up * 1.17f, new Vector3(1.16f, 2.3f, .04f));
            dark.Box(Street(3, 181f, 0f) + Vector3.up * 3f, new Vector3(8.6f, 6f, .4f));
            foreach (var p in new[] { new Vector3(-7.6f, 0f, 66.4f), Street(0, 150f, 3.3f), Street(1, 70f, 3.3f), Street(2, 60f, 3.3f) })
            {
                Phones.Add(p); orange.Round(p, p + Vector3.up * 1.25f, .09f, .09f, 8); orange.Round(p, p + Vector3.up * .06f, .32f, .3f, 14); orange.Ball(p + Vector3.up * 1.72f, new Vector3(.5f, .54f, .5f), 14, 9); dark.Box(p + new Vector3(-.42f, 1.7f, 0f), new Vector3(.24f, .44f, .3f));
            }
            wood.Build("Stalls", Wood, Root, true); dark.Build("Shop doors", Darker, Root); glow.Build("Shop lamps", Glow, Root, false, false); screen.Build("Screens", Screen, Root, false, false); orange.Build("Phones", Orange, Root, true); light.Build("Bank", Light, Root, true);
        }

        private GameObject MakeGate()
        {
            var shape = new CliffShape(); var s = CliffRoad.GateAt; var p = CliffRoad.At(s); var turn = Quaternion.LookRotation(CliffRoad.Forward(s));
            for (var i = -4; i <= 4; i++) shape.Box(p + turn * new Vector3(i * .95f, 1.7f, 0f), new Vector3(.12f, 3.4f, .12f), turn);
            foreach (var y in new[] { .4f, 1.8f, 3.2f }) shape.Box(p + Vector3.up * y, new Vector3(8.2f, .14f, .14f), turn);
            shape.Box(p + Vector3.up * 1.7f, new Vector3(2.4f, .9f, .2f), turn);
            return shape.Build("Gate", Darker, Root, true);
        }
    }
}
