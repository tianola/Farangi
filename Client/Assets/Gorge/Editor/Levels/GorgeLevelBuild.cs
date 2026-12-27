using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StorybookFarm.Rim;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// How one level is drawn, into a scene of its own. A class in Editor/Levels/Its name/ is enough: it is found by itself, the scene of the whole
    /// gorge then leaves that level out, and the game brings its scene when somebody comes near. No shared file has to change.
    /// </summary>
    internal abstract class GorgeLevelBuild
    {
        /// <summary>The Id of the GorgeLevel it draws.</summary>
        public abstract string Id { get; }
        /// <summary>From how many metres its scene is there. It has to be more than one can see into it.</summary>
        public virtual float Near => 60f;
        /// <summary>What runs on top of the scene. A level that moves by itself gives its own view.</summary>
        public virtual Type View => typeof(GorgeLevelView);
        /// <summary>Its own light, or null for the light of its height.</summary>
        public virtual GorgeMood? Mood => null;
        public virtual void Build(GorgeSet set) => set.Plain();
        /// <summary>Pictures for gorge.ps1 -Method Shots: name, eye, what it looks at.</summary>
        public virtual IEnumerable<(string name, Vector3 eye, Vector3 at)> Shots { get { yield break; } }

        public string Scene => "Level " + Id; public string Path => "Assets/Gorge/Scene/Levels/" + Scene + ".unity";
        private static List<GorgeLevelBuild> _all;
        public static List<GorgeLevelBuild> All
        {
            get
            {
                if (_all != null) return _all; var all = TypeCache.GetTypesDerivedFrom<GorgeLevelBuild>().Where(t => !t.IsAbstract).Select(t => (GorgeLevelBuild)Activator.CreateInstance(t)).OrderBy(b => b.Id, StringComparer.Ordinal).ToList();
                foreach (var b in all) if (GorgeMap.Place.Levels.All(l => l.Id != b.Id)) throw new Exception(b.GetType().Name + " draws a level that is not in the map: " + b.Id); if (all.Select(b => b.Id).Distinct().Count() != all.Count) throw new Exception("two classes draw the same level"); return _all = all;
            }
        }
        public static bool Own(string level) => level != null && All.Any(b => b.Id == level);
    }

    /// <summary>The table a level is built on: its part of the map, the shared tools, and one call for every kind of thing.</summary>
    internal sealed class GorgeSet
    {
        public readonly GorgeLevelBuild By; public readonly GorgePlace Place, Own; public readonly GorgeRock Rock; public readonly GorgeTimber Timber; public readonly Transform Root; public readonly RimBuild.JsonNode Info;
        private readonly List<NamedPart> _parts = new List<NamedPart>(), _forms = new List<NamedPart>(); private readonly List<Light> _lamps = new List<Light>();
        /// <summary>Place is the whole gorge, for what must stay clear. Own is what belongs to this level.</summary>
        public GorgeSet(GorgeLevelBuild by, RimBuild.JsonNode info) { By = by; Info = info; Place = GorgeMap.Place; Own = Place.Only(l => l == by.Id); Rock = new GorgeRock(Place, GorgeLevelBuild.Own); Timber = new GorgeTimber(Place, Rock, Own); Root = new GameObject(by.Scene).transform; }

        public Transform Group(string name, Transform under = null) => GorgeBuild.Group(name, under ?? Root);
        public GameObject Emit(string name, Pile pile, Transform under = null, bool shadow = true) => GorgeBuild.Emit(name, pile, under ?? Root, shadow);
        /// <summary>Something the game finds by name. The names are the ones of GorgeLook: car/, lever/, person/, phone/, mimic/, shift/, grip/ and an id.</summary>
        public void Part(string id, GameObject o) => _parts.Add(new NamedPart { Id = id, What = o });
        /// <summary>A shape that is copied while playing.</summary>
        public void Form(string id, GameObject o) { o.SetActive(false); _forms.Add(new NamedPart { Id = id, What = o }); }
        public Light Lamp(Vector3 at, float reach, float power, Color colour) { var l = GorgeBuild.Light(Root, at, reach, power, colour); _lamps.Add(l); return l; }

        /// <summary>The whole level without a look of its own: everything the rules know can be seen, stood on and used.</summary>
        public void Plain() { Cave(); Floors(); Ways(); Things(); Turning(); Moving(); Lamps(); }

        /// <summary>The rock around its air. It ends where the cliff between the two sides begins.</summary>
        public void Cave(float cell = 1f, string mat = "wall")
        {
            var under = Group("Rock"); var turning = new Dictionary<string, Transform>(); foreach (var (name, shift, variant, pile) in GorgeHollow.Skins(Own.Hollows.Select(GorgeHollow.Toward), p => p.z > 22.5f ? p.z > Rock.Front(p.x, p.y, true) - .4f : p.z < Rock.Front(p.x, p.y, false) + .4f, cell, mat)) { var o = Emit(name, pile, shift == null ? under : Turn(shift, variant)); o.AddComponent<MeshCollider>(); }
        }
        private readonly Dictionary<string, Transform> _turns = new Dictionary<string, Transform>();
        /// <summary>The group that is there only while a turning part or a gate stands one way. For a gate 0 is shut and 1 is open.</summary>
        public Transform Turn(string shift, int variant) { var id = "shift/" + shift + "/" + variant; if (_turns.TryGetValue(id, out var t)) return t; _turns[id] = t = Group(shift + " " + variant); t.gameObject.SetActive(variant == 0); Part(id, t.gameObject); return t; }

        public void Floors() { var under = Group("Floors"); foreach (var g in Own.Decks.Where(d => d.Shift == null).GroupBy(d => d is Land ? d.Id : "Floors " + Mathf.FloorToInt(d.Y / 12f))) Floor(g, under, g.Key); }
        private void Floor(IEnumerable<Deck> decks, Transform under, string name) { var p = new Pile(); foreach (var d in decks) if (d is Land l) foreach (var (piece, pile) in GorgePlain.Ground(l)) Emit(piece, pile, under).AddComponent<MeshCollider>(); else { GorgePlain.Deck(p, d, Timber); GorgeBuild.Hard(d, under); } if (!p.Empty) Emit(name, p, under); }
        public void Ways() { var p = new Pile(); foreach (var c in Own.Climbs.Where(c => c.Shift == null)) Timber.Climb(p, c); foreach (var c in Own.Cars) Timber.Cable(p, c); foreach (var h in Own.Kind("hoist")) Timber.Hoist(p, h); if (!p.Empty) Emit("Ropes and cables", p); GorgeBuild.Ropes(Own.Climbs.Where(c => c.Shift == null), Timber, Root, Part); }
        public void Things()
        {
            var under = Group("Things"); var p = new Pile(); foreach (var b in Own.Blocks) { GorgePlain.Solid(p, b); GorgeBuild.Hard(b, under); } if (!p.Empty) Emit("Things", p, under);
            var k = 0; foreach (var s in Own.Spots) if (s.Kind == "raver" || s.Kind == "canteen" || s.Kind == "milkman") { var o = RimBuild.Put("paper@" + k++ % 7, under, GorgeRock.V(s.At), true, "Paper " + s.Id); o.transform.rotation = Quaternion.Euler(0f, s.Yaw, 0f); }
        }
        /// <summary>Floors and ways that turn, and what a gate opens.</summary>
        public void Turning() { foreach (var (shift, count) in GorgeBuild.Turns(Own)) for (var v = 0; v < count; v++) { var root = Turn(shift, v); Floor(Own.Decks.Where(d => d.Shift == shift && d.Variant == v), root, "Turning"); var p = new Pile(); foreach (var c in Own.Climbs.Where(c => c.Shift == shift && c.Variant == v)) Timber.Climb(p, c); if (!p.Empty) Emit("Turning ways", p, root); GorgeBuild.Ropes(Own.Climbs.Where(c => c.Shift == shift && c.Variant == v), Timber, root, Part); } }
        public void Moving() => GorgeBuild.Moving(Own, Group("Moving"), Part, Info);
        /// <summary>One lamp over everything that can be used and a few over wide floors, so that nobody stands in the dark.</summary>
        public void Lamps(Color? near = null, Color? wide = null)
        {
            var warm = near ?? new Color(1f, .66f, .34f); var cold = wide ?? new Color(.62f, .74f, .92f); foreach (var s in Own.Spots) if (s.Kind != "find" && s.Kind != "shade") Lamp(GorgeRock.V(s.At) + Vector3.up * 2.3f, 8f, 3f, warm);
            foreach (var d in Own.Decks) if (d.Shift == null && d.Slope == 0f && d.HalfX > 6f && d.HalfZ > 6f) for (var x = -d.HalfX + 8f; x < d.HalfX; x += 16f) for (var z = -d.HalfZ + 8f; z < d.HalfZ; z += 16f) { var w = d.World(x, z); if (d.Holds(w.x, w.z, out var h)) Lamp(new Vector3(w.x, h + 6.5f, w.z), 17f, 5f, cold); }
        }

        internal void Finish() { var v = (GorgeLevelView)Root.gameObject.AddComponent(By.View); v.Level = By.Id; v.Parts = _parts.ToArray(); v.Templates = _forms.ToArray(); v.Lamps = _lamps.ToArray(); if (By.Mood is { } m) { v.Lit = true; v.Mood = m; } }
    }

    public static partial class GorgeBuild
    {
        /// <summary>Only one level, after a change to it alone: gorge.ps1 -Method MakeLevel -Level its id.</summary>
        public static void MakeLevel()
        {
            var id = RimBuild.Arg("-gorgeLevel"); var by = GorgeLevelBuild.All.Find(b => b.Id == id) ?? throw new Exception("No class draws the level " + id + ". There are: " + string.Join(", ", GorgeLevelBuild.All.Select(b => b.Id))); Directory.CreateDirectory(Made); AssetDatabase.Refresh(); Level(by); if (RimBuild.Arg("-gorgeShots") != null) Shots();
        }

        private static void Level(GorgeLevelBuild by)
        {
            var scene = Start("Levels/" + by.Id, by.Path); var set = new GorgeSet(by, Info()); by.Build(set); set.Finish(); EditorUtility.SetDirty(_store); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene, by.Path); Debug.Log($"[Gorge] level {by.Id}, {_tris / 1000} thousand triangles in {_pieces} pieces");
        }
    }
}
