//! The seeded `System.Random` of .NET, number for number, so that a tune worked out here is the tune the C# code writes.

pub struct Dice {
    seeds: [i32; 56],
    next: usize,
    nextp: usize,
}

impl Dice {
    pub fn new(seed: i32) -> Self {
        let mut seeds = [0i32; 56];
        let mut mj = 161_803_398 - if seed == i32::MIN { i32::MAX } else { seed.abs() };
        seeds[55] = mj;
        let mut mk = 1;
        let mut ii = 0;
        for _ in 1..55 {
            ii += 21;
            if ii >= 55 {
                ii -= 55;
            }
            seeds[ii] = mk;
            mk = mj.wrapping_sub(mk);
            if mk < 0 {
                mk = mk.wrapping_add(i32::MAX);
            }
            mj = seeds[ii];
        }
        for _ in 1..5 {
            for i in 1..56 {
                let mut n = i + 30;
                if n >= 55 {
                    n -= 55;
                }
                seeds[i] = seeds[i].wrapping_sub(seeds[1 + n]);
                if seeds[i] < 0 {
                    seeds[i] = seeds[i].wrapping_add(i32::MAX);
                }
            }
        }
        Dice { seeds, next: 0, nextp: 21 }
    }

    /// `NextDouble()`: from 0 up to, never at, 1.
    #[inline]
    pub fn unit(&mut self) -> f64 {
        self.next = if self.next + 1 >= 56 { 1 } else { self.next + 1 };
        self.nextp = if self.nextp + 1 >= 56 { 1 } else { self.nextp + 1 };
        let mut v = self.seeds[self.next].wrapping_sub(self.seeds[self.nextp]);
        if v == i32::MAX {
            v -= 1;
        }
        if v < 0 {
            v = v.wrapping_add(i32::MAX);
        }
        self.seeds[self.next] = v;
        v as f64 * (1.0 / i32::MAX as f64)
    }

    /// `Next(max)`: from 0 up to, never at, `max`.
    #[inline]
    pub fn below(&mut self, max: usize) -> usize {
        (self.unit() * max as f64) as usize
    }
}
