# Rust: handoff

**In progress (2026-12-26). Claude goes on with this piece; Codex reached its limit and did not touch it.** `farangi/main` (4f4d9b8) is merged here. The CI fix below is confirmed and in `main` as 4f4d9b8. The user allows each piece to go to `farangi/main` by itself once its checks pass (2026-12-26). Now: the second check of the desk in the built game ("Next"), then this branch goes to `main`.

Updated 2026-12-26. Branch `claude/project-thread-wlut10` of `tianola/Farangi` (private). Plan, decisions and measurements: [rust.md](rust.md).

## State

- Done: freetekno music in Rust (`Native/crates/gorge_core/src/music.rs`), live sound desk (`desk.rs`), C# side with a fallback (`Shared/Runtime/Native`), tests (`Tests/Native`), CI on Windows and Linux (`native.yml`, passes).
- In the game: `Client/Assets/Gorge/Desk/` (own assembly). `HallDesk` joins `GorgeLook` as a `GorgeLevelView`, makes the eight layers beside the game while the hall loads, and plays them through `SoundDesk` on the clock of the farm. `DeskVoice` is the sound thread and counts late pieces. The library is in `Shared/Runtime/Native/Plugins/x86_64/`. First run in the built game, 60 s with Rust (2026-12-26): 2812 pieces of 1024 frames, 0 late, mean 0.176 ms, worst 1.307 ms of 21.3; on 0.59 s after arriving. It was far too quiet (loudest sample 0.05), see the next line. The run with C# closed after a few seconds for a reason not found, so there is no comparison in the game yet.
- `Realm.Weight` is 0.05 on the floor of the hall, because the realm of `RaveLevel` begins a metre under the floor and fades in over 10 m from there too. `HallDesk.Deep` leaves the floor out. `GorgeAudio` (sounds) and `GorgeLook.Within` (light, base) use the same weight; both owners were told, with `Low.y = -83` in `RaveLevel` as the proposal.
- It reads recorded layers from `Resources/GorgeSound/Levels/rave/` when they are there and `DecompressOnLoad`, else it works them out.
- Agreed with the sounds piece (`sound/own-sounds`): their `GorgeAudio.Hall(...)` plays the same layers. Whoever reaches `main` second takes `Hall` and `_stems` out and checks that the layers are heard once.
- CI: the test that made `ci.yml` fail at random runs alone now. Two full CI runs still have to confirm it. See below.

## CI hang: what the recording showed

One of the three allowed CI runs was used (workflow `probe`, commit 74e1812; the workflow is removed again). It hung in the first round.

- `ContractLayoutTests.No_seed_puts_a_tree_on_a_road_in_a_house_or_in_the_water` (`Tests/Sample/ContractLayoutTests.cs:61`) ran for 29 seconds. It is a `Parallel.For` over 100 seeds, so it takes threads of the pool that the test servers also need. The GitHub machine has two cores.
- From 05:27:41 to 05:28:06 the pool finished 0 to 2 pieces of work in most seconds (900 before, up to 1400 after), while both cores were busy (1.5 to 1.97 seconds of processor time each second). The stacks show the pool's threads inside that test. There were almost no lock contentions, so it is not the `gate` lock.
- `HttpTests.Action_fields_of_the_wrong_json_type...` reached its 10 seconds at 05:28:02, inside that window.
- **Correction.** Every local attempt (one core, two cores, four copies at once) left out `ContractLayout` in its filter, so "no hang on the PC" proved nothing and "a slow processor is ruled out" was wrong.
- This is one recording. It explains why another test fails each time. Why drive D: made failures rarer is not explained; shorter waits for the disk may simply leave fewer requests inside the window.

**Fixed:** `ContractLayoutTests` is in a collection of its own with `DisableParallelization = true` (`WholeValleys`). All 100 seeds and all timeouts stay. On the PC, on two cores, with the HTTP, stream and robustness tests: 2 of 2 runs hung before the change, 2 of 2 passed after it. `TEMP` stays on D: in `ci.yml`.

## Next

1. Take the Unity turn, build with `Art/Gorge/gorge.ps1 -Method Windows` (the scene must exist: `Make`, or copy the ignored folders under `Client/Assets` and `Client/Library` from a worktree that has them).
2. `Art/Gorge/play.ps1 -Mode '-gorgeDesk 40'` stands in the hall for 40 seconds and turns the desk. It must say 0 late and `Rust: True`. Run it once more with `FARANGI_NATIVE=0` to compare with C#.
3. Android and iOS libraries. Until then those play the C# version.

## Check

- In `Native`: `cargo fmt --all -- --check`, `cargo clippy --release --workspace --all-targets -- -D warnings`, `cargo test --release`, `cargo build --release`.
- Copy `Native/target/release/farangi_core.dll` next to the built tests, then `dotnet test` with `FARANGI_NATIVE=1` and the filter `FullyQualifiedName~NativeMusic|FullyQualifiedName~SoundDesk`.
- Times: `PLAYER=<folder of a Windows build> Native/bench/run.sh music desk`. Do not use the editor's own `mono-bdwgc.exe`: it is 32-bit and gives wrong times.

## Rules

- Push only to `tianola/Farangi`, no pull request, stage files by name, one open Unity at a time.
- After any change in `Native/`, copy the new `Native/target/release/farangi_core.dll` over the one in `Shared/Runtime/Native/Plugins/x86_64/` and commit both.
- `desk.rs` and `PlainDesk.cs` change together. Any change of a signature or struct raises `ABI` in `gorge_ffi/src/lib.rs` and `NativeCore.cs`.
