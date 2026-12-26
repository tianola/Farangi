# Rust: handoff

Updated 2026-12-26. Branch `claude/project-thread-wlut10` of `tianola/Farangi` (private). Plan, decisions and measurements: [rust.md](rust.md).

## State

- Done: freetekno music in Rust (`Native/crates/gorge_core/src/music.rs`), live sound desk (`desk.rs`), C# side with a fallback (`Shared/Runtime/Native`), tests (`Tests/Native`), CI on Windows and Linux (`native.yml`, passes).
- Not wired into the game. That waits for piece 0 of `09-GORGE-PLAN.md` in `main`.
- CI: `ci.yml` failed at random on most branches. Main cause: the tests saved on the runner's slow C: disk, and requests timed out. They now save on D: (`TEMP` in `ci.yml`, commit 16258ad). Server tests alone: 3 of 3 passed on D:, 2 of 5 on C:. Whole CI after the change: 2 of 3 passed.
- The one failure left was `StreamTests.An_open_stream_is_presence_enough...`. It moves a fake clock 10 seconds every 120 ms of real time, so a pause of the machine looks like a player who left. Proposed, not done: move the clock only after a new frame has arrived. Do not loosen it.

## Next

1. After piece 0: put `farangi_core.dll` with its `.meta` in `Client/Assets/Plugins/x86_64/` (CI leaves the DLL as an artifact of `native`), call `NativeMusic.Make` and `SoundDesk` from the game.
2. Build the player and check the worst times of the sound thread. Outside Unity both versions had single blocks over 50 ms on a busy machine; a block of 1024 frames has 21 ms.
3. Android and iOS libraries. Until then those play the C# version.

## Check

- In `Native`: `cargo fmt --all -- --check`, `cargo clippy --release --workspace --all-targets -- -D warnings`, `cargo test --release`, `cargo build --release`.
- Copy `Native/target/release/farangi_core.dll` next to the built tests, then `dotnet test` with `FARANGI_NATIVE=1` and the filter `FullyQualifiedName~NativeMusic|FullyQualifiedName~SoundDesk`.
- Times: `PLAYER=<folder of a Windows build> Native/bench/run.sh music desk`. Do not use the editor's own `mono-bdwgc.exe`: it is 32-bit and gives wrong times.

## Rules

- Push only to `tianola/Farangi`, no pull request, stage files by name, one open Unity at a time.
- `desk.rs` and `PlainDesk.cs` change together. Any change of a signature or struct raises `ABI` in `gorge_ffi/src/lib.rs` and `NativeCore.cs`.
