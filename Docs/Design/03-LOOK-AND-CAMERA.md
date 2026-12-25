# Look and camera

The first two looks, a warm painted block-out and a comic, were shown to the owner on 2026-12-24 and rejected. This is the new start. Of three new directions the owner chose **1, realistic**, the same day. The other two stay here as a record.

**The pictures are targets, made with an image generator.** They are not screenshots, and nothing in the game looks like this yet. They say where we want to arrive.

## The three directions

![Realistic](images/targets/sheet-1-real.jpg)
![Living painting](images/targets/sheet-2-paint.jpg)
![Cartoon](images/targets/sheet-3-cartoon.jpg)

| | 1. Realistic (chosen) | 2. Living painting | 3. Cartoon |
| --- | --- | --- | --- |
| Says | "This could be a real place, and I live in it" | "A story somebody is telling" | "Fun, light, for everyone" |
| Fits the wish for a GTA kind of game | Best | Well at night | Least, reads as a game for children |
| In first person | Best: hands, dashboard, wet street | Good, brush strokes may swim when the head turns | Works, feels like a toy |
| Models | Most detail, most expensive to get wrong | Same models, simpler textures | Simplest, free packs exist |
| Phones | Needs its own lighter version | Middle, the full-screen brush pass costs | Easiest |
| Main risk | One weak model breaks the whole picture | Our own shader work, nothing to buy | Close to what was rejected |

**Why 1.** It is what the owner described, it carries first person best, and shops sell matching sets. Direction 2 can still be reached from it, because it uses the same models with other textures and one more pass. Direction 3 cannot.

## Six other worlds, waiting for the owner

On 2026-12-24 the owner asked for a different design, "not just colours and grading". These change buildings, shapes, vehicles and people. They are quick 3D scenes made in Blender (`Art/Worlds/`), not screenshots of the game.

![Six worlds](images/worlds/0-ola-mazi.jpg)

| World | What the player does there | Reuse of the realistic corner |
| --- | --- | --- |
| 1. Vertical city | Cable cars, cranes, farm terraces on a cliff | Houses and pickup; the map is new work |
| 2. Nature took the town (recommended) | Clears streets, opens houses, plants inside the town | Nearly everything |
| 3. The future of 1970 | Monorail, capsule homes, a farm in a glass dome | Almost nothing |
| 4. Dark fairy tale | Night, mystery, long thin people | Textures only |
| 5. Handmade miniature | Everything looks made by hand; lightest on phones | Nothing, but the shapes are simple |
| 6. Desert town | Scrap, built vehicles, an oasis to keep alive | Pickup and props |

**Recommended: 2, with the cliff of 1 at the edge of the map.** It keeps the chosen realism and gives the farm a purpose. Its cost is foliage, which phones need thinned.

## The coffee house on the ledge, waiting for the owner

On 2026-12-24 the owner played a rough day in the grey town and rejected how it looked: ugly, boring, far too simple, no detail. The world must be full, rich and detailed, with an interesting and living art style. They then asked for one very small, real piece of it first, to see whether they like it.

![From the counter](images/ledge/1-counter.jpg)
![The terrace](images/ledge/2-terrace.jpg)
![The town](images/ledge/3-town.jpg)

The first and third are from the running program, the second from the same scene in the Unity editor. None is a sketch.

**The art style is still open.** Later the same day, before seeing this piece, the owner said the graphics so far do not please them much and asked whether the style can change once the game code exists. Game code must therefore not depend on this look. This piece is one candidate.

**Direction given by the owner, 2026-12-24:** like Kena: Bridge of Spirits and Made in Abyss, "but darker and a weird vibe", like the game on their site, with as much detail as we can reach. Rich overgrowth and warm windows near the top; the same shapes bend and lose colour further down. The site's flat, pencil-drawn people with big eyes stand inside the full 3D world and only look. The red telephone never loses its colour. World, characters and names stay original.

![Target for the upper layers, made with an image generator](images/target/1-xeilos.jpg)

![Target for the deep layers, made with an image generator](images/target/2-vathia.jpg)

These two are generated sketches of the goal, not pictures from the game.

## The corner at the rim, waiting for the owner

On 2026-12-25 the owner said yes to building one small corner in this direction. It can be walked. These pictures are from the running program, on the owner's PC.

![The rim](images/rim/1-xeilos.jpg)
![Looking down](images/rim/2-vathos.jpg)
![The telephone](images/rim/3-tilefono.jpg)
![A paper person](images/rim/4-xartinos.jpg)
![The raised lamp](images/rim/5-lampa.jpg)


Known flaw: when the lantern is raised one can see through part of the coat sleeve.

- The place is a coffee house of about 4 by 3 metres and its terrace, on a ledge of the cliff, at dusk, with 716 houses across and below.
- Objects are scanned real ones (Poly Haven, CC0). Houses, cliffs, bridges, lift, coffee pot and people are made by the scripts in `Art/Ledge/`.
- The town stays grey, as the owner liked. Warm light, wood, copper and one red telephone give the near things their colour.
- Light that bounces is calculated beforehand; the lamp, the stove, the coals and the lantern are live.
- What there is to do: light the stove, make Greek coffee over embers, send it across on a rope, read the notes, answer the telephone, and a short strange story.
- First person only, Windows only. Phones need fewer triangles, smaller textures and touch controls; none of that is measured.

## The grey town in the gorge (its houses stay, its plain shapes were rejected)

On 2026-12-24 the owner looked at the mix below and kept two things: the town that hangs on two huge cliffs with houses on top of each other, and the grey, fake look of its last picture, which they liked most. They rejected the colours and the rest of the art of the other two pictures. These are 3D sketches (`Art/Worlds/mix_grey.py`), not screenshots of the game.

![Bridge](images/worlds/8-gkri-1-gefyra.jpg)
![Street](images/worlds/8-gkri-2-dromos.jpg)
![Farm](images/worlds/8-gkri-3-farma.jpg)

- Everything is grey. Only the telephone has a colour; lanterns and the light behind doors are slightly warm.
- The world is a stage set: some houses are only a front, held up by timber or hanging from ropes; the moon is a disc on wires; fluorescent tubes hang where the sky should be.
- The farm is a planked field hung between the cliffs, lit by tubes.
- Cardboard people, lone doors and copies of yourself stay as in the mix.

## The mix of 1, 3 and 4 (superseded by the grey town)

The owner then asked for 1, 3 and 4 together, with a few notes from the game on their own site ("something is wrong here"). These are 3D sketches from `Art/Worlds/mix.py`, not screenshots of the game.

![Street](images/worlds/7-mix-1-dromos.jpg)
![Farm](images/worlds/7-mix-2-farma.jpg)
![The deep of the town](images/worlds/7-mix-3-vythos.jpg)

| From | What stays |
| --- | --- |
| 1. Vertical city | Two rock walls, houses on struts, rope bridges, cable cars |
| 3. The future of 1970 | Moulded pod houses, round windows, orange cabins, wedge pickup, glass dome |
| 4. Dark fairy tale | Pointed crooked roofs, bent lamps, long thin people, moon |
| The site game | Seven cardboard people who only look, an off-hook telephone, doors that stand alone, a copy of yourself ahead, the owner's drawing on posters, and less colour the deeper you go |

Proposed rule: the farm on top is warm and safe, the street is dark blue, the bottom has no colour except the telephone. The strange things never attack and never jump out.

Cost: none of the realistic corner's houses are reused, only its textures, vegetables and props. If the owner picks this world, "Common to all three" below and the direction 1 table need rewriting.

## Common to all three

- A small Mediterranean harbour town and its valley: stone farmhouse, terracotta roofs, sun-bleached plaster, olive trees, cypresses, an old green pickup, the sea at the end of the street.
- Adults of about 1.75 m with normal clothes and a head about one seventh of the height. The chibi farmer, Knight and Mage do not appear in the sample's story.
- Farm and city use one set of materials and one light.
- Important things carry colour or light, everything else stays quiet. Doors that open are lit, doors that do not open have no handle and no light.
- Four lights to build and photograph: morning haze, white noon, sunset, wet night with street lamps.

## What direction 1 needs in Unity

| | PC | Phone |
| --- | --- | --- |
| Rendering | URP Forward+, GPU Resident Drawer, which needs compute shaders and does not run on OpenGL ES ([Unity](https://docs.unity3d.com/6000.3/Documentation/Manual/urp/gpu-resident-drawer.html)) | Vulkan and Metal first; on OpenGL ES the same scene with merged meshes |
| Light | One sun, shadows to 60 m, ambient occlusion, light probes | One sun, shadows to 35 m, probes, no ambient occlusion |
| Textures | 2K for near things, one shared sheet per material | 1K, half for far things |
| Wet street | Reflection probes and a smooth material | Same probe at low size |
| People | up to 14 walkers | 6 |

These are starting values, not measurements.

**One corner before the whole town.** Task 7 starts with a single street corner, the farmhouse front, the pickup with its dashboard and one pair of hands, in all four lights, on the PC and on a phone. The owner looks at that beside the target picture. Only if it holds up are more models bought or made. If it does not, we change direction having lost one corner, not a town.

### Where the models can come from

Checked on the publishers' pages on 2026-12-24. Nothing has been bought or downloaded. Each purchase or download is a step of its own that needs the owner's yes, with the licence stored beside the models as the project already does.

| Need | Candidate | What its page says | Still open |
| --- | --- | --- | --- |
| Streets | [Italian Street, Modular City](https://assetstore.unity.com/packages/3d/environments/italian-street-modular-city-259280) | EUR 27.59 without tax, URP only, 643 MB | Triangles, LODs and phones are not stated |
| Streets, other choice | [Modular European Town](https://assetstore.unity.com/packages/3d/environments/urban/modular-european-town-283720) | EUR 46 without tax, URP and Built-in, 608 MB | Same; only a tag says "mobile optimized" |
| Alleys | [Realistic Italian Alleyway](https://assetstore.unity.com/packages/3d/environments/realistic-italian-alleyway-erbeilo3d-254551) | EUR 92 without tax, all pipelines, 5.3 GB | Too large for phones as it is |
| Ground, walls, rock, sky | [Poly Haven](https://polyhaven.com/license), [ambientCG](https://docs.ambientcg.com/license/) | CC0, commercial use allowed | Which ones |
| People, and the hands for first person | [MakeHuman](https://static.makehumancommunity.org/about/license.html) core assets | CC0 | Clothes, face quality, triangle count. The arms are cut from the same body, so skin and sleeves match |
| Movement | Quaternius Universal Animation Library 1 and 2, free tiers | CC0 | Retargeting to the realistic body, hand poses for the wheel and tools |
| Pickup and police car with a dashboard | none found that fits | One search. [1980s Cars Pack](https://assetstore.unity.com/packages/3d/vehicles/land/1980s-cars-pack-182743) has a pickup with an interior texture, URP not stated. [90s American Pickup](https://assetstore.unity.com/packages/3d/vehicles/90s-american-pickup-truck-424284) is listed as not working with URP | The biggest gap. May have to be modelled for us |
| Font | Commissioner | OFL, Greek included | Reading test at 14 pt on a phone |
| Sound | Single files from Freesound marked CC0 | CC0 per file | Needs the owner's login to download |

Not found free: police uniform, courier outfit, a hands-up pose and getting into a car. For direction 3 the free low-poly packs of the first draft (Quaternius, RGS_Dev) still fit.

## Camera

![First person, farm and car](images/targets/sheet-4-first-person.jpg)

`FarmGame.FollowCamera` looks from 8.4 m above and 11.6 m behind, always north. It is replaced by three cameras. The player changes between them at any time with one button, on foot and in the car, and the game remembers the choice for each of the two separately.

| On foot | First person | Close | Far |
| --- | --- | --- | --- |
| Where | Eyes, 1.62 m high | 2.2 m behind, 0.55 m to the right, 1.75 m high | 5.0 m behind, 0.7 m to the right, 2.75 m high |
| Looks | Freely, 75° up and down | Freely, 60° up and down | 12° down, freely |
| Vertical field of view | 60° | 52° | 50° |
| Good for | Being there, farm work, searching | Walking the town, the default for new players on touch | Seeing the whole field, playing with friends |

| In the car | First person | Close | Far |
| --- | --- | --- | --- |
| Where | Driver's eyes | 4.8 m behind the car, 2.0 m high | 7.4 m behind, 9 m at top speed, 3.1 m high |
| Vertical field of view | 58°, 62° at top speed | 58°, 64° at top speed | 58°, 64° at top speed |
| Looks | Freely, 110° to each side, returns after 1 s | Behind the car with 0.25 s of delay | Same |
| Behind | Mirror, and a look-back button | Look-back button | Look-back button |

**The first minute.** The player wakes up in first person, in bed, letter on the table. When they stand outside the door, the three cameras are shown once, live, one press each, and the game goes on in the one they stop at. Nobody has to find this in a menu.

### First person, so that it works and does not only exist

- **Hands do the work.** Harvest, water, hoe, carry a crate, eat, use the phone, open a door, turn a key, steer. Each has its own arm movement. Without that, first person is a floating camera, and it does not ship.
- **Own body:** head and hair are hidden for the player, the shadow keeps the whole body, other players see everything. Hands are drawn so that they never go through a wall.
- **Aim:** a small dot. What it points at within 2.5 m gets the main button; if it points at nothing, the nearest thing in front counts, so touch players need no precision. The chosen bed gets a thin outline and its name.
- **Doors, tight rooms:** the near plane is 0.05 m and the body circle keeps the eyes 0.35 m from any wall.
- **In the car:** the wheel turns with the steering, both hands on it, speed on the dashboard, crates visible in the mirror. The bonnet shows where the car ends.
- **Mirror:** a second small picture. PC: 512 × 128, every second frame. Phone: 256 × 64, every fourth frame, only road, buildings and cars. On the low setting it becomes a plain dark mirror and the edge marker below takes over.
- **Chase:** a red mark at the edge of the screen shows the direction of a patrol car that sees you, in all three cameras, with the same text as before.
- **Being arrested, falling, sleeping:** the camera stays in the head and tips gently. It never flies outside by itself.

### Rules for all three

- **Movement:** the stick is relative to the camera. The client turns it into today's x and z before sending. The direction a player looks (`yaw`) is added to the move message, so friends see where they look; it has no effect on the rules.
- **Turning:** mouse, right stick, or a drag on the right half of the screen. On touch and gamepad the two outer cameras swing behind the player after 1.2 s of walking without a drag. First person never turns by itself.
- **Farm work in the far camera** rises to 4.2 m and looks 28° down within 4 m of a bed when standing, so rows can be read.
- **Walls:** a ball of 0.3 m travels from the head to the camera through the shared collision shapes and the ground. On a hit the camera moves in at once and returns over 0.4 s. Below 0.8 m the body fades out. This also replaces the open Highlands camera problem.
- **Changing** takes 0.25 s and never leaves the camera inside a wall. It works during a chase, a race and while carrying.
- **Blur:** no depth or motion blur in play. A hit is shown by a push of 0.1 m, never by blur.
- **Comfort:** field of view 45° to 80°, sensitivity per camera, inverted axis, head movement (off by default), shake off, horizon stays level in the car (on by default).
- **Phones:** all three exist there too. The two close cameras draw less of the far world and more of the near, so their cost is measured separately.

**Checked by:** the existing `-cameraProbe` run in each of the three, on foot along a wall, through a door, up the mountain, and with a car on the district loop. It must report no spikes and no picture from inside a wall. Then five people switch cameras without being told how.
