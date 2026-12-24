using System;

namespace StorybookFarm.Protocol.Sample
{
    // What stops feet and wheels. The server decides with it and the client predicts with it.
    public interface ISolidWorld
    {
        bool Blocked(float x, float z, float radius);

        // Moves as far as the world allows and slides along what is in the way.
        void Walk(float x, float z, float dx, float dz, float radius, out float nextX, out float nextZ);
    }

    // Stand-in until task 1: buildings as boxes, steep ground and water. Trees do not stop anyone.
    public sealed class BoxWorld : ISolidWorld
    {
        public bool Blocked(float x, float z, float radius)
        {
            if (x < LayoutData.MinX || x > LayoutData.MaxX || z < LayoutData.MinZ || z > LayoutData.MaxZ) return true;
            if (Layout.InCity(x, z))
                foreach (var b in LayoutData.Buildings)
                    if (Inside(b, x, z, radius)) return true;
            // East of x -200 the land is flat and dry wherever its height is zero; only the pond is in the way.
            if (x > -200f && Ground.At(x, z) == 0f) return false;
            return Ground.TooSteep(x, z) || Ground.Water(x, z);
        }

        public void Walk(float x, float z, float dx, float dz, float radius, out float nextX, out float nextZ)
        {
            WorldCollision.WalkAroundPond(x, z, dx, dz, out var wantX, out var wantZ);
            // Somebody already inside something may always walk, so nobody is ever locked in.
            if (Blocked(x, z, radius) || !Blocked(wantX, wantZ, radius)) { nextX = wantX; nextZ = wantZ; }
            else if (!Blocked(wantX, z, radius)) { nextX = wantX; nextZ = z; }
            else if (!Blocked(x, wantZ, radius)) { nextX = x; nextZ = wantZ; }
            else { nextX = x; nextZ = z; }
            nextX = Math.Clamp(nextX, LayoutData.MinX, LayoutData.MaxX);
            nextZ = Math.Clamp(nextZ, LayoutData.MinZ, LayoutData.MaxZ);
        }

        private static bool Inside(Building b, float x, float z, float radius) =>
            Math.Abs(x - b.X) < b.HalfX + radius && Math.Abs(z - b.Z) < b.HalfZ + radius;
    }
}
