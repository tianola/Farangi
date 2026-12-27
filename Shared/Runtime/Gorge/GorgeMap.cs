namespace StorybookFarm.Gorge
{
    /// <summary>Where everything is, put together from the levels in Levels/. x runs along the cliff, z from the near wall (0) to the far wall (45), y up; the farm lies at 0.</summary>
    public static partial class GorgeMap
    {
        private static GorgePlace _place;
        public static GorgePlace Place => _place ??= Build();

        public static GorgePlace Build() { var p = new GorgePlace(); p.Hole(new P3(-40f, -9999f, .35f), new P3(36f, 9999f, 44.65f)); /* the gorge itself; a level that is wider adds its own hollow */ p.Add(GorgeLevels.All); Nails(p); p.Weights(); return p; }

        // Small floors that no path reaches. One leaps or glides there, and from each one there is a way on.
        private static void Nails(GorgePlace p)
        {
            Nail(p, "tailor", 19.8f, .6f, 22.2f, 3.2f, -6.4f, "planks", 21.2f, 1.2f); Nail(p, "roper", -30f, 1f, -27f, 4f, -42.6f, "planks", -28.6f, 1.6f); Nail(p, "postman", 20f, 41f, 23f, 44f, -58f, "stage", 21.6f, 43.2f);
            Nail(p, "cook", 12.5f, 34.5f, 15.5f, 37.5f, -101f, "nest", 14f, 36f); Nail(p, "singer", 8f, 18f, 11f, 21f, -136f, "grid", 9.6f, 19.6f); Nail(p, "lamper", 12f, 32f, 15f, 35f, -163f, "jetty", 13.6f, 33.6f);
            p.Put("name.own", "name", -12f, -205f, 32f, null, "own");
            Neighbour(p, "tailor", -17.4f, -16f, 8.6f, 180f); Neighbour(p, "roper", -12f, -34f, 3f, 20f); Neighbour(p, "postman", -10.8f, -16f, 8.8f, 160f); Neighbour(p, "cook", -9f, -12f, 42.6f, 180f); Neighbour(p, "singer", -14f, -16f, 8.6f, 200f); Neighbour(p, "lamper", 2.6f, -12f, 3.4f, 40f);
        }
        private static void Nail(GorgePlace p, string who, float x0, float z0, float x1, float z1, float y, string look, float x, float z) { p.Flat("nail." + who, x0, z0, x1, z1, y, look); p.Put("name." + who, "name", x, y, z, null, who); }
        private static void Neighbour(GorgePlace p, string who, float x, float y, float z, float yaw) => p.Put("n." + who, "neighbour", x, y, z, null, who, yaw);

        internal static void House(GorgePlace p, float x, float y, float z, float halfX = 2f, float halfZ = 1.4f) => p.Solid(x, y, z, halfX, halfZ, 0f, "house", 4f);
        internal static void Facade(GorgePlace p, float x, float y, float z) => p.Solid(x, y, z, 1.7f, .25f, 0f, "facade", 5f);
        internal static void Door(GorgePlace p, string id, float x, float y) { House(p, x, y, 44.2f, 1.6f, .8f); p.Put(id, "house", x, y, 42.4f); }
        internal static void Finds(GorgePlace p, int layer, params P3[] at) { for (var i = 0; i < at.Length; i++) p.Put("find" + layer + "_" + i, "find", at[i].x, at[i].y, at[i].z); }

        /// <summary>Three ways to pair four doors.</summary>
        public static int DoorTo(int door, int variant) => door ^ (variant + 1);
    }
}
