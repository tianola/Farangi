# Sound: handoff (piece 3)

Branch `sound/own-sounds` of the private `tianola/Farangi`. Update this file with every finished step, in the same commit.

## Done (last commit: see `git log -1 Art/Sound`)
- `Art/Sound/sound.py`, `footsteps.py`, `hands.py`, `levels.py`, `demo.py`, `README.md`, `provenance.json`.
- Footsteps: 17 materials of controls.md step 7, `land`/`push` (walk, run), `skid`, `drop`, 4 variants. `Client/Assets/Gorge/Sound/Footsteps/<material>/`.
- Hands: oar in/out, oarlock, ratchet, bucket splash and clank, rope grab and slip, loops for crank, rope strain, hull water. `Sound/Hands/`.
- Level air: 23 s seamless loop for farm, town, fronts, forest, stage, sea, bottom. `Sound/Levels/<level>_air.wav`. The sea file is loud on disk: play it very quietly.
- Freetekno: eight stems, 44100 Hz, 940800 samples, 180 bpm, 16 bars, kick at 49 Hz. Same order and length as `GorgeMusic` (Kick, Broken, Bass, Metal, Acid, Mental, Voices, Heart): `Sound/Levels/rave/0_kick.wav` ... `7_heart.wav`.
- Music: a 16-bar seamless theme for farm, bottom (the farm tune slower, third flattened, one note missing), town, fronts, forest, stage: `Sound/Music/<level>.wav`, made by `Art/Sound/music.py`. The sea has none on purpose. The stage theme is quiet on disk (rms .017), raise its volume in the game.
- Nothing has been listened to by a person yet, only measured. The user's ears decide.

## Rule for the freetekno music (one version, two sources)
The Rust/C# `GorgeMusic` makes the same eight layers from nothing. The VST stems are the authored version. The game should load a stem when its file exists and fall back to `GorgeMusic.Make(layer)` when not. Levels (`GorgeMusic.Levels`) stay the one source of truth for loudness. Do not delete either.

## Left, in order
1. Listen with the user and fix the themes. Combat and day/night variants of each theme if wanted (more or fewer layers, as the hall does).
2. Unity loader in `Client/Assets/Gorge/Sound/` (new file `GorgeSounds.cs`): reads `foot` events (controls.md step 7), picks material, kind, variant (no repeat of the last one), sets volume and pitch from `force` and `speed`; plays hand loops by load, speed and friction; air per level; stems per `GorgeMusic.Levels`. `RimSound` stays as the fallback. Waits for piece 0.
3. Sounds still missing: doors and latches, bell, telephone, well rope, cable car brake, lamp, ability sounds (hook, brush, echo, rhythm, stage lever, paper face), enemy voices and hits, UI.
4. Fix whatever the user says sounds wrong, with `provenance.json` to find the settings.

## How the tool runs
```
py -3.13 -m venv Art/Sound/.venv   (or the uv Python 3.13)
Art/Sound/.venv/Scripts/pip install pedalboard numpy scipy soundfile mido
Art/Sound/.venv/Scripts/python Art/Sound/footsteps.py [material ...]
Art/Sound/.venv/Scripts/python Art/Sound/hands.py
Art/Sound/.venv/Scripts/python Art/Sound/levels.py [farm|town|fronts|forest|stage|sea|bottom|rave]
```
Output goes straight to `Client/Assets/Gorge/Sound/` and each file gets an entry in `provenance.json`. Run big renders in the background: they take minutes.
Instruments that load and work: MembraneSynth, GenericDrum, ClangSynth, CollidingCombSynth, EnvelopedSine, IterativeSinCluster, TrapezoidSynth, Vital. They hang or fail: CubicPadSynth, LightPadSynth (hang), ChowKick (scan failure). Always test a new plug-in in its own process with a timeout.

## Do not
- Do not touch `RimSound.cs`, `S/GorgeMusic` or any shared file before piece 0 is done. Ask that thread.
- No sample libraries (Kontakt, Nexus, Omnisphere) before their terms are read. No purchases. Do not touch licences, FL Studio projects or the Downloads folder.
- Push only to `tianola/Farangi`, never to `tianola/StorybookFarm`. No pull requests. One Unity at a time.
