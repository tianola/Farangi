//! The music of the hole in the rock: eight layers of sixteen bars at 180 beats a minute, worked out from nothing.
//! It follows `GorgeMusic.cs` part by part; `Tests/Native` holds the two next to each other.

#![allow(clippy::approx_constant)] // the rounded turns of GorgeMusic.cs, kept so that both write the same wave

use crate::dice::Dice;
use crate::maths::{cos, exp, exp2, sin, tanh};

pub const RATE: usize = 44_100;
pub const BEAT: usize = RATE / 3;
pub const BAR: usize = BEAT * 4;
pub const BARS: usize = 16;
pub const LENGTH: usize = BAR * BARS;
pub const LAYERS: usize = 8;

const STEP: usize = BEAT / 4; // a sixteenth
const R: f32 = RATE as f32;
const TAU: f64 = std::f64::consts::TAU;
const NOTES: [f32; 4] = [49.0, 49.0, 51.9, 46.2];

/// Fills `d`, which has to be `LENGTH` long, with one layer. False when there is no such layer or the room is wrong.
pub fn layer(which: usize, d: &mut [f32]) -> bool {
    if d.len() != LENGTH || which >= LAYERS {
        return false;
    }
    d.fill(0.0);
    let mut dice = Dice::new(23 + which as i32 * 101);
    match which {
        0 => kicks(d, false),
        1 => kicks(d, true),
        2 => basses(d),
        3 => metals(d, &mut dice),
        4 => acids(d, &mut dice),
        5 => mentals(d),
        6 => mouths(d, &mut dice),
        _ => hearts(d),
    }
    level(d);
    let top = d.iter().fold(1e-4f32, |top, v| top.max(v.abs()));
    d.iter_mut().for_each(|v| *v *= 0.92 / top);
    true
}

/// Takes out what lies under hearing. It goes round twice, so the end still meets the beginning.
fn level(d: &mut [f32]) {
    let (mut was, mut out) = (0.0f64, 0.0f64);
    for v in d.iter() {
        let v = *v as f64;
        out = v - was + 0.9966 * out;
        was = v;
    }
    for x in d.iter_mut() {
        let v = *x as f64;
        out = v - was + 0.9966 * out;
        was = v;
        *x = out as f32;
    }
}

#[inline(always)]
fn sinf(x: f32) -> f32 {
    sin(x as f64) as f32
}
#[inline(always)]
fn bite(v: f32, hard: f32) -> f32 {
    tanh((v * hard) as f64) as f32
}
#[inline(always)]
fn time(i: usize) -> f32 {
    i as f32 / R
}

/// Adds a sound at a place; what runs over the end goes on at the beginning.
#[inline(always)]
fn put(d: &mut [f32], at: usize, long: usize, mut what: impl FnMut(f32) -> f32) {
    let at = at % d.len();
    let first = long.min(d.len() - at);
    for (i, v) in d[at..at + first].iter_mut().enumerate() {
        *v += what(time(i));
    }
    for (i, v) in d[..long - first].iter_mut().enumerate() {
        *v += what(time(first + i));
    }
}

/// Something that dies away by itself: one multiplication a sample in the place of one exponential.
struct Fall {
    now: f64,
    keep: f64,
}

impl Fall {
    fn new(speed: f64) -> Self {
        Fall { now: 1.0, keep: exp(-speed / RATE as f64) }
    }
    #[inline(always)]
    fn next(&mut self) -> f32 {
        let v = self.now;
        self.now *= self.keep;
        v as f32
    }
}

/// A pure tone from the start of its wave, as a pointer that turns.
struct Tone {
    sin: f64,
    cos: f64,
    by: (f64, f64),
}

impl Tone {
    /// `step` is how far it turns with every sample, in radians.
    fn new(from: f64, step: f64) -> Self {
        Tone { sin: sin(from), cos: cos(from), by: (sin(step), cos(step)) }
    }
    #[inline(always)]
    fn next(&mut self) -> f64 {
        let v = self.sin;
        self.sin = v * self.by.1 + self.cos * self.by.0;
        self.cos = self.cos * self.by.1 - v * self.by.0;
        v
    }
}

/// Adds a finished sound at a place.
fn paste(d: &mut [f32], at: usize, sound: &[f32], loud: f32) {
    let at = at % d.len();
    let (first, rest) = sound.split_at(sound.len().min(d.len() - at));
    d[at..].iter_mut().zip(first).for_each(|(v, s)| *v += s * loud);
    d.iter_mut().zip(rest).for_each(|(v, s)| *v += s * loud);
}

/// A click, a fall from high to low that is bitten twice, and a tail with a note of its own.
fn thump(note: f32, long: f32, hard: f32) -> Vec<f32> {
    let n = (long * R) as usize;
    let (mut turn, mut low) = (0.0f32, 0.0f32);
    let (mut fall, mut click) = (Fall::new(34.0), Fall::new(210.0));
    let (mut push, mut dull, mut tail) = (Fall::new(14.0), Fall::new(19.0), Fall::new(2.2));
    (0..n)
        .map(|i| {
            turn += (note + 190.0 * fall.next() + 1900.0 * click.next()) / R;
            if turn > 1.0 {
                turn -= 1.0;
            }
            let s = bite(sinf(turn * 6.28318) * (1.0 + 2.5 * push.next()), hard);
            let s = bite(s + 0.32 * sinf(turn * 12.56637 + 1.1) * hard * 0.3, 1.7);
            low += (s - low) * (0.10 + 0.75 * dull.next());
            (low * 0.8 + s * 0.26) * tail.next() * ((n - i) as f32 / 260.0).min(1.0)
        })
        .collect()
}

fn kicks(d: &mut [f32], broken: bool) {
    const LIMPS: [&[u8; 16]; 4] = [b"x..x..x.x..x.xx.", b"x.x..x.xx..x.x.x", b"x..xx..x.xx.x.x.", b"x.x.xxx.xxxxxxxx"];
    // The same few blows come again and again, so each is worked out once.
    let mut known: Vec<([u32; 3], Vec<f32>)> = Vec::new();
    let mut thump = |d: &mut [f32], at: usize, note: f32, long: f32, loud: f32, hard: f32| {
        let key = [note, long, hard].map(f32::to_bits);
        let i = known.iter().position(|(k, _)| *k == key).unwrap_or_else(|| {
            known.push((key, thump(note, long, hard)));
            known.len() - 1
        });
        paste(d, at, &known[i].1, loud);
    };
    for bar in 0..BARS {
        let note = NOTES[bar / 4];
        if broken {
            for i in (0..16).filter(|i| LIMPS[bar % 4][*i] == b'x') {
                let rise = if i > 11 && bar % 4 == 3 { 1.0 + (i as f32 - 11.0) * 0.09 } else { 1.0 };
                thump(d, bar * BAR + i * BEAT / 4, note * rise, 0.16, 0.9, 6.0);
            }
            continue;
        }
        for b in 0..4 {
            let at = (bar * 4 + b) * BEAT;
            if bar % 8 == 7 && b == 3 {
                // three where one was
                for k in 0..3 {
                    thump(d, at + k * BEAT / 3, note * (1.0 + 0.14 * k as f32), 0.10, 0.85, 7.0);
                }
                continue;
            }
            thump(d, at, note, 0.315, 1.0, 5.2);
            if bar % 2 == 1 && b == 3 {
                thump(d, at + BEAT * 3 / 4, note * 1.06, 0.075, 0.6, 6.0);
            }
        }
    }
}

/// It pushes in the holes the kick leaves.
fn basses(d: &mut [f32]) {
    for bar in 0..BARS {
        for i in (0..16).filter(|i| i % 4 != 0) {
            let note = NOTES[bar / 4] * if i % 4 == 2 { 2.0 } else { 1.0 } * if bar % 4 == 3 && i > 10 { 1.4983 } else { 1.0 };
            let loud = if i % 4 == 2 { 1.0 } else { 0.55 };
            let (mut turn, mut a, mut b) = (0.0f32, 0.0f32, 0.0f32);
            let mut fall = Fall::new(32.0);
            put(d, bar * BAR + i * BEAT / 4, STEP - 90, |t| {
                turn += note / R;
                if turn > 1.0 {
                    turn -= 1.0;
                }
                let s = turn * 2.0 - 1.0 + if turn < 0.5 { 0.5 } else { -0.5 };
                let cut = 0.03 + 0.22 * fall.next();
                a += (s - a) * cut;
                b += (a - b) * cut;
                bite(b, 3.2) * loud * (t * 900.0).min(1.0) * ((0.0813 - t) * 300.0).min(1.0)
            });
        }
    }
}

/// Hats, a clap like a dropped plank, and pipes that count to five while everybody else counts to four.
fn metals(d: &mut [f32], dice: &mut Dice) {
    fn hiss(d: &mut [f32], dice: &mut Dice, at: usize, fall: f32, loud: f32) {
        let (mut was, mut was2) = (0.0f32, 0.0f32);
        let mut dying = Fall::new(1.0 / fall as f64);
        put(d, at, (fall * 6.0 * R) as usize, |_| {
            let w = dice.unit() as f32 * 2.0 - 1.0;
            let high = w - was;
            was = w;
            let out = high - was2;
            was2 = high;
            out * 0.5 * dying.next() * loud
        });
    }
    fn pipe(d: &mut [f32], at: usize, f: f64, loud: f32) {
        let [mut one, mut two, mut three] = [1.0, 2.756, 5.404].map(|over| Tone::new(0.0, f * over * 6.28 / RATE as f64));
        let mut dying = Fall::new(26.0);
        put(d, at, RATE / 5, |_| (one.next() + 0.7 * two.next() + 0.5 * three.next()) as f32 * dying.next() * loud);
    }
    for i in 0..BARS * 16 {
        let at = i * BEAT / 4;
        let (fall, loud) = if i % 4 == 2 { (0.055, 0.75) } else { (0.012, 0.28 + 0.2 * dice.unit() as f32) };
        hiss(d, dice, at, fall, loud);
        if i % 5 == 3 {
            pipe(d, at, 310.0 * exp2(((i / 5 * 7) % 12) as f64 / 12.0), 0.30);
        }
        if i % 8 == 4 {
            hiss(d, dice, at, 0.03, 0.5);
            hiss(d, dice, at + 380, 0.05, 0.55);
        }
        if i % 64 > 55 {
            hiss(d, dice, at, 0.02, 0.6);
            hiss(d, dice, at + BEAT / 8, 0.02, 0.6);
        }
    }
}

/// One saw through a filter that sings, sixteen steps that change a little every four bars.
fn acids(d: &mut [f32], dice: &mut Dice) {
    const SCALE: [i32; 10] = [0, 0, 1, 3, 0, 6, 7, 10, 12, 13];
    const ALL: usize = BARS * 16;
    let (mut steps, mut loud, mut slide) = ([0i32; 16], [false; 16], [false; 16]);
    for i in 0..16 {
        steps[i] = SCALE[dice.below(SCALE.len())];
        loud[i] = dice.below(3) == 0;
        slide[i] = dice.below(4) == 0;
    }
    let (mut turn, mut f, mut a, mut b, mut env) = (0.0f32, 98.0f32, 0.0f32, 0.0f32, 0.0f32);
    // the second pass starts with the filter as the first one left it, so the loop closes
    for pass in 0..2 {
        for n in 0..ALL {
            let i = n % 16;
            let turned = n / 64;
            let step = steps[(i + turned * 3) % 16] + if turned == 2 { 12 } else { 0 };
            let to = 98.0 * exp2((step as f32 / 12.0) as f64) as f32;
            let hit = loud[(i + turned) % 16];
            if !slide[i] {
                f = to;
                env = if hit { 1.0 } else { 0.6 };
            }
            let open = 0.5 + 0.5 * sinf(n as f32 / ALL as f32 * 6.28318 * 3.0 - 1.5);
            let push = if hit { 1.5 } else { 1.0 };
            let tied = slide[(i + 1) % 16];
            for (k, out) in d[n * STEP..(n + 1) * STEP].iter_mut().enumerate() {
                f += (to - f) * 0.0016;
                turn += f / R;
                if turn > 1.0 {
                    turn -= 1.0;
                }
                env *= 0.99975;
                let cut = 160.0 + (500.0 + 3300.0 * open) * env * env;
                let q = 0.12 + 0.10 * (1.0 - open);
                let g = 2.0 * sinf(std::f32::consts::PI * (cut / R).min(0.18));
                let s = turn * 2.0 - 1.0;
                let high = s - b - q * a;
                a += g * high;
                b += g * a;
                if pass == 1 {
                    let end = if tied { 1.0 } else { ((STEP - k) as f32 / 500.0).min(1.0) };
                    *out = bite(b * push, 1.9) * (k as f32 / 60.0).min(1.0) * end;
                }
            }
        }
    }
}

/// A note that rises for ever and never arrives, two sirens that disagree, and a saw blade that turns faster and slower.
fn mentals(d: &mut [f32]) {
    const VOICES: usize = 7;
    let len = d.len() as f64;
    // Every voice sings the lowest one's pitch some octaves up, so one power of two serves all seven.
    let pitch = |k: f64| 55.0 * exp2(k) / RATE as f64;
    let whole: f64 = (0..d.len()).map(|i| pitch(i as f64 / len)).sum();
    let mut turn = [0.0f64; VOICES];
    for v in 1..VOICES {
        // each voice ends as the next one began
        turn[v] = (turn[v - 1] + whole * (1u32 << (v - 1)) as f64) % 1.0;
    }
    const PI: f64 = std::f64::consts::PI;
    let slow = |waves: f64| waves * TAU / len;
    let mut arches: [Tone; VOICES] = std::array::from_fn(|v| Tone::new(v as f64 / VOICES as f64 * PI, PI / VOICES as f64 / len));
    let (mut wave, mut breath, mut swell) = (Tone::new(0.0, slow(24.0)), Tone::new(0.0, slow(4.0)), Tone::new(PI * 0.5, slow(4.0)));
    let (mut one, mut two, mut blade) = (0.0f64, 0.0f64, 0.0f64);
    let n = d.len();
    for (i, out) in d.iter_mut().enumerate() {
        let base = pitch(i as f64 / len);
        let mut waves = [0.0f64; VOICES];
        for v in 0..VOICES {
            turn[v] += base * (1u32 << v) as f64;
            waves[v] = sin(turn[v] * TAU);
        }
        let s: f64 = waves.iter().zip(&mut arches).map(|(w, arch)| (arch.next(), w)).map(|(a, w)| w * a * a * 0.5).sum();
        let wave = wave.next();
        one += (620.0 + 190.0 * wave) / RATE as f64;
        two += (657.0 - 170.0 * wave) / RATE as f64;
        blade += (31.0 + 22.0 * breath.next()) / RATE as f64;
        let gate = 0.5 + 0.5 * sin(blade * TAU);
        let gate = gate * gate * gate;
        let swell = 0.5 - 0.5 * swell.next();
        let edge = (i.min(n - i) as f64 / 400.0).min(1.0);
        let other = sin(two * TAU);
        let sirens = tanh((sin(one * TAU + 2.2 * other) + other) * 1.4);
        *out = (s * (0.65 + 0.35 * gate) + sirens * gate * swell * 0.42 * edge) as f32;
    }
}

/// Mouths without words: a buzzing throat through three moving holes, cut in pieces and thrown back, some of them backwards.
fn mouths(d: &mut [f32], dice: &mut Dice) {
    const SHAPES: [[f32; 3]; 5] =
        [[730.0, 1090.0, 2440.0], [270.0, 2290.0, 3010.0], [300.0, 870.0, 2240.0], [530.0, 1840.0, 2480.0], [640.0, 1190.0, 2390.0]];
    let mut word = vec![0.0f32; BEAT];
    for bar in 0..BARS {
        let from = SHAPES[dice.below(5)];
        let to = SHAPES[dice.below(5)];
        let pitch = 78.0 + 14.0 * dice.below(5) as f32;
        let mut y = [0.0f32; 6];
        let mut turn = 0.0f32;
        for (i, out) in word.iter_mut().enumerate() {
            let k = i as f32 / BEAT as f32;
            turn += pitch * (1.0 + 0.25 * sinf(k * 7.0)) / R;
            if turn > 1.0 {
                turn -= 1.0;
            }
            let s = if turn < 0.18 { 1.0 } else { -0.2 } + (dice.unit() as f32 - 0.5) * 0.3;
            let mut sum = 0.0;
            for h in 0..3 {
                let hole = if h < 2 { from[h] + (to[h] - from[h]) * k } else { from[2] };
                let g = 2.0 * sinf(std::f32::consts::PI * hole / R);
                let high = s - y[h * 2 + 1] - 0.09 * y[h * 2];
                y[h * 2] += g * high;
                y[h * 2 + 1] += g * y[h * 2];
                sum += y[h * 2] * if h == 0 { 1.0 } else { 0.6 };
            }
            *out = bite(sum, 0.9);
        }
        for c in [0, 3, 6, 8, 11, 14] {
            if dice.below(3) == 0 {
                continue;
            }
            let back = dice.below(3) == 0;
            let skip = dice.below(BEAT / 2);
            let many = if dice.below(4) == 0 { 3 } else { 1 };
            let n = if many == 3 { STEP / 3 } else { STEP * 2 };
            for r in 0..many {
                let at = bar * BAR + c * BEAT / 4 + r * n;
                for i in 0..n {
                    let q = if back { skip + n - 1 - i } else { skip + i };
                    d[(at + i) % LENGTH] += word[q % BEAT] * (i.min(n - i) as f32 / 120.0).min(1.0);
                }
            }
        }
    }
}

/// What is under all of it, at half the speed. It was there before the speakers.
fn hearts(d: &mut [f32]) {
    for (late, f, loud) in [(0, 41.0f32, 1.0f32), (BEAT * 2 / 3, 47.0, 0.62)] {
        let (mut turn, mut fall, mut dying) = (0.0f32, Fall::new(26.0), Fall::new(9.5));
        let beat: Vec<f32> = (0..RATE / 3)
            .map(|i| {
                turn += (f + 34.0 * fall.next()) / R;
                bite(sinf(turn * 6.28318), 1.6) * dying.next() * (time(i) * 260.0).min(1.0)
            })
            .collect();
        for b in 0..BARS * 2 {
            paste(d, b * BEAT * 2 + late, &beat, loud);
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn a_layer_is_loud_clean_and_closes_on_itself() {
        let mut d = vec![0.0; LENGTH];
        for which in 0..LAYERS {
            assert!(layer(which, &mut d));
            let power = d.iter().map(|v| (v * v) as f64).sum::<f64>() / LENGTH as f64;
            assert!(power > 0.0004, "layer {which} is too quiet");
            assert!(d.iter().all(|v| v.abs() <= 0.921), "layer {which}");
            let jump = d.windows(2).map(|w| (w[1] - w[0]).abs()).fold(0.0, f32::max);
            assert!((d[0] - d[LENGTH - 1]).abs() <= jump, "layer {which} clicks");
        }
    }

    #[test]
    fn refuses_a_wrong_room_or_layer() {
        assert!(!layer(0, &mut [0.0; 12]));
        assert!(!layer(LAYERS, &mut vec![0.0; LENGTH]));
    }
}
