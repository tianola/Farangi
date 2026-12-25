//! The border between C# and Rust. This is the only place with unsafe code: it checks what came in, turns it into
//! slices and calls `gorge_core`.
//!
//! Rules for every function here:
//! - it answers with a code, `OK` or below zero, and never lets a panic out;
//! - the caller owns every buffer, and nothing is kept after the call;
//! - it may be called from any thread.

use std::panic::{AssertUnwindSafe, catch_unwind};

/// Goes up with every change of a signature or a struct. The C# side refuses any other number.
pub const ABI: u32 = 1;

pub const OK: i32 = 0;
/// A null pointer, a wrong length or an unknown number.
pub const WRONG: i32 = -1;
/// Something broke inside. The buffers may be half filled.
pub const BROKEN: i32 = -99;

fn guarded(what: impl FnOnce() -> i32) -> i32 {
    // The buffers belong to the caller, who throws them away after BROKEN.
    catch_unwind(AssertUnwindSafe(what)).unwrap_or(BROKEN)
}

/// # Safety
/// `at` is null or points at `len` values that nobody else touches during `'a`.
unsafe fn room<'a, T>(at: *mut T, len: u32) -> Option<&'a mut [T]> {
    if at.is_null() || !at.is_aligned() {
        return None;
    }
    // SAFETY: not null, aligned, and the caller vouches for the length and for being alone.
    Some(unsafe { std::slice::from_raw_parts_mut(at, len as usize) })
}

#[unsafe(no_mangle)]
pub extern "C" fn fg_abi() -> u32 {
    ABI
}

/// Fills `out` with one layer of the music.
///
/// # Safety
/// `out` points at `len` floats that nobody else touches during the call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn fg_music_layer(layer: u32, out: *mut f32, len: u32) -> i32 {
    guarded(|| {
        // SAFETY: passed on from the caller.
        let Some(out) = (unsafe { room(out, len) }) else { return WRONG };
        if gorge_core::music::layer(layer as usize, out) { OK } else { WRONG }
    })
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn a_panic_stays_inside() {
        assert_eq!(guarded(|| panic!("on purpose")), BROKEN);
    }

    #[test]
    fn refuses_what_it_cannot_use() {
        let mut few = [0.0f32; 4];
        // SAFETY: null is refused before use, and the array is as long as it says.
        unsafe {
            assert_eq!(fg_music_layer(0, std::ptr::null_mut(), 940_800), WRONG);
            assert_eq!(fg_music_layer(0, few.as_mut_ptr(), 4), WRONG);
        }
    }
}
