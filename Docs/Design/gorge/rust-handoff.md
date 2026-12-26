# Rust: handoff

Updated 2026-12-26. Branch `claude/project-thread-wlut10` of `tianola/Farangi` (private). Plan, decisions and measurements: [rust.md](rust.md).

## State

- Done: freetekno music in Rust (`Native/crates/gorge_core/src/music.rs`), live sound desk (`desk.rs`), C# side with a fallback (`Shared/Runtime/Native`), tests (`Tests/Native`), CI on Windows and Linux (`native.yml`, passes).
- Not wired into the game. That waits for piece 0 of `09-GORGE-PLAN.md` in `main`.
- CI: `ci.yml` fails at random on most branches: a request or a connection to the test server hangs for 5 to 20 seconds, in another test each time. The cause is **not found yet**.
  - Saving on the runner's fast D: disk (`TEMP` in `ci.yml`, commit 16258ad) made it rarer. Server tests alone: 3 of 3 passed on D:, 0 of 2 on C:. Whole CI on D:: 2 of 3; `StreamTests.An_open_stream...` could not connect within 5 seconds.
  - Ruled out as the only cause: the gorge tests (they already run alone, and failures went on without them), a slow processor (no hang here with one core), too few pool threads (with 32 on C: one of 3 still failed).
  - Next step: record the test process while it hangs (`dotnet-counters` for the thread pool and `dotnet-stack` for what the threads wait for). Do not raise timeouts.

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
