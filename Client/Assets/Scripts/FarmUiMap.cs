using System;
using System.Collections.Generic;
using StorybookFarm.Client.World;
using StorybookFarm.Protocol;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace StorybookFarm.Client
{
    // The valley map card: regions, glyphs, routes and the player's own marker.
    public sealed partial class FarmUi
    {
        public void SetPlayerPosition(Vector2 position)
        {
            playerPosition = position;
            if (mapPlayerMarker != null && mapSurface != null)
                mapPlayerMarker.anchoredPosition = MapPoint(position);
        }

        public void SetWorldSeed(int seed)
        {
            if (mapSeed == seed) return;
            mapSeed = seed;
            if (mapSurface == null || mapArt == null) return;
            UnityEngine.Object.Destroy(mapArt.gameObject);
            mapArt = null;
            BuildMapArt();
        }

        public void ToggleMap(bool? open = null)
        {
            if (mapPanel == null) return;
            bool show = open ?? !mapPanel.activeSelf;
            if (show)
            {
                craftPanel?.SetActive(false); shopPanel?.SetActive(false); bagPanel?.SetActive(false);
                npcPanel?.SetActive(false); containerPanel?.SetActive(false); tradePanel?.SetActive(false);
                mapPlayerMarker.anchoredPosition = MapPoint(playerPosition);
            }
            mapPanel.SetActive(show);
        }

        private void WorldMap(Transform parent)
        {
            mapPanel = Stretch("Valley map overlay", parent).gameObject;
            var dim = mapPanel.AddComponent<Image>(); dim.color = new Color(.12f, .16f, .14f, .78f);
            var card = Pill("Valley map card", mapPanel.transform, new Vector2(.5f, .5f),
                new Vector2(960, 590), Vector2.zero, new Color(.94f, .89f, .75f, 1f));
            Text(card, "THE VALLEY", 30, Ink, new Vector2(-120, 260));
            Text(card, "Places to wander · roads to follow", 15, new Color(.35f, .31f, .24f), new Vector2(-120, 230));

            var surface = Pill("Illustrated map", card.transform, new Vector2(.5f, .5f),
                new Vector2(540, 430), new Vector2(-190, -8), new Color(.90f, .86f, .70f, 1f));
            surface.GetComponent<Image>().sprite = page;
            mapSurface = (RectTransform)surface.transform;
            // A paper-colored inset gives the map a clear readable boundary over the landscape green.

            BuildMapArt();
            var locations = BiomeCatalog.All;
            Text(card, "N  ↑", 16, new Color(.35f, .31f, .24f), new Vector2(40, 186));
            var legend = Pill("Region key", card.transform, new Vector2(.5f, .5f),
                new Vector2(245, 430), new Vector2(320, -8), new Color(.87f, .80f, .64f, 1f));
            Text(legend, "PLACES", 18, Ink, new Vector2(0, 190));
            for (int i = 0; i < locations.Length; i++)
            {
                var row = Pill("Map key " + locations[i].Name, legend.transform, new Vector2(.5f, .5f),
                    new Vector2(220, 30), new Vector2(0, 150 - i * 31), new Color(.97f, .93f, .82f, 1f));
                MapGlyph(row.transform, locations[i]);
                var label = Caption(row, (i + 1) + "  " + locations[i].Name, 14, Ink, TextAnchor.MiddleLeft, 46, 8);
            }
                        Button("Close map  M", card.transform, new Vector2(.5f, .5f), new Vector2(130, 42),
                new Vector2(385, -260), Terracotta, 16, out _, out _).onClick.AddListener(() => ToggleMap(false));
            mapPanel.SetActive(false);
        }

        private void BuildMapArt()
        {
            if (mapArt != null) UnityEngine.Object.Destroy(mapArt.gameObject);
            var artRect = new GameObject("Seeded map artwork").AddComponent<RectTransform>();
            mapArt = artRect;
            mapArt.SetParent(mapSurface, false);
            artRect.anchorMin = Vector2.zero; artRect.anchorMax = Vector2.one;
            artRect.offsetMin = artRect.offsetMax = Vector2.zero;
            var locations = BiomeCatalog.All;
            var positions = new Vector2[locations.Length];
            for (int i = 0; i < locations.Length; i++)
            {
                var id = locations[i].Id;
                positions[i] = id switch
                {
                    BiomeId.Homestead => Vector2.zero,
                    BiomeId.Village => WorldGen.VillageCenter,
                    _ => WorldGen.Site(mapSeed, id).Center
                };
            }
            for (int i = 0; i < locations.Length; i++) MapRegion(mapArt, locations[i], positions[i]);
            Route(mapArt, positions[0], positions[1]);
            for (int i = 2; i < positions.Length; i++) Route(mapArt, positions[1], positions[i]);
            for (int i = 0; i < locations.Length; i++) MapMarker(mapArt, positions[i], i + 1, locations[i].Accent);
            var you = Pill("You are here", mapArt, new Vector2(.5f, .5f), new Vector2(20, 20),
                MapPoint(playerPosition), Terracotta);
            you.GetComponent<Image>().sprite = circle;
            mapPlayerMarker = (RectTransform)you.transform;
        }
        private Vector2 MapPoint(Vector2 world)
        {
            if (mapSurface == null) return Vector2.zero;
            float halfWidth = mapSurface.sizeDelta.x * .5f - 28f;
            float halfHeight = mapSurface.sizeDelta.y * .5f - 28f;
            float scale = Mathf.Min(halfWidth, halfHeight) / WorldGen.WorldHalf;
            return world * scale;
        }

        private void MapRegion(Transform parent, BiomeInfo info, Vector2 worldCenter)
        {
            float radius = info.Id switch
            {
                BiomeId.Homestead => 14f,
                BiomeId.Village => 12f,
                _ => WorldGen.Site(mapSeed, info.Id).Radius
            };
            var center = MapPoint(worldCenter);
            float size = radius * 2f * Mathf.Min(mapSurface.sizeDelta.x * .5f - 28f,
                mapSurface.sizeDelta.y * .5f - 28f) / WorldGen.WorldHalf;
            var tint = Color.Lerp(info.Ground, info.Accent, .32f);
            tint.a = .32f;
            var outer = Pill("Painted region edge " + info.Name, parent, new Vector2(.5f, .5f),
                new Vector2(size + 14f, size + 9f), center, new Color(.43f, .38f, .28f, .23f));
            outer.transform.localRotation = Quaternion.Euler(0, 0, MapRegionAngle(info.Id));
            outer.GetComponent<Image>().raycastTarget = false;

            var wash = Pill("Painted region " + info.Name, parent, new Vector2(.5f, .5f),
                new Vector2(size, size * .82f), center, tint);
            wash.transform.localRotation = Quaternion.Euler(0, 0, MapRegionAngle(info.Id));
            wash.GetComponent<Image>().raycastTarget = false;

            // A few offset dabs make each wash organic without changing the region's map position.
            float dab = size * .38f;
            var offsets = info.Id switch
            {
                BiomeId.Coast => new[] { new Vector2(-dab, .12f * size), new Vector2(.34f * size, -.18f * size) },
                BiomeId.Highlands => new[] { new Vector2(-.3f * size, -.12f * size), new Vector2(.3f * size, .12f * size) },
                BiomeId.Grotto => new[] { new Vector2(-.28f * size, .08f * size), new Vector2(.24f * size, -.1f * size) },
                _ => new[] { new Vector2(-dab, -.12f * size), new Vector2(.28f * size, .17f * size) }
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                var dabImage = Pill("Painted contour dab " + info.Name, parent, new Vector2(.5f, .5f),
                    new Vector2(size * (i == 0 ? .44f : .34f), size * .28f), center + offsets[i], tint);
                dabImage.GetComponent<Image>().raycastTarget = false;
            }
        }

        private static float MapRegionAngle(BiomeId id) => id switch
        {
            BiomeId.Meadow => -16f,
            BiomeId.Wood => 24f,
            BiomeId.Grotto => -28f,
            BiomeId.Coast => 12f,
            BiomeId.Highlands => -12f,
            BiomeId.Ruins => 32f,
            _ => 0f
        };

        private void MapGlyph(Transform parent, BiomeInfo info)
        {
            var root = new GameObject("Landmark " + info.Name).AddComponent<RectTransform>();
            root.SetParent(parent, false); root.anchorMin = root.anchorMax = new Vector2(0f, .5f);
            root.sizeDelta = new Vector2(36, 34); root.anchoredPosition = new Vector2(22, 0);
            var dark = new Color(.27f, .24f, .18f, 1f);
            switch (info.Id)
            {
                case BiomeId.Homestead:
                case BiomeId.Village:
                    GlyphPart(root, new Vector2(17, -4), new Vector2(20, 12), info.Accent);
                    GlyphPart(root, new Vector2(11, 3), new Vector2(13, 4), dark, -34f);
                    GlyphPart(root, new Vector2(23, 3), new Vector2(13, 4), dark, 34f);
                    GlyphPart(root, new Vector2(17, -7), new Vector2(4, 6), dark);
                    break;
                case BiomeId.Meadow:
                    for (int i = 0; i < 5; i++)
                    {
                        float angle = i * 72f * Mathf.Deg2Rad;
                        GlyphDot(root, new Vector2(18 + Mathf.Cos(angle) * 7f, Mathf.Sin(angle) * 7f),
                            7, info.Accent);
                    }
                    GlyphDot(root, new Vector2(18, 0), 6, dark);
                    break;
                case BiomeId.Wood:
                    GlyphPart(root, new Vector2(18, -10), new Vector2(5, 9), dark);
                    GlyphPart(root, new Vector2(18, -2), new Vector2(9, 9), info.Accent, 45f);
                    GlyphPart(root, new Vector2(18, 5), new Vector2(8, 8), info.Accent, 45f);
                    GlyphPart(root, new Vector2(18, 11), new Vector2(6, 6), info.Accent, 45f);
                    break;
                case BiomeId.Grotto:
                    GlyphPart(root, new Vector2(18, 0), new Vector2(12, 18), info.Accent, 45f);
                    GlyphPart(root, new Vector2(18, 0), new Vector2(4, 14), Color.white, 45f);
                    break;
                case BiomeId.Coast:
                    GlyphPart(root, new Vector2(18, -8), new Vector2(23, 3), info.Accent, -8f);
                    GlyphPart(root, new Vector2(18, -1), new Vector2(18, 3), info.Accent, 8f);
                    GlyphPart(root, new Vector2(18, 6), new Vector2(23, 3), info.Accent, -8f);
                    break;
                case BiomeId.Highlands:
                    GlyphPart(root, new Vector2(13, -1), new Vector2(13, 17), info.Accent, 45f);
                    GlyphPart(root, new Vector2(23, -2), new Vector2(10, 13), dark, 45f);
                    GlyphPart(root, new Vector2(13, -5), new Vector2(7, 3), Color.white);
                    break;
                case BiomeId.Ruins:
                    GlyphPart(root, new Vector2(18, 9), new Vector2(25, 4), dark);
                    GlyphPart(root, new Vector2(18, -10), new Vector2(25, 4), dark);
                    for (int i = 0; i < 3; i++) GlyphPart(root, new Vector2(9 + i * 9, 0), new Vector2(4, 18), info.Accent);
                    break;
                case BiomeId.Pinewood:
                    for (int i = 0; i < 2; i++)
                    {
                        float x = 12 + i * 13;
                        GlyphPart(root, new Vector2(x, -9), new Vector2(4, 8), dark);
                        GlyphPart(root, new Vector2(x, -3), new Vector2(12, 5), info.Accent);
                        GlyphPart(root, new Vector2(x, 2), new Vector2(8, 5), info.Accent);
                        GlyphPart(root, new Vector2(x, 7), new Vector2(4, 5), info.Accent);
                    }
                    break;
                case BiomeId.Marsh:
                    GlyphDot(root, new Vector2(12, -3), 14, info.Accent);
                    GlyphDot(root, new Vector2(25, 3), 11, info.Accent);
                    GlyphDot(root, new Vector2(12, -2), 5, Color.white);
                    break;
                case BiomeId.Badlands:
                    GlyphPart(root, new Vector2(18, -8), new Vector2(26, 5), dark);
                    GlyphPart(root, new Vector2(16, -2), new Vector2(18, 7), info.Accent);
                    GlyphPart(root, new Vector2(15, 5), new Vector2(13, 6), info.Accent);
                    break;
            }
        }

        private void GlyphPart(Transform parent, Vector2 position, Vector2 size, Color color, float rotation = 0)
        {
            var part = Pill("Landmark shape", parent, new Vector2(0f, .5f), size, position, color);
            part.GetComponent<Image>().raycastTarget = false;
            part.transform.localRotation = Quaternion.Euler(0, 0, rotation);
        }

        private void GlyphDot(Transform parent, Vector2 position, float size, Color color)
        {
            var dot = Pill("Landmark petal", parent, new Vector2(0f, .5f), new Vector2(size, size), position, color);
            dot.GetComponent<Image>().sprite = circle;
            dot.GetComponent<Image>().raycastTarget = false;
        }

        private void MapMarker(Transform parent, Vector2 world, int number, Color color)
        {
            var marker = Pill("Map marker " + number, parent, new Vector2(.5f, .5f),
                new Vector2(28, 28), MapPoint(world), color);
            marker.GetComponent<Image>().sprite = circle;
            var numberText = Text(marker, number.ToString(), 14, Color.white);
            ((RectTransform)numberText.transform).sizeDelta = new Vector2(24, 22);
        }

        private void Route(Transform parent, Vector2 from, Vector2 to)
        {
            var a = MapPoint(from); var b = MapPoint(to); var delta = b - a;
            var route = Pill("Winding trail", parent, new Vector2(.5f, .5f),
                new Vector2(delta.magnitude, 5), (a + b) * .5f, new Color(.62f, .48f, .32f, .75f));
            route.transform.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.right, delta));
        }
    }
}
