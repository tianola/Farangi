using System.Collections.Generic;
using System.Linq;

namespace StorybookFarm.Gorge
{
    public sealed class ItemDef
    {
        public string Id, Kind; public int Price, Weight, Layer; // Price: what the shop pays. Layer: where a find lies.
        public int Cost;                                         // what the shop asks, 0 when it does not sell it
    }

    public sealed class CropDef { public string Id, Seed; public int Days, Yield; }
    public sealed class DishDef { public string Id; public (string id, int n)[] Needs; }

    public static class GorgeItems
    {
        public const int Room = 12; // what a basket carries
        public const string Coffee = "coffee", Beans = "beans", Parcel = "parcel", Box = "box";

        private static readonly ItemDef[] Common =
        {
            Seed("seedOnion", 4), Seed("seedTomato", 7), Seed("seedPumpkin", 13),
            Crop("onion", 9), Crop("tomato", 12), Crop("pumpkin", 42, 3),
            Dish("onionPie", 26), Dish("tomatoSoup", 34), Dish("pumpkinStew", 70),
            new ItemDef { Id = Beans, Kind = "beans", Cost = 6, Price = 2, Weight = 1 }, new ItemDef { Id = Coffee, Kind = "drink", Price = 5, Weight = 1 },
            new ItemDef { Id = Parcel, Kind = "parcel", Weight = 3 }, new ItemDef { Id = Box, Kind = "parcel", Weight = 4 },
            Find("button", 1, 10, 1), Find("rainJar", 1, 16, 2), Find("lostKey", 1, 13, 1),
            Find("paperHand", 2, 30, 1), Find("doorknob", 2, 38, 2), Find("paintedWindow", 2, 62, 4),
            Find("echoPod", 3, 58, 1), Find("rootBell", 3, 74, 2), Find("featherLeaf", 3, 96, 3),
            Find("pulley", 4, 88, 2), Find("moonWire", 4, 120, 2), Find("cueSheet", 4, 150, 1),
            Find("fogPearl", 5, 150, 1), Find("oarlock", 5, 190, 3), Find("quietBell", 5, 240, 4),
            Find("lampOfHome", 6, 0, 1),
            Find("tape", 7, 44, 1), Find("gearTooth", 7, 52, 1), Find("lostEye", 7, 78, 2), Find("cog", 8, 320, 5),
            new ItemDef { Id = "wax", Kind = "tool", Price = 1, Weight = 1 }, new ItemDef { Id = "moonDust", Kind = "dose", Weight = 1 }, new ItemDef { Id = "stoneMilk", Kind = "dose", Weight = 1 }, new ItemDef { Id = "backwards", Kind = "dose", Weight = 1 }
        };
        /// <summary>Everything there is: what is known everywhere, and what the levels bring along.</summary>
        public static readonly ItemDef[] All = Common.Concat(GorgeLevels.All.SelectMany(l => l.Items)).ToArray();

        public static readonly CropDef[] Crops =
        {
            new CropDef { Id = "onion", Seed = "seedOnion", Days = 2, Yield = 2 }, new CropDef { Id = "tomato", Seed = "seedTomato", Days = 3, Yield = 3 }, new CropDef { Id = "pumpkin", Seed = "seedPumpkin", Days = 4, Yield = 1 }
        };

        public static readonly DishDef[] Dishes =
        {
            new DishDef { Id = "onionPie", Needs = new[] { ("onion", 2) } }, new DishDef { Id = "tomatoSoup", Needs = new[] { ("tomato", 2), ("onion", 1) } },
            new DishDef { Id = "pumpkinStew", Needs = new[] { ("pumpkin", 1), ("onion", 2) } }, new DishDef { Id = Coffee, Needs = new[] { (Beans, 1) } }
        };

        private static readonly Dictionary<string, ItemDef> ById = All.ToDictionary(i => i.Id);
        public static ItemDef Of(string id) => id != null && ById.TryGetValue(id, out var d) ? d : null;
        public static ItemDef[] Finds(int layer) => All.Where(i => i.Kind == "find" && i.Layer == layer).ToArray();

        private static ItemDef Seed(string id, int cost) => new ItemDef { Id = id, Kind = "seed", Cost = cost, Price = cost / 3 };
        private static ItemDef Crop(string id, int price, int weight = 1) => new ItemDef { Id = id, Kind = "crop", Price = price, Weight = weight };
        private static ItemDef Dish(string id, int price) => new ItemDef { Id = id, Kind = "food", Price = price, Weight = 1 };
        private static ItemDef Find(string id, int layer, int price, int weight) => new ItemDef { Id = id, Kind = "find", Layer = layer, Price = price, Weight = weight };

        // ---- piles ----

        public static int Count(List<Stack> pile, string id) { foreach (var s in pile) if (s.id == id) return s.n; return 0; }
        public static int Weight(List<Stack> pile) { var w = 0; foreach (var s in pile) w += (Of(s.id)?.Weight ?? 0) * s.n; return w; }
        public static bool Fits(List<Stack> basket, string id, int n = 1, int room = Room) => Weight(basket) + (Of(id)?.Weight ?? 0) * n <= room;
        public static void Add(List<Stack> pile, string id, int n = 1)
        {
            if (n == 0) return; for (var i = 0; i < pile.Count; i++) if (pile[i].id == id) { pile[i].n += n; if (pile[i].n <= 0) pile.RemoveAt(i); return; }
            if (n > 0) pile.Add(new Stack { id = id, n = n });
        }
    }
}
