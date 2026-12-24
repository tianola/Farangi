# HUD for the sample

![Phone, first person on the farm](images/hud-phone-farm.jpg)
![Phone, first person in a chase](images/hud-phone-car.jpg)
![PC, chase, close camera](images/hud-pc-chase.jpg)

Mock-ups from `tools/hud.html` over the target pictures of 03. The HUD is drawn by us, the picture behind it is generated. Icons and font are stand-ins.

Dark, slightly see-through plates, white text, one yellow for "yours" (action, money, route) and one red for danger. No frames, no paper, no decoration. In first person less is shown: what the dashboard, the mirror or the hands already say is not repeated.

## Rules

1. **Show what matters now.** On foot: goal, clock, action. Driving: map, money, and speed in the two outer cameras only. Chased: the alarm replaces the goal. Needs appear only below 40.
2. **One main button.** It names what it will do: Harvest, Load, Talk, Pay. If nothing is in reach it is not drawn.
3. **Words with every icon** until the player has used it five times, then a setting may hide them.
4. **Never colour alone.** The alarm has a text, stars have a number, the arrest ring has a text.
5. **One small dot** in the middle in first person, nothing else there.
6. **Controls of the device in hand only.** The last input decides: touch, keyboard and mouse, or gamepad. Prompts change with it within one frame.

## Sizes

Real sizes come from `Screen.dpi`, not from the 1280 × 720 canvas, which is why today's buttons shrink to about 3 mm on a phone. If a device reports no dpi, 160 per 48-point unit is assumed.

| | Phone | In mm on a 6.1" phone |
| --- | --- | --- |
| Main button | 82 pt | 13.6 |
| Throttle | 84 × 112 pt | 13.9 × 18.6 |
| Brake | 66 × 78 pt | 11 × 13 |
| Side buttons | 56 pt | 9.3 |
| Phone and camera buttons | 48 pt | 8 |
| Gap between buttons | at least 8 pt | 1.3 |
| Smallest text | 13 pt | 2.2 line height |

1 pt is about 0.166 mm on that phone. Everything keeps 52 pt from the short edges and respects the safe area. A size setting offers 85, 100, 115 and 130%. On tablets the controls keep their size in mm and stay in the corners.

## On foot

| | Touch | Keyboard and mouse | Gamepad |
| --- | --- | --- | --- |
| Move | Stick appears under the left thumb | WASD | Left stick |
| Look | Drag on the right half | Mouse | Right stick |
| Main action | Main button | E or left click | A / cross |
| Second action (door, talk) | Upper button | F | X / square |
| Eat, heal | Lower button, heal replaces it when hurt | Q | D-pad down |
| Tool | Middle button, hold for the wheel | 1 to 8, wheel | Shoulders |
| Phone (jobs, map, bank, messages) | Top right | Tab | Menu |
| Map | In the phone | M | View |
| Camera: first person, close, far | Camera button, top right | V, or mouse wheel with Alt | Press the right stick |

## Driving

| | Touch | Keyboard | Gamepad |
| --- | --- | --- | --- |
| Steer | Sideways stick on the left, or two arrows by setting | A, D | Left stick |
| Throttle | Large pedal | W | Right trigger |
| Brake, reverse | Smaller pedal | S | Left trigger |
| Handbrake | Round button above the brake | Space | A / cross |
| Look back | Double tap on the right half, hold | C | Press the left stick |
| Camera | Camera button, top right | V | Press the right stick |
| Get out | Replaces the throttle when standing still for 1 s | F | Y / triangle |

An "automatic throttle" setting leaves one thumb for steering and one for the brake. Keyboard steering ramps up over 0.25 s so a tap is a small correction.

## States that must exist

| | What is shown |
| --- | --- |
| Watched by a patrol car | Red bar: "Σε βλέπει περιπολικό" / "A patrol car sees you" |
| Where that car is | Red mark at the edge of the screen on its side |
| Out of sight | Same bar in the dark plate colour, counting down: "Σε ψάχνουν: 12" / "Searching: 12" |
| Hidden | "Μείνε ακίνητος" / "Stay still", bar runs twice as fast |
| Being arrested | Ring around the main button and "Κουνήσου!" / "Move!" |
| Got away | One line for 3 s, a short sound, money total |
| Instalment | Meter with paid and missing, and the hour |
| Connection lost | Existing overlay; the car brakes by itself |
| Nothing in reach, no job, no cash | No button; the phone says where to find work |
| Pay-in refused, purchase refused | The reason and the missing amount, next to the button |
| Lock-up shut during a chase | "Πρώτα ξέφυγε" / "Lose them first" |
| Race running | Time, next checkpoint, medal still possible |
| Place found | Its name for 3 s, a short sound, the map opens on the next press |
| Motorcycle part found | "2 από 5" / "2 of 5" with the outline of the motorcycle |
| Timed work | Moving marker and band around the main button |
| Car stuck | "Πίσω στον δρόμο" / "Back to the road" replaces the handbrake |

The minimap turns with the car, shows streets, own arrow, target, patrol cars that can currently be seen, and hiding places within 80 m during a chase.

## Phone screens for the sample

Jobs (offer, pay, time, accept), map (pins, own position), bank (account, instalment, extension) and messages (Nella, Rook, bank). Each is one list with one button. They open over the lower two thirds on a phone and at the side on a PC, the world keeps running, and Escape, B or a tap outside closes them. While driving only the map opens.

## Settings in the sample

HUD size, left-handed layout, automatic throttle, steering type, camera sensitivity, field of view, shake, sound and music, graphics (low, medium, high), language, and the comfort settings of 03.
