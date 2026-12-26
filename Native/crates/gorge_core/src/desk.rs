//! The sound desk of the hall: eight loops, eight faders, a filter, and a delay between two walls of speakers that play
//! the same bass. Where their waves meet upside down the bass goes away, so the quiet paths through the crowd are not
//! drawn anywhere: they come out of the sums.
//!
//! One thread renders while another turns the knobs. Rendering takes no memory and waits for nobody.

use crate::maths::{exp, sin, tanh};
use crate::music::RATE;
use std::f64::consts::PI;
use std::sync::Mutex;
use std::sync::atomic::{AtomicU32, Ordering::Relaxed};

pub const LOOPS: usize = 8;
/// How far apart the two walls may drift, in seconds: the desk's delay and the way to the listener together.
pub const FURTHEST: f64 = 0.25;
const SOUND: f64 = 343.0;
const SPLIT: f64 = 120.0; // Hz; what lies under it has no direction

/// What the hands and the feet decide. Laid out for C#.
#[repr(C)]
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Knobs {
    /// 0 to 1 each.
    pub faders: [f32; LOOPS],
    /// -1 leaves only the low, 0 leaves everything, 1 leaves only the high.
    pub tone: f32,
    /// How many seconds the right wall comes after the left one.
    pub delay: f32,
    /// Metres from the listener to each wall. Only their difference is heard, so the beat arrives everywhere on time.
    pub left: f32,
    pub right: f32,
}

const KNOBS: usize = LOOPS + 4;

impl Knobs {
    fn all(&self) -> [f32; KNOBS] {
        let mut all = [0.0; KNOBS];
        all[..LOOPS].copy_from_slice(&self.faders);
        all[LOOPS..].copy_from_slice(&[self.tone, self.delay, self.left, self.right]);
        all
    }
}

pub struct Desk {
    rate: f64,
    knobs: [AtomicU32; KNOBS],
    inside: Mutex<Inside>,
}

struct Inside {
    loops: [Vec<f32>; LOOPS],
    faders: [f64; LOOPS],
    tone: f64,
    pitch: f64,
    late: f64,
    band: f64,
    hum: f64,
    walls: [Wall; 2],
    past: Vec<f64>,
    head: usize,
}

/// The two halves of one wall's sound.
#[derive(Clone, Copy, Default)]
struct Wall {
    a: f64,
    b: f64,
    c: f64,
}

impl Wall {
    /// Low and high. The high half is upside down, because only then the two add up to an even sound again.
    #[inline(always)]
    fn split(&mut self, x: f64, by: f64) -> (f64, f64) {
        self.a += (x - self.a) * by;
        self.b += (self.a - self.b) * by;
        let high = x - self.a;
        self.c += (high - self.c) * by;
        (self.b, self.c - high)
    }
}

/// How much of the way to go with every sample, to be nearly there after `seconds`.
fn glide(seconds: f64, rate: f64) -> f64 {
    1.0 - exp(-1.0 / (seconds * rate))
}

impl Desk {
    /// `rate` is what the sound card asks for. None for one that no card has.
    pub fn new(rate: u32) -> Option<Desk> {
        if !(8_000..=192_000).contains(&rate) {
            return None;
        }
        let rate = rate as f64;
        let room = ((FURTHEST * rate) as usize + 4).next_power_of_two();
        Some(Desk {
            rate,
            knobs: std::array::from_fn(|_| AtomicU32::new(0)),
            inside: Mutex::new(Inside {
                loops: std::array::from_fn(|_| Vec::new()),
                faders: [0.0; LOOPS],
                tone: 0.0,
                pitch: 0.0,
                late: 0.0,
                band: 0.0,
                hum: 0.0,
                walls: [Wall::default(); 2],
                past: vec![0.0; room],
                head: 0,
            }),
        })
    }

    /// Puts a loop of 44,100 samples a second under a fader. An empty one takes the old one away.
    pub fn load(&self, which: usize, sound: &[f32]) -> bool {
        if which >= LOOPS || sound.iter().any(|v| !v.is_finite()) {
            return false;
        }
        let new = sound.to_vec();
        let old = match self.inside.lock() {
            Ok(mut inside) => std::mem::replace(&mut inside.loops[which], new),
            Err(_) => return false,
        };
        drop(old); // given back after the lock, so the sound does not wait for it
        true
    }

    /// Any thread, any time. The sound glides there. False, and nothing changes, when a value is not a number.
    pub fn turn(&self, to: &Knobs) -> bool {
        let all = to.all();
        if all.iter().any(|v| !v.is_finite()) {
            return false;
        }
        self.knobs.iter().zip(all).for_each(|(knob, v)| knob.store(v.to_bits(), Relaxed));
        true
    }

    /// Fills `out` with left, right, left, right. `at` is the clock in frames of `rate`: whoever gives the same clock hears
    /// the same music. False, with silence, while a loop is being put in.
    pub fn render(&self, at: i64, out: &mut [f32]) -> bool {
        let Ok(mut inside) = self.inside.try_lock() else {
            out.fill(0.0);
            return false;
        };
        let k: [f64; KNOBS] = std::array::from_fn(|i| f32::from_bits(self.knobs[i].load(Relaxed)) as f64);
        inside.render(self.rate, &k, at, out);
        true
    }
}

impl Inside {
    fn render(&mut self, rate: f64, k: &[f64; KNOBS], at: i64, out: &mut [f32]) {
        let (quick, slow) = (glide(0.008, rate), glide(0.06, rate));
        let split = 1.0 - exp(-2.0 * PI * SPLIT / rate);
        let tone = k[LOOPS].clamp(-1.0, 1.0);
        // The filter closes from 16 kHz to 60 Hz on one side and opens from 20 Hz to 6 kHz on the other.
        let hertz = if tone < 0.0 { 16_000.0 * exp(5.586 * tone) } else { 20.0 * exp(5.704 * tone) };
        let pitch = 2.0 * sin(PI * (hertz / rate).min(0.16));
        let late = (k[LOOPS + 1] + (k[LOOPS + 3] - k[LOOPS + 2]) / SOUND).clamp(-FURTHEST, FURTHEST);
        let step = RATE as f64 / rate;
        let mask = self.past.len() - 1;
        let Inside { loops, faders, past, .. } = self;

        for (i, out) in out.chunks_mut(2).enumerate() {
            let when = at.wrapping_add(i as i64) as f64 * step;
            let mut sum = 0.0;
            for v in 0..LOOPS {
                let to = k[v].clamp(0.0, 1.0);
                faders[v] += (to - faders[v]) * quick;
                if faders[v] > 1e-5 && !loops[v].is_empty() {
                    sum += read(&loops[v], when) * faders[v];
                }
            }

            self.tone += (tone - self.tone) * quick;
            self.pitch += (pitch - self.pitch) * quick;
            // A tiny push keeps the filters away from numbers so small that the processor slows down on them.
            self.hum += self.pitch * self.band + 1e-18;
            let high = sum - self.hum - 0.8 * self.band;
            self.band += self.pitch * high;
            let some = (self.tone.abs() * 8.0).min(1.0);
            let sum = sum + (if self.tone < 0.0 { self.hum } else { high } - sum) * some;

            self.head = (self.head + 1) & mask;
            past[self.head] = sum;
            self.late += (late - self.late) * slow;
            let back = |far: f64| {
                let whole = far as usize;
                let (a, b) = (past[self.head.wrapping_sub(whole) & mask], past[self.head.wrapping_sub(whole + 1) & mask]);
                a + (b - a) * (far - whole as f64)
            };
            let left = back((-self.late).max(0.0) * rate);
            let right = back(self.late.max(0.0) * rate);
            let (low_left, left) = self.walls[0].split(left, split);
            let (low_right, right) = self.walls[1].split(right, split);
            let low = (low_left + low_right) * 0.5;
            out[0] = tanh((low + left * 0.75 + right * 0.25) * 0.8) as f32;
            if let Some(other) = out.get_mut(1) {
                *other = tanh((low + right * 0.75 + left * 0.25) * 0.8) as f32;
            }
        }
    }
}

/// A loop between its samples, on a curve through the four around.
#[inline(always)]
fn read(d: &[f32], when: f64) -> f64 {
    let whole = when.floor();
    let t = when - whole;
    let n = d.len();
    let i = (whole as i64).rem_euclid(n as i64) as usize;
    let after = |i: usize| if i + 1 == n { 0 } else { i + 1 };
    let (i1, i2) = (after(i), after(after(i)));
    let i0 = if i == 0 { n - 1 } else { i - 1 };
    let (a, b, c, e) = (d[i0] as f64, d[i] as f64, d[i1] as f64, d[i2] as f64);
    if t == 0.0 {
        return b;
    }
    let (p, q) = (a - 2.5 * b + 2.0 * c - 0.5 * e, 0.5 * (e - a) + 1.5 * (b - c));
    ((q * t + p) * t + 0.5 * (c - a)) * t + b
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::dice::Dice;

    fn hum(hertz: f64) -> Vec<f32> {
        (0..RATE).map(|i| (0.5 * (i as f64 * hertz / RATE as f64 * 2.0 * PI).sin()) as f32).collect()
    }
    fn power(d: &[f32]) -> f64 {
        d.iter().map(|v| (*v as f64).powi(2)).sum::<f64>() / d.len() as f64
    }
    fn first(up: f32) -> Knobs {
        let mut k = Knobs::default();
        k.faders[0] = up;
        k
    }
    /// The second second, when everything has glided to its place.
    fn settled(desk: &Desk, k: &Knobs) -> Vec<f32> {
        assert!(desk.turn(k));
        let mut out = vec![0.0; RATE * 2];
        desk.render(0, &mut out);
        desk.render(RATE as i64, &mut out);
        out
    }

    #[test]
    fn half_a_wave_late_the_bass_is_gone() {
        let desk = Desk::new(RATE as u32).unwrap();
        desk.load(0, &hum(49.0));
        let together = power(&settled(&desk, &first(1.0)));
        let quiet = power(&settled(&desk, &Knobs { delay: 0.5 / 49.0, ..first(1.0) }));
        let walked = power(&settled(&desk, &Knobs { left: 20.0, right: 23.5, ..first(1.0) }));
        let whole = power(&settled(&desk, &Knobs { delay: 1.0 / 49.0, ..first(1.0) }));
        assert!(quiet < together * 0.05 && walked < together * 0.05, "{together} {quiet} {walked}");
        assert!(whole > together * 0.8, "{together} {whole}");
    }

    #[test]
    fn a_fader_does_not_click() {
        let desk = Desk::new(48_000).unwrap();
        desk.load(0, &vec![0.5; 1000]);
        let mut out = vec![0.0; 2048];
        let mut last = 0.0f32;
        for turn in 0..40 {
            desk.turn(&first((turn % 2) as f32));
            desk.render(turn * 1024, &mut out);
            for v in out.iter().step_by(2) {
                assert!((v - last).abs() < 0.01, "{last} {v}");
                last = *v;
            }
        }
    }

    #[test]
    fn the_filter_takes_the_right_side() {
        for (tone, hertz) in [(-1.0, 4000.0), (1.0, 60.0)] {
            let desk = Desk::new(48_000).unwrap();
            desk.load(0, &hum(hertz));
            let open = power(&settled(&desk, &first(1.0)));
            let shut = power(&settled(&desk, &Knobs { tone, ..first(1.0) }));
            assert!(shut < open * 0.01, "{tone}: {open} {shut}");
        }
    }

    #[test]
    fn the_same_clock_gives_the_same_music() {
        let make = || {
            let desk = Desk::new(48_000).unwrap();
            desk.load(0, &hum(210.0));
            desk
        };
        let (a, b) = (make(), make());
        let mut one = vec![0.0; 9600];
        a.turn(&first(1.0));
        b.turn(&first(1.0));
        a.render(-700, &mut one);
        let mut many = vec![0.0; 9600];
        for (i, part) in many.chunks_mut(600).enumerate() {
            b.render(-700 + i as i64 * 300, part);
        }
        assert_eq!(one, many);
    }

    /// Ten minutes of somebody who turns everything at once, wrong values among them.
    #[test]
    fn wild_hands_never_break_it() {
        let desk = Desk::new(48_000).unwrap();
        let mut dice = Dice::new(7);
        for which in 0..LOOPS {
            desk.load(which, &(0..5000).map(|_| dice.unit() as f32 * 2.0 - 1.0).collect::<Vec<_>>());
        }
        let mut out = vec![0.0; 2048];
        for block in 0..28_000i64 {
            let mut any = |far: f64| ((dice.unit() - 0.5) * far) as f32;
            let k =
                Knobs { faders: std::array::from_fn(|_| any(4.0)), tone: any(4.0), delay: any(2.0), left: any(900.0), right: any(900.0) };
            assert!(desk.turn(&k));
            assert!(!desk.turn(&Knobs { tone: f32::NAN, ..k }));
            assert!(desk.render(block * 1024, &mut out));
            assert!(out.iter().all(|v| v.abs() <= 1.0), "block {block}");
        }
    }

    #[test]
    fn refuses_what_it_cannot_use() {
        assert!(Desk::new(0).is_none() && Desk::new(1_000_000).is_none());
        let desk = Desk::new(48_000).unwrap();
        assert!(!desk.load(8, &[0.0]) && !desk.load(0, &[f32::INFINITY]));
        let mut out = [1.0; 7];
        assert!(desk.render(i64::MAX, &mut out) && out.iter().all(|v| v.abs() < 1e-6));
    }
}
