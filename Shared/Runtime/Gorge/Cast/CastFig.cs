using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;

namespace StorybookFarm.Gorge
{
    /// <summary>The bones of a figure where they are before anything moves. All of them are aligned with the figure: x right, y up, z forward.</summary>
    public sealed class CastRig
    {
        public readonly string[] Names; public readonly int[] Parents; public readonly Vector3[] Heads;
        private readonly Dictionary<string, int> _index = new Dictionary<string, int>();
        public CastRig(string[] names, int[] parents, Vector3[] heads) { Names = names; Parents = parents; Heads = heads; for (var i = 0; i < names.Length; i++) _index[names[i]] = i; }
        public int Count => Names.Length;
        public int this[string name] => _index[name];
    }

    /// <summary>One surface of a figure: flat arrays, three numbers for a place, four for colour and for the bones that carry a point.</summary>
    public sealed class CastSkin
    {
        public string Material; public float[] Places, Normals, Weights; public byte[] Colours, Bones; public int[] Triangles;
    }

    /// <summary>What Art/Cast writes.</summary>
    public sealed class CastFig
    {
        public CastRig Rig; public CastSkin[] Skins;

        public static CastFig Read(Stream stream)
        {
            var r = new BinaryReader(stream);
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "FIG1") throw new InvalidDataException("not a figure");
            string Text() => Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
            float[] Floats(int n) { var a = new float[n]; for (var i = 0; i < n; i++) a[i] = r.ReadSingle(); return a; }
            var count = r.ReadInt32(); var names = new string[count]; var parents = new int[count]; var heads = new Vector3[count];
            for (var i = 0; i < count; i++) { names[i] = Text(); parents[i] = r.ReadInt32(); heads[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }
            var skins = new CastSkin[r.ReadInt32()];
            for (var k = 0; k < skins.Length; k++)
            {
                var material = Text(); int points = r.ReadInt32(), triangles = r.ReadInt32();
                var s = skins[k] = new CastSkin { Material = material, Places = Floats(points * 3), Normals = Floats(points * 3), Colours = r.ReadBytes(points * 4), Bones = r.ReadBytes(points * 4), Weights = Floats(points * 4), Triangles = new int[triangles * 3] };
                for (var i = 0; i < s.Triangles.Length; i++) s.Triangles[i] = r.ReadInt32();
            }
            return new CastFig { Rig = new CastRig(names, parents, heads), Skins = skins };
        }
    }
}
