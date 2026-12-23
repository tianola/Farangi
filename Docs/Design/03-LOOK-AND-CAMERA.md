# Look and camera

The pictures are block-outs from `tools/render.py`: boxes on the real map, seen by the camera described below. They compare light, colour and line. They are not models.

## Common to both

- Adults of about 1.75 m with normal clothes and a head about one seventh of the height. The chibi farmer, Knight and Mage do not appear in the sample's story.
- Farm and city use one set of materials, one light and one palette each. The city is the same world on a busier street.
- Every place has one large shape that can be read as a silhouette: cottage, bridge, market hall.
- Important things carry colour, everything else stays quiet. Doors that open are lit, doors that do not open have no handle and no light.

## A. Warm paint

![Look A, farm](images/look-a-farm.png)
![Look A, city](images/look-a-city.png)

The current storybook, grown up. Broad brush texture, soft shadow edges, sun-bleached plaster, sage and terracotta, haze in the distance.

- **Says:** home, summer evening, a place worth keeping.
- **Made with:** shared palette texture, a tiling brush map in world space, a warm gradient by height, soft shadows, light bloom at dusk.
- **Good at:** the farm. Close to what exists, so nature props carry over.
- **Risk:** no free pack found is really hand-painted, so the look depends on our own shader and texture work. Night chases may turn muddy. Texture reads cost phones more.

## B. Sunset comic

![Look B, farm](images/look-b-farm.png)
![Look B, city](images/look-b-city.png)

Flat colour, dark ink lines, two steps of shadow in violet, sky in bands.

- **Says:** story, speed, trouble.
- **Made with:** a stepped light ramp, outlines from depth and normals on PC and from an extruded hull on phones, flat palette colours.
- **Good at:** the chase. Cars and people stand out at speed and on a small screen. The flat-colour packs fit as they are.
- **Risk:** outlines cost a full-screen pass, and thin lines shimmer without good smoothing. The farm may feel less cosy.

**My recommendation is to build A first and switch to B by setting**, since A keeps the approved "painted world" and both share every model. B is the safer production route, so if A does not hold up in the first phone run, B is the fallback. The owner decides in the running sample.

## Assets

Checked on the publishers' pages on 2026-12-24. Nothing has been downloaded. Each download is a step of its own, with the licence file stored beside the models as the project already does.

| Need | Proposed | Licence | Still to check |
| --- | --- | --- | --- |
| People | Quaternius Ultimate Modular Men and Women, 21 characters | CC0 | Men: rig fits Unity Humanoid |
| Movement | Quaternius Universal Animation Library 1 and 2, free tiers, 45 and 42 clips, with driving, carrying, planting, watering | CC0 | Retargeting |
| Cars | RGS_Dev Free Low Poly Vehicles, 21 vehicles with separate wheels, pickup and police cars included | CC0 | File format, wheel pivots |
| Streets | Quaternius Modular Streets | CC0 | Scale |
| Buildings | Quaternius Buildings Pack, a few from Ultimate Buildings with flattened colours | CC0 | Same scale as the people |
| Farm | Quaternius Farm Buildings, existing Kenney nature props recoloured | CC0 | |
| Font | Commissioner, or Alegreya Sans for look A | OFL, Greek included | Reading test at 14 pt on a phone |
| Sound | Single files from Freesound marked CC0 (siren, engine, tyres, crash, city) | CC0 per file | Needs the owner's login to download; siren found is low quality |

Not found free: police uniform, courier outfit, a hands-up pose and getting into a car. Uniforms come from recolouring and a cap; the two motions are authored or replaced by a sit-down clip and a door movement. Do not mix in Kenney Car Kit or KayKit city pieces, which read as toys next to these people.

## Camera

`FarmGame.FollowCamera` looks from 8.4 m above and 11.6 m behind, always north. The new one stands behind the player.

| | On foot | Farm work | Driving |
| --- | --- | --- | --- |
| Distance behind | 5.0 m, 0.7 m to the right | 6.5 m | 7.4 m, 9 m at top speed |
| Height | 2.75 m | 4.2 m | 3.1 m |
| Looks down | 12° | 28° | 9° |
| Vertical field of view | 50° | 50° | 58°, 64° at top speed |

- **Turning:** mouse, right stick, or a drag on the right half of the screen. On touch and gamepad it swings behind the player after 1.2 s of walking without a drag. When driving it follows the car with 0.25 s of delay, and looks back while the brake is held in reverse.
- **Farm work** switches on within 4 m of a bed when standing, so rows can be read. It never turns by itself, only rises.
- **Walls:** a ball of 0.3 m travels from the head to the camera through the shared collision shapes. On a hit the camera moves in at once and returns over 0.4 s. Anything still closer than 0.8 m fades out. This also replaces the open Highlands camera problem.
- **Combat blur:** no depth or motion blur in play. A hit is shown by a push of 0.1 m, never by blur.
- **Movement:** the stick is relative to the camera. The client turns it into today's x and z before sending, so walking needs no change on the wire.
- **Comfort:** settings for sensitivity, inverted axis, shake off, field of view from 45° to 70°.
- **Checked by:** the existing `-cameraProbe` run, extended with a car on the district loop and a walk along a wall. It must report no spikes.
