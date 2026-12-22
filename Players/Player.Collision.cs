public partial class Player
{
    void Collide(World w, float dt)
    {
        // Collide (substepped so high speeds don't tunnel)
        bool wasGrounded = Grounded;
        float fall = -Vel.Y;
        Grounded = false; ledge = float.MinValue;
        int steps = 1 + (int)(Vel.Length() * dt / .25f);
        for (int i = 0; i < steps; i++)
        {
            if (Move(w, 0, Vel.X * dt / steps)) Vel.X = 0;
            if (Move(w, 2, Vel.Z * dt / steps)) Vel.Z = 0;
            if (Move(w, 1, Vel.Y * dt / steps)) { if (Vel.Y < 0) Grounded = true; Vel.Y = 0; }
        }
        if (Grounded)
        {
            airJumpsRemaining = AirJumpCapacity; wallTime = 0; jumping = false;
            if (!wasGrounded) { Impact = fall; if (fall > 6) Sound(Sfx.Land); }
        }
        // Mantle low ledges
        else if (Down(Keys.W) && ledge > Pos.Y && ledge - Pos.Y < 1.6f) Vel.Y = MathF.Max(Vel.Y, 7.5f);
    }

    bool Move(World w, int axis, float d)
    {
        if (d == 0) return false;
        if (axis == 0) Pos.X += d; else if (axis == 1) Pos.Y += d; else Pos.Z += d;
        bool hit = false;
        foreach (var b in w.Near(Box(Pos, Height)))
        {
            if (!World.Overlap(Box(Pos, Height), b)) continue;
            hit = true;
            if (axis == 0) Pos.X = d > 0 ? b.Min.X - Radius - Skin : b.Max.X + Radius + Skin;
            else if (axis == 1) Pos.Y = d > 0 ? b.Min.Y - Height - Skin : b.Max.Y + Skin;
            else Pos.Z = d > 0 ? b.Min.Z - Radius - Skin : b.Max.Z + Radius + Skin;
            if (axis != 1) ledge = MathF.Max(ledge, b.Max.Y);
        }
        return hit;
    }
}
