//! Sine, exponential and hyperbolic tangent out of plain additions and multiplications. Every processor rounds those the
//! same way, so a phone, a PC and a Linux host get the same bits. The system's own functions differ between them.

use std::f64::consts::{FRAC_1_PI, LN_2, LOG2_E, PI};

/// Adding and taking away this number leaves the nearest whole number, without a call into the C library.
const WHOLE: f64 = 6_755_399_441_055_744.0;

#[inline(always)]
fn nearest(x: f64) -> f64 {
    (x + WHOLE) - WHOLE
}

/// Good to about 1e-11 for angles up to some thousands of turns.
#[inline(always)]
pub fn sin(x: f64) -> f64 {
    let half_turns = nearest(x * FRAC_1_PI);
    let r = x - half_turns * PI;
    let odd = (half_turns * 0.5 - nearest(half_turns * 0.5)).abs() * 4.0;
    let q = r * r;
    let tail = -1.0 / 1_307_674_368_000.0;
    let tail = tail * q + 1.0 / 6_227_020_800.0;
    let tail = tail * q - 1.0 / 39_916_800.0;
    let tail = tail * q + 1.0 / 362_880.0;
    let tail = tail * q - 1.0 / 5_040.0;
    let tail = tail * q + 1.0 / 120.0;
    let tail = tail * q - 1.0 / 6.0;
    (r + r * q * tail) * (1.0 - odd)
}

#[inline(always)]
pub fn cos(x: f64) -> f64 {
    sin(x + PI * 0.5)
}

/// Good to about 1e-11 of the value. Beyond 700 either way it stays at the edge.
#[inline(always)]
pub fn exp(x: f64) -> f64 {
    let x = x.clamp(-700.0, 700.0);
    let n = nearest(x * LOG2_E);
    let r = x - n * LN_2;
    let mut sum = 1.0 / 3_628_800.0;
    for k in [362_880.0, 40_320.0, 5_040.0, 720.0, 120.0, 24.0, 6.0, 2.0, 1.0, 1.0] {
        sum = sum * r + 1.0 / k;
    }
    sum * f64::from_bits(((n as i64 + 1023) as u64) << 52)
}

#[inline(always)]
pub fn tanh(x: f64) -> f64 {
    1.0 - 2.0 / (exp(2.0 * x) + 1.0)
}

/// Two to the power of `x`.
#[inline(always)]
pub fn exp2(x: f64) -> f64 {
    exp(x * LN_2)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn close_to_the_system_functions() {
        for i in -400_000..400_000 {
            let x = i as f64 * 0.0137;
            assert!((sin(x) - x.sin()).abs() < 1e-9, "sin {x}");
            assert!((cos(x) - x.cos()).abs() < 1e-9, "cos {x}");
            let y = i as f64 * 0.0001;
            assert!((exp(y) / y.exp() - 1.0).abs() < 1e-10, "exp {y}");
            assert!((tanh(y) - y.tanh()).abs() < 1e-10, "tanh {y}");
        }
    }

    /// These bits were written down on x86-64. Another processor that fails here would play and walk differently.
    #[test]
    fn the_same_bits_everywhere() {
        let mut mix = 0u64;
        for i in 0..10_000 {
            let x = i as f64 * 0.37 - 1700.0;
            for v in [sin(x), exp(x * 0.01), tanh(x * 0.001)] {
                mix = (mix ^ v.to_bits()).wrapping_mul(0x0000_0100_0000_01b3).rotate_left(17);
            }
        }
        assert_eq!(mix, 0x7998_3b04_a197_f4a3, "{mix:#018x}");
    }
}
