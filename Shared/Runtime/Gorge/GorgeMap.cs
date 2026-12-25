namespace StorybookFarm.Gorge
{
    /// <summary>Where everything is. x runs along the cliff, z from the near wall (0) to the far wall (45), y up; the farm lies at 0.</summary>
    public static class GorgeMap
    {
        private static GorgePlace _place;
        public static GorgePlace Place => _place ??= Build();

        public static GorgePlace Build() { var p = new GorgePlace(); Farm(p); Town(p); Fronts(p); return p; }

        private static void Farm(GorgePlace p)
        {
            p.Flat("farm", -20f, -24f, 20f, 0f, 0f, "earth"); p.Flat("rim", -5f, -.4f, 5f, 3f, 0f, "moss"); p.Flat("station", -18.5f, -.4f, -14.5f, 2f, 0f);
            for (var i = 0; i < 12; i++) p.Put("soil" + (i + 1), "soil", -15.5f + i % 4 * 2.4f, 0f, -17.5f + i / 4 * 2.6f);
            p.Put("well", "well", -4.5f, 0f, -16f); p.Solid(-4.5f, 0f, -16.9f, .7f, 0f, 0f, "well", 1.2f); foreach (var (x, z) in new[] { (-7.6f, -6.2f), (19.2f, -11f), (-19.2f, -21f) }) p.Solid(x, 0f, z, .5f, 0f, 0f, "tree", 4f);
            // the house: four walls with a door gap to the south
            p.Solid(13f, 0f, -22f, 5f, .12f, 0f, "wall", 3f); p.Solid(8f, 0f, -18f, .12f, 4f, 0f, "wall", 3f); p.Solid(18f, 0f, -18f, .12f, 4f, 0f, "wall", 3f); p.Solid(9.9f, 0f, -14f, 1.9f, .12f, 0f, "wall", 3f); p.Solid(16.1f, 0f, -14f, 1.9f, .12f, 0f, "wall", 3f);
            p.Put("bed", "bed", 10.6f, 0f, -20f); p.Solid(9.2f, 0f, -20.6f, .8f, 1f, 0f, "bed", .6f); p.Put("stove", "stove", 16.2f, 0f, -20.2f); p.Solid(17.2f, 0f, -20.4f, .5f, .6f, 0f, "stove", 1.2f); p.Put("chest", "chest", 16.4f, 0f, -16.4f); p.Solid(17.3f, 0f, -16.4f, .4f, .6f, 0f, "chest", .7f);
            p.Put("phone0", "phone", 3.8f, 0f, 2.2f); p.Put("hoist0", "hoistTop", -8f, 0f, -1f); p.Cable("car1", new P3(-16.5f, 0f, 1.5f), new P3(-21f, -16f, 10.2f));
        }

        // The hanging town, down to -34.
        private static void Town(GorgePlace p)
        {
            p.Run("stairs1", new P3(5f, 0f, 1.5f), new P3(14f, -6f, 1.5f), 2f); p.Flat("landing1", 14f, .2f, 18f, 5.6f, -6f); p.Run("stairs2", new P3(14f, -6f, 4.4f), new P3(5f, -12f, 4.4f), 2f);
            p.Flat("landing2", 0f, .2f, 5f, 5.6f, -12f); p.Run("stairs3", new P3(0f, -12f, 1.5f), new P3(-6f, -16f, 1.5f), 2f);
            p.Flat("square", -23f, .2f, -6f, 11f, -16f); House(p, -20f, -16f, 1.6f); House(p, -13f, -16f, 1.6f);
            p.Put("shop", "shop", -20f, -16f, 3.7f); p.Put("cafe", "cafe", -13f, -16f, 3.7f); p.Put("basket", "notes", -10.4f, -16f, 3.6f); p.Put("depot", "depot", -8f, -16f, 9.6f); p.Put("lender", "lender", -21.6f, -16f, 7.4f);
            p.Run("bridge1", new P3(-12f, -16f, 11f), new P3(-12f, -12f, 40f), 2f, "bridge"); p.Flat("far1", -18f, 40f, 3f, 45f, -12f); Door(p, "houseA", -16f, -12f); Door(p, "houseB", -1f, -12f);
            p.Run("stairs4", new P3(3f, -12f, 41.5f), new P3(17f, -22f, 41.5f), 2f); p.Flat("far2", 17f, 40f, 29f, 45f, -22f); Door(p, "houseC", 26f, -22f);
            p.Run("bridge2", new P3(20f, -22f, 40f), new P3(20f, -26f, 5.4f), 2f, "bridge"); p.Flat("lane", 8f, .2f, 26f, 5.4f, -26f); House(p, 24f, -26f, 1.2f, 1.4f, 1f); p.Put("houseD", "house", 23.6f, -26f, 3f);
            p.Run("stairs5", new P3(-6f, -16f, 4.2f), new P3(8f, -26f, 4.2f), 2f); p.Run("stairs6", new P3(8f, -26f, 1.7f), new P3(-4f, -34f, 1.7f), 2f);
            p.Flat("pier", -16f, .2f, -4f, 8f, -34f); p.Put("hoist1", "hoist", -14.4f, -34f, 6.8f); p.Put("phone1", "phone", -6f, -34f, 5f);
            p.Cable("car2", new P3(-11f, -34f, 7.6f), new P3(-11f, -30f, 40.6f)); p.Flat("far3", -20f, 40f, -6f, 45f, -30f); Door(p, "houseE", -18f, -30f);
            p.Flat("nook", 27f, 40f, 32f, 45f, -30f, "rock"); p.Rope("rope1", new P3(29.6f, -30f, 42.5f), new P3(28.7f, -22f, 42.5f));
            Finds(p, 1, new P3(16.8f, -6f, 4.8f), new P3(1f, -12f, .9f), new P3(-22.2f, -16f, 1f), new P3(2.2f, -12f, 40.8f), new P3(28f, -22f, 44.4f), new P3(25.2f, -26f, 4.6f), new P3(-15.2f, -34f, 1f), new P3(-7f, -30f, 44.2f), new P3(31f, -30f, 43.8f));
            p.Rope("ropeDown", new P3(-5.6f, -44f, 8.2f), new P3(-5.6f, -34f, 7.4f));
        }

        // Houses without rooms, down to -76. Three parts of the way turn while nobody looks.
        private static void Fronts(GorgePlace p)
        {
            p.Flat("front1", -10f, .2f, 10f, 9f, -44f, "stage"); Facade(p, -7f, -44f, 1.2f); Facade(p, 2f, -44f, 1.2f); Facade(p, 7.6f, -44f, 1.2f);
            p.Flat("front2", -12f, .2f, 12f, 10f, -52f, "stage"); Facade(p, -8f, -52f, 1.2f); Facade(p, 0f, -52f, 1.2f); Facade(p, 9f, -52f, 1.2f);
            p.Flat("far4", -13f, 38f, 8f, 45f, -50f, "stage"); Facade(p, -9f, -50f, 43.8f); Facade(p, 3f, -50f, 43.8f);
            p.Turning("turnA", new P3(0f, -47f, 9f), 3);
            p.Rope("ladderA0", new P3(-7f, -52f, 9.4f), new P3(-7f, -44f, 8.5f), "ladder", "turnA", 0); p.Rope("ladderA1", new P3(7f, -52f, 9.4f), new P3(7f, -44f, 8.5f), "ladder", "turnA", 1);
            p.Run("bridgeA2", new P3(3f, -44f, 9f), new P3(3f, -50f, 38f), 1.6f, "bridge", "turnA", 2); p.Run("bridge3", new P3(-10f, -50f, 38f), new P3(-10f, -52f, 10f), 1.6f, "bridge");
            p.Flat("front3", -10f, .2f, 15f, 11f, -60f, "stage"); Facade(p, -5f, -60f, 1.2f); Facade(p, 5f, -60f, 1.2f); Facade(p, 12f, -60f, 1.2f);
            p.Turning("turnB", new P3(0f, -56f, 10f), 2);
            p.Rope("ladderB0", new P3(9f, -60f, 10.4f), new P3(9f, -52f, 9.5f), "ladder", "turnB", 0); p.Rope("ladderB1", new P3(-7.6f, -60f, 10.4f), new P3(-7.6f, -52f, 9.5f), "ladder", "turnB", 1);
            p.Run("bridge4", new P3(12f, -60f, 11f), new P3(12f, -64f, 38f), 1.6f, "bridge"); p.Flat("far5", -4f, 38f, 16f, 45f, -64f, "stage"); Facade(p, 1f, -64f, 43.8f); Facade(p, 12f, -64f, 43.8f);
            p.Run("stairs7", new P3(-10f, -60f, 3f), new P3(-22f, -68f, 3f), 1.8f); p.Flat("front4", -34f, .2f, -22f, 9f, -68f, "stage"); Facade(p, -30f, -68f, 1.2f); Facade(p, -25f, -68f, 1.2f);
            p.Turning("turnC", new P3(-28f, -72f, 9f), 2);
            p.Rope("ropeC0", new P3(-24f, -76f, 9.2f), new P3(-24f, -68f, 8.4f), "rope", "turnC", 0); p.Rope("ropeC1", new P3(-32f, -76f, 9.2f), new P3(-32f, -68f, 8.4f), "rope", "turnC", 1);
            p.Flat("low", -36f, .2f, -20f, 11f, -76f, "rock");
            // Doors stand alone. Which one leads to which is the fourth thing that turns.
            p.Turning("doors", new P3(9f, -43f, 3f), 3, 20f);
            p.Put("door0", "door", 9f, -44f, 6f, null, "0"); p.Put("door1", "door", -11f, -50f, 40.4f, null, "1"); p.Put("door2", "door", 14f, -60f, 6f, null, "2"); p.Put("door3", "door", -33f, -68f, 6f, null, "3");
            p.Put("hoist2", "hoist", 11f, -52f, 5f); p.Put("hoist3", "hoist", -34.4f, -76f, 4f); p.Put("phone2", "phone", 0f, -60f, 9.6f);
            Finds(p, 2, new P3(-9.2f, -44f, 7.8f), new P3(-11f, -52f, 4f), new P3(6f, -50f, 39f), new P3(-12f, -50f, 43f), new P3(14f, -60f, 9.8f), new P3(-3f, -64f, 40f), new P3(15f, -64f, 42f), new P3(-23f, -68f, 5f), new P3(-35f, -76f, 10f), new P3(-28f, -76f, 2f), new P3(-21f, -76f, 6f));
            p.Paper("paper1", new P3(-3f, -44f, 3f), new P3(0f, -44f, 5f), new P3(-4f, -44f, 6.4f), new P3(5f, -44f, 7f)); p.Paper("paper2", new P3(4.6f, -52f, 3f), new P3(-4f, -52f, 3f), new P3(-9f, -52f, 6f), new P3(4f, -52f, 7f));
            p.Paper("paper3", new P3(8f, -64f, 42.6f), new P3(5f, -64f, 41f), new P3(9f, -64f, 40f), new P3(13f, -64f, 40.4f)); p.Paper("paper4", new P3(-27.6f, -68f, 3f), new P3(-31f, -68f, 5f), new P3(-26f, -68f, 6.6f), new P3(-29f, -68f, 7.4f));
        }

        private static void House(GorgePlace p, float x, float y, float z, float halfX = 2f, float halfZ = 1.4f) => p.Solid(x, y, z, halfX, halfZ, 0f, "house", 4f);
        private static void Facade(GorgePlace p, float x, float y, float z) => p.Solid(x, y, z, 1.7f, .25f, 0f, "facade", 5f);
        private static void Door(GorgePlace p, string id, float x, float y) { House(p, x, y, 44.2f, 1.6f, .8f); p.Put(id, "house", x, y, 42.4f); }
        private static void Finds(GorgePlace p, int layer, params P3[] at) { for (var i = 0; i < at.Length; i++) p.Put("find" + layer + "_" + i, "find", at[i].x, at[i].y, at[i].z); }

        /// <summary>Three ways to pair four doors.</summary>
        public static int DoorTo(int door, int variant) => door ^ (variant + 1);
    }
}
