# Own sounds

Made from our own VST3 instruments through Pedalboard (a tool only, never shipped). `Art/Sound/.venv` is local and ignored:
`python -m venv Art/Sound/.venv; Art/Sound/.venv/Scripts/pip install pedalboard numpy scipy soundfile mido` (Python 3.13).

- `sound.py`: render and write helpers. Every file written gets an entry in `provenance.json` (instrument, note, knobs, seed), so it can be remade.
- `footsteps.py`: `Client/Assets/Gorge/Sound/Resources/GorgeSound/Footsteps/<material>/<kind>_<speed>_<n>.wav`.
  Materials are the list in `Docs/Design/gorge/controls.md` step 7 (dirt, grass, moss, stone, wetstone, plank, hollowplank, grate, cardboard, paintedcloth, wetcloth, bark, root, sap, salt, tile, scree).
  Kinds follow the `foot` event: `land` and `push` (walk and run, 4 variants), `skid` and `drop` (4 variants). `wet` should raise the wet set and lower the highs at play time.
- `things.py`: the clips `RimSound.cs` asks for, doors, ropes, work, abilities, enemies, menus.
- `demo.py`, `demo_things.py`: listening files under `Art/Sound/demo/` (ignored).
- `mood.py`: the dark, surreal finish every file gets on its way out (`sound.finish`). Change `CHAINS` there and render again. `demo_mood.py` plays before and after.
- Only instruments that synthesize from scratch are used. No sample libraries (Kontakt, Nexus, Omnisphere) until their terms are read.
