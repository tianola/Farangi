# Rust: handoff

**Stopped here (2026-12-26). Codex takes over: the CI fix below, then Rust in Unity ("Next").** All work is committed and pushed. This branch does not contain piece 0: merge `farangi/main` first (checked against 8502601, no conflicts). Unity has not been opened for this part.

Updated 2026-12-26. Branch `claude/project-thread-wlut10` of `tianola/Farangi` (private). Plan, decisions and measurements: [rust.md](rust.md).

## State

- Done: freetekno music in Rust (`Native/crates/gorge_core/src/music.rs`), live sound desk (`desk.rs`), C# side with a fallback (`Shared/Runtime/Native`), tests (`Tests/Native`), CI on Windows and Linux (`native.yml`, passes).
- Not wired into the game. That waits for piece 0 of `09-GORGE-PLAN.md` in `main`.
- CI: the test that makes `ci.yml` fail at random is found, the fix is not made. See below.

## CI hang: what the recording showed

One of the three allowed CI runs was used (workflow `probe`, commit 74e1812; the workflow is removed again). It hung in the first round.

- `ContractLayoutTests.No_seed_puts_a_tree_on_a_road_in_a_house_or_in_the_water` (`Tests/Sample/ContractLayoutTests.cs:61`) ran for 29 seconds. It is a `Parallel.For` over 100 seeds, so it takes threads of the pool that the test servers also need. The GitHub machine has two cores.
- From 05:27:41 to 05:28:06 the pool finished 0 to 2 pieces of work in most seconds (900 before, up to 1400 after), while both cores were busy (1.5 to 1.97 seconds of processor time each second). The stacks show the pool's threads inside that test. There were almost no lock contentions, so it is not the `gate` lock.
- `HttpTests.Action_fields_of_the_wrong_json_type...` reached its 10 seconds at 05:28:02, inside that window.
- **Correction.** Every local attempt (one core, two cores, four copies at once) left out `ContractLayout` in its filter, so "no hang on the PC" proved nothing and "a slow processor is ruled out" was wrong.
- This is one recording. It explains why another test fails each time. Why drive D: made failures rarer is not explained; shorter waits for the disk may simply leave fewer requests inside the window.

Proposed fix, not done: run that test alone, as `Tests/Gorge/GorgeHeavy.cs` does for the heavy gorge tests (`[Collection]` with `DisableParallelization = true`). Keep all 100 seeds and all timeouts. Then confirm with two full CI runs; both are still within the limit of three. Keep `TEMP` on D: in `ci.yml`.

## Next

0. Read for this, nothing written: no client code plays `GorgeMusic` yet, so there is nothing to replace, only to add. `GorgeGame.BarNow` and `MixNow` say what plays, `GorgeMusic.Levels(bar, ...)` how loud each layer is. A level's own movement goes in a `GorgeLevelView` under `Client/Assets/Gorge/Levels/Rave/`, chosen by overriding `View` in `RaveBuild`. Those files belong to the freetekno piece and `Client/Assets/Gorge/Sound` to the sounds (section 8 of `09-GORGE-PLAN.md`): settle who writes them first. `StorybookFarm.Gorge.Client.asmdef` needs a reference to `StorybookFarm.Native`. Take the Unity turn with `Tools/Unity-Turn.ps1`.
1. Piece 0 is in `main`. Put `farangi_core.dll` with its `.meta` in `Client/Assets/Plugins/x86_64/` (CI leaves the DLL as an artifact of `native`), call `NativeMusic.Make` and `SoundDesk` from the game.
2. Build the player and check the worst times of the sound thread. Outside Unity both versions had single blocks over 50 ms on a busy machine; a block of 1024 frames has 21 ms.
3. Android and iOS libraries. Until then those play the C# version.

## Check

- In `Native`: `cargo fmt --all -- --check`, `cargo clippy --release --workspace --all-targets -- -D warnings`, `cargo test --release`, `cargo build --release`.
- Copy `Native/target/release/farangi_core.dll` next to the built tests, then `dotnet test` with `FARANGI_NATIVE=1` and the filter `FullyQualifiedName~NativeMusic|FullyQualifiedName~SoundDesk`.
- Times: `PLAYER=<folder of a Windows build> Native/bench/run.sh music desk`. Do not use the editor's own `mono-bdwgc.exe`: it is 32-bit and gives wrong times.

## Rules

- Push only to `tianola/Farangi`, no pull request, stage files by name, one open Unity at a time.
- `desk.rs` and `PlainDesk.cs` change together. Any change of a signature or struct raises `ABI` in `gorge_ffi/src/lib.rs` and `NativeCore.cs`.
