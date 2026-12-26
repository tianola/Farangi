using System;
using static StorybookFarm.Gorge.GorgeMap;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The shape of the hanging town. From west to east: the Dark quarter across the broken bridge, the square with the
    /// seven-plate table and the roofs above it, the pier with the hatch road below it, and the eastern terraces.
    /// Spot ids of the old small town stay where they were, because other levels and saves know them.
    /// </summary>
    public static class TownPlace
    {
        public const float TableX = -14f, TableZ = 6.8f, TableY = -16f;

        public static void Build(GorgePlace p)
        {
            p.Hole(new P3(-60f, -44f, .35f), new P3(60f, -.75f, 44.65f)); // wider than the gorge below
            Core(p); Square(p); Roofs(p); Pier(p); Dark(p); East(p);
        }

        // The way down from the farm and the old floors, on their old ids.
        private static void Core(GorgePlace p)
        {
            p.Run("stairs1", new P3(5f, 0f, 1.5f), new P3(14f, -6f, 1.5f), 2f); p.Flat("landing1", 14f, .2f, 18f, 5.6f, -6f); p.Run("stairs2", new P3(14f, -6f, 4.4f), new P3(5f, -12f, 4.4f), 2f);
            p.Flat("landing2", 0f, .2f, 5f, 5.6f, -12f); p.Run("stairs3", new P3(0f, -12f, 1.5f), new P3(-6f, -16f, 1.5f), 2f);
            p.Run("bridge1", new P3(-12f, -16f, 11f), new P3(-12f, -12f, 40f), 2f, "bridge"); p.Flat("far1", -18f, 40f, 3f, 45f, -12f); Door(p, "houseA", -16f, -12f); Door(p, "houseB", -1f, -12f);
            p.Run("stairs4", new P3(3f, -12f, 41.5f), new P3(17f, -22f, 41.5f), 2f); p.Flat("far2", 17f, 40f, 29f, 45f, -22f); Door(p, "houseC", 26f, -22f);
            p.Run("bridge2", new P3(20f, -22f, 40f), new P3(20f, -26f, 5.4f), 2f, "bridge"); p.Flat("lane", 8f, .2f, 26f, 5.4f, -26f); House(p, 24f, -26f, 1.2f, 1.4f, 1f); p.Put("houseD", "house", 23.6f, -26f, 3f);
            p.Run("stairs5", new P3(-6f, -16f, 4.2f), new P3(8f, -26f, 4.2f), 2f); p.Run("stairs6", new P3(8f, -26f, 1.7f), new P3(-4f, -34f, 1.7f), 2f);
            Finds(p, 1, new P3(16.8f, -6f, 4.8f), new P3(1f, -12f, .9f), new P3(-22.2f, -16f, 1f), new P3(2.2f, -12f, 40.8f), new P3(28f, -22f, 44.4f), new P3(25.2f, -26f, 4.6f), new P3(-15.2f, -34f, 1f), new P3(-7f, -30f, 44.2f), new P3(31f, -30f, 43.8f));
        }

        private static void Square(GorgePlace p)
        {
            p.Flat("square", -23f, .2f, -6f, 11f, -16f); House(p, -20f, -16f, 1.6f); House(p, -13f, -16f, 1.6f);
            p.Put("shop", "shop", -20f, -16f, 3.7f); p.Put("cafe", "cafe", -13f, -16f, 3.7f); p.Put("basket", "notes", -10.4f, -16f, 3.6f); p.Put("depot", "depot", -8f, -16f, 9.6f); p.Put("lender", "lender", -21.6f, -16f, 7.4f);
            p.Solid(TableX, TableY, TableZ, 1.1f, 0f, 0f, "table", .8f); p.Put("town.table", "table", TableX, TableY, TableZ - 1.6f);
            for (var i = 0; i < 7; i++) { var a = (25f + i * 360f / 7f) * MathF.PI / 180f; p.Put("town.chair" + i, "chair", TableX + MathF.Sin(a) * 1.9f, TableY, TableZ + MathF.Cos(a) * 1.9f, null, i.ToString(), yaw: 25f + i * 360f / 7f + 180f); }
        }

        // Up the drain to the shop roof, over a plank to the cafe roof, along the beam to the mast. A ladder
        // from the mast drops to the square once somebody has been up there.
        private static void Roofs(GorgePlace p)
        {
            p.Flat("roofshop", -22f, .2f, -18f, 3.2f, -11.9f, "roof"); p.Rope("drain", new P3(-22.6f, -16f, 3.6f), new P3(-21.5f, -11.9f, 2.8f), "ladder");
            p.Flat("roofcafe", -15f, .2f, -11f, 3.2f, -11.9f, "roof"); p.Flat("plank", -18.3f, 1.4f, -14.7f, 2.4f, -11.9f, "plank", "gate.town.plank", 1);
            p.Run("beam", new P3(-11.2f, -11.9f, 2f), new P3(-7f, -11.9f, 2f), .6f, "beam"); p.Flat("mastdeck", -7.2f, .8f, -5f, 3.2f, -11.9f, "planks");
            p.Rope("mastrope", new P3(-5.4f, -16f, 4.2f), new P3(-5.6f, -11.9f, 2.8f), "ladder"); p.Bar("mastrope", "town.plank");
            p.Put("town.roof", "roof", -20f, -11.9f, 2.6f); p.Put("town.mast", "mast", -6f, -11.9f, 2f);
        }

        private static void Pier(GorgePlace p)
        {
            p.Flat("pier", -16f, .2f, -4f, 8f, -34f); p.Put("hoist1", "hoist", -14.4f, -34f, 6.8f); p.Put("phone1", "phone", -6f, -34f, 5f); p.Put("fixer", "fixer", -8.6f, -34f, 1.9f); p.Paper("fixer", new P3(-8.6f, -34f, .9f));
            p.Cable("car2", new P3(-11f, -34f, 7.6f), new P3(-11f, -30f, 40.6f)); p.Flat("far3", -20f, 40f, -6f, 45f, -30f); Door(p, "houseE", -18f, -30f);
            p.Flat("nook", 27f, 40f, 32f, 45f, -30f, "rock"); p.Rope("rope1", new P3(29.6f, -30f, 42.5f), new P3(28.7f, -22f, 42.5f));
            p.Rope("ropeDown", new P3(-5.6f, -44f, 8.2f), new P3(-5.6f, -34f, 7.4f));

            // The quay with the rain barrel and the winch brake, and the hatch road: a shut lid, or stairs down to the fronts.
            p.Flat("quay", -30f, .2f, -15.8f, 8f, -34f); p.Put("town.barrel", "barrel", -24f, -34f, 1.6f); p.Put("town.brake", "brake", -28f, -34f, 5.6f);
            p.Flat("hatch", -4.2f, 5.2f, -2f, 7.2f, -34f, "hatch", "gate.town.hatch", 0);
            p.Run("hatchstairs", new P3(-4f, -34f, 6.2f), new P3(7f, -44f, 6.2f), 2f, "stairs", "gate.town.hatch", 1);
        }

        // Across the broken bridge: six shut houses that still breathe. Without planks the only way is down the
        // well and up again, and a ladder is no place for a jar of breath.
        private static void Dark(GorgePlace p)
        {
            p.Run("wstairs", new P3(-23f, -16f, 9.6f), new P3(-31f, -22f, 9.6f), 2f);
            p.Flat("wland", -36f, 2f, -30.8f, 11f, -22f);
            p.Run("plankbridge", new P3(-36f, -22f, 7f), new P3(-42f, -22f, 7f), 1.6f, "bridge", "gate.town.bridge", 1);
            p.Flat("wlow", -48f, 5f, -31f, 12f, -32f, "rock");
            p.Rope("wwell", new P3(-34f, -32f, 10.6f), new P3(-34f, -22f, 10.6f), "ladder");
            p.Rope("wup", new P3(-44f, -32f, 9.4f), new P3(-44f, -22f, 8.4f), "ladder");
            p.Flat("dark", -60f, .2f, -42f, 9f, -22f);
            for (var i = 0; i < 6; i++) { var x = -57.6f + i * 2.8f; House(p, x, -22f, 1.2f, 1.1f, .9f); p.Put("town.window" + i, "window", x, -22f, 2.7f, null, i.ToString()); }
        }

        // The eastern terraces, under the lamp of the house opposite.
        private static void East(GorgePlace p)
        {
            p.Run("estairs", new P3(29f, -22f, 43f), new P3(40f, -30f, 43f), 2f);
            p.Flat("east", 39f, 30f, 60f, 45f, -30f);
            House(p, 46f, -30f, 44f); House(p, 55f, -30f, 38f, 1.6f, 2f);
            p.Put("town.argyro", "lamp", 46f, -30f, 41.4f);
        }
    }
}
