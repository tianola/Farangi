#ifndef RIM_LATTICE
#define RIM_LATTICE
// Smooth noise from one read: random numbers sit on a small repeating grid, and the card blends between them.
TEXTURE3D(_RimLattice); SAMPLER(sampler_RimLattice);
float RimLattice(float3 p) { float3 i = floor(p), f = p - i; f = f * f * (3. - 2. * f); return SAMPLE_TEXTURE3D_LOD(_RimLattice, sampler_RimLattice, (i + f + .5) / 32., 0).r; }
float AirHash(float3 p) { p = frac(p * .1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
#endif
