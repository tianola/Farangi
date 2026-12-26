# Rust: handoff

**In `farangi/main` since 2026-12-26, nothing under way.** The user allows each piece to go to `farangi/main` by itself once its checks pass.

Updated 2026-12-26. Branch `claude/project-thread-wlut10` of `tianola/Farangi` (private). Plan, decisions and measurements: [rust.md](rust.md).

## State

- Done: freetekno music in Rust (`Native/crates/gorge_core/src/music.rs`), live sound desk (`desk.rs`), C# side with a fallback (`Shared/Runtime/Native`), tests (`Tests/Native`), CI on Windows and Linux (`native.yml`, passes).
- In the game: `Client/Assets/Gorge/Desk/` (own assembly). `HallDesk` joins `GorgeLook` as a `GorgeLevelView`, makes the eight layers beside the game while the hall loads, and plays them through `SoundDesk` on the clock of the farm. `DeskVoice` is the sound thread and counts late pieces. The library is in `Shared/Runtime/Native/Plugins/x86_64/`. Checked in the built game, see "In the game" below.
- It reads recorded layers from `Resources/GorgeSound/Levels/rave/` when they are there and `DecompressOnLoad`, else it works them out.
- `HallDesk` is the only one that plays the hall. `GorgeAudio.Hall` and its eight sources are gone; its other beds still fade out inside (`1f - hall`).
- A paused game hands the views a step of 0, so `HallDesk` takes the time from the screen to notice that the clock stands still.
- CI: the test that made `ci.yml` fail at random runs alone now. Confirmed by two full CI runs, in `main` as 4f4d9b8. See below.

## In the game

`Art/Gorge/play.ps1 -Mode '-gorgeDesk 60'` after `gorge.ps1 -Method Windows`; with `FARANGI_NATIVE=0` for C#. It stands in the hall for a minute, turns the desk, pauses the game and leaves. Measured 2026-12-26 at 706a7c5 with the recorded layers, 60 s each, pieces of 1024 frames with 23.2 ms for each, on a machine where the game found no sound device (FMOD ran without output):

| | Rust | C# |
|---|---|---|
| late pieces | 0 of 2584 | 0 of 2586 |
| mean | 0.111 ms | 0.215 ms |
| worst | 0.450 ms | 2.391 ms |
| on after arriving | 0.24 s | 0.32 s |

- Both are far inside the time there is, so on this PC nobody hears the difference. When the layers had to be worked out, the hall was on after 0.36 s with Rust and 2.60 s with C#; the recordings took that gain away.
- With a real sound device there is one good run, Rust only, before the recordings: 0 late of 2814, worst 1.275 ms of 21.3.
- In 706a7c5 the check called the loudness wrong (0.47 and 0.49 against a limit of 0.5). The limit was made for the worked out layers; the recorded ones give 0.52 at most in that minute by calculation. It is 0.3 now.
- Not measured: phones, and what it sounds like. Nobody has listened yet.
- So: move nothing else to Rust without a measurement that asks for it. A phone is the place to look next.

## CI hang: what the recording showed

One of the three allowed CI runs was used (workflow `probe`, commit 74e1812; the workflow is removed again). It hung in the first round.

- `ContractLayoutTests.No_seed_puts_a_tree_on_a_road_in_a_house_or_in_the_water` (`Tests/Sample/ContractLayoutTests.cs:61`) ran for 29 seconds. It is a `Parallel.For` over 100 seeds, so it takes threads of the pool that the test servers also need. The GitHub machine has two cores.
- From 05:27:41 to 05:28:06 the pool finished 0 to 2 pieces of work in most seconds (900 before, up to 1400 after), while both cores were busy (1.5 to 1.97 seconds of processor time each second). The stacks show the pool's threads inside that test. There were almost no lock contentions, so it is not the `gate` lock.
- `HttpTests.Action_fields_of_the_wrong_json_type...` reached its 10 seconds at 05:28:02, inside that window.
- **Correction.** Every local attempt (one core, two cores, four copies at once) left out `ContractLayout` in its filter, so "no hang on the PC" proved nothing and "a slow processor is ruled out" was wrong.
- This is one recording. It explains why another test fails each time. Why drive D: made failures rarer is not explained; shorter waits for the disk may simply leave fewer requests inside the window.

**Fixed:** `ContractLayoutTests` is in a collection of its own with `DisableParallelization = true` (`WholeValleys`). All 100 seeds and all timeouts stay. On the PC, on two cores, with the HTTP, stream and robustness tests: 2 of 2 runs hung before the change, 2 of 2 passed after it. `TEMP` stays on D: in `ci.yml`.

## Next

1. Let somebody listen to the hall. The recorded layers are 11.5 dB quieter on average than the worked out ones (-24.7 against -13.2 dB in the same minute, peaks 0.67 and 0.84). The sounds piece owns the files and was told.
2. The freetekno piece feeds `HallDesk.Tone`, `Delay`, `Left` and `Right`; until then they are 0.
3. Android and iOS libraries. Until then those play the C# version.

## Check

- In `Native`: `cargo fmt --all -- --check`, `cargo clippy --release --workspace --all-targets -- -D warnings`, `cargo test --release`, `cargo build --release`.
- Copy `Native/target/release/farangi_core.dll` next to the built tests, then `dotnet test` with `FARANGI_NATIVE=1` and the filter `FullyQualifiedName~NativeMusic|FullyQualifiedName~SoundDesk`.
- Times: `PLAYER=<folder of a Windows build> Native/bench/run.sh music desk`. Do not use the editor's own `mono-bdwgc.exe`: it is 32-bit and gives wrong times.

## Rules

- Push only to `tianola/Farangi`, no pull request, stage files by name, one open Unity at a time.
- After any change in `Native/`, copy the new `Native/target/release/farangi_core.dll` over the one in `Shared/Runtime/Native/Plugins/x86_64/` and commit both.
- `desk.rs` and `PlainDesk.cs` change together. Any change of a signature or struct raises `ABI` in `gorge_ffi/src/lib.rs` and `NativeCore.cs`.
