//! The border between C# and Rust. This is the only place with unsafe code: it checks what came in, turns it into
//! slices and calls `gorge_core`.
//!
//! Rules for every function here:
//! - it answers with a code, `OK` or below zero, and never lets a panic out;
//! - the caller owns every buffer, and nothing of it is kept after the call;
//! - what the library keeps for itself is behind a handle, made by a `_new` and given back once to a `_free`;
//! - it may be called from any thread.

use gorge_core::desk::{Desk, Knobs};
use std::panic::{AssertUnwindSafe, catch_unwind};

/// Goes up with every change of a signature or a struct. The C# side refuses any other number.
pub const ABI: u32 = 2;

pub const OK: i32 = 0;
/// A null pointer, a wrong length or an unknown number.
pub const WRONG: i32 = -1;
/// The desk was busy. The buffer holds silence.
pub const BUSY: i32 = -2;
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

/// A desk for a sound card that asks for `rate` frames a second, or null.
#[unsafe(no_mangle)]
pub extern "C" fn fg_desk_new(rate: u32) -> *mut Desk {
    let made = catch_unwind(|| Desk::new(rate)).ok().flatten();
    made.map_or(std::ptr::null_mut(), |desk| Box::into_raw(Box::new(desk)))
}

/// # Safety
/// `desk` is null or came from `fg_desk_new`, was not given back before, and no other call is using it.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn fg_desk_free(desk: *mut Desk) {
    if !desk.is_null() {
        // SAFETY: passed on from the caller.
        guarded(|| unsafe {
            drop(Box::from_raw(desk));
            OK
        });
    }
}

/// Copies a loop of 44,100 samples a second under the fader `which`. With `len` 0 the fader is left empty.
///
/// # Safety
/// `desk` is null or alive, and `sound` points at `len` floats that nobody writes during the call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn fg_desk_load(desk: *const Desk, which: u32, sound: *const f32, len: u32) -> i32 {
    guarded(|| {
        // SAFETY: passed on from the caller.
        let Some(desk) = (unsafe { desk.as_ref() }) else { return WRONG };
        let sound = if len == 0 {
            &[]
        } else if sound.is_null() || !sound.is_aligned() {
            return WRONG;
        } else {
            // SAFETY: not null, aligned, and the caller vouches for the length.
            unsafe { std::slice::from_raw_parts(sound, len as usize) }
        };
        if desk.load(which as usize, sound) { OK } else { WRONG }
    })
}

/// # Safety
/// `desk` and `knobs` are each null or alive.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn fg_desk_turn(desk: *const Desk, knobs: *const Knobs) -> i32 {
    guarded(|| {
        // SAFETY: passed on from the caller.
        let (Some(desk), Some(knobs)) = (unsafe { (desk.as_ref(), knobs.as_ref()) }) else { return WRONG };
        if desk.turn(knobs) { OK } else { WRONG }
    })
}

/// Fills `out` with `frames` pairs of left and right. For the sound thread: it takes no memory and does not wait.
///
/// # Safety
/// `desk` is null or alive, and `out` points at twice `frames` floats that nobody else touches during the call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn fg_desk_render(desk: *const Desk, at: i64, out: *mut f32, frames: u32) -> i32 {
    guarded(|| {
        let Some(len) = frames.checked_mul(2) else { return WRONG };
        // SAFETY: passed on from the caller.
        let (Some(desk), Some(out)) = (unsafe { (desk.as_ref(), room(out, len)) }) else { return WRONG };
        if desk.render(at, out) { OK } else { BUSY }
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

    #[test]
    fn a_desk_from_beginning_to_end() {
        let knobs = Knobs { faders: [1.0; 8], ..Knobs::default() };
        let (sound, mut out) = ([0.5f32; 100], [0.0f32; 2000]);
        // SAFETY: every pointer is null or points at something alive that is as long as it says.
        unsafe {
            assert!(fg_desk_new(1).is_null());
            let desk = fg_desk_new(48_000);
            assert_eq!(fg_desk_load(desk, 0, sound.as_ptr(), 100), OK);
            assert_eq!(fg_desk_load(desk, 9, sound.as_ptr(), 100), WRONG);
            assert_eq!(fg_desk_load(desk, 0, std::ptr::null(), 100), WRONG);
            assert_eq!(fg_desk_turn(desk, &knobs), OK);
            assert_eq!(fg_desk_turn(desk, std::ptr::null()), WRONG);
            assert_eq!(fg_desk_render(desk, 0, out.as_mut_ptr(), 1000), OK);
            assert!(out[1999] > 0.1);
            assert_eq!(fg_desk_render(std::ptr::null(), 0, out.as_mut_ptr(), 1000), WRONG);
            assert_eq!(fg_desk_render(desk, 0, out.as_mut_ptr(), u32::MAX), WRONG);
            fg_desk_free(desk);
            fg_desk_free(std::ptr::null_mut());
        }
    }
}
