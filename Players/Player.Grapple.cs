public partial class Player
{
    public bool Fire(int i, World w, Vector3 eye, Vector3 aim)
    {
        if (w.Raycast(eye, aim, 250) is not float t) return false;
        var h = Hooks[i];
        h.Active = true; h.Anchor = eye + aim * t; h.Travel = 0;
        return true;
    }

    bool UpdateGrapple(float dt)
    {
        // Grapple: rope constraint + pull, gas reel
        bool reeling = false;
        foreach (var h in Hooks)
        {
            if (!h.Active) continue;
            var d = h.Anchor - Center;
            float dist = d.Length();
            if (h.Travel < 1)
            {
                h.Travel += dt * 200 / MathF.Max(dist, 1);
                if (h.Travel >= 1)
                {
                    Sound(Sfx.Attach);
                    h.Length = dist; jumping = false; Impact = -10;
                    airJumpsRemaining = Math.Min(airJumpsRemaining + 1, AirJumpCapacity);
                    if (Grounded) Vel.Y = MathF.Max(Vel.Y, 6);
                }
                continue;
            }
            if (dist < 2) continue;
            d /= dist;
            float radial = Vector3.Dot(Vel, d);
            if (dist >= h.Length && radial < 0)
            {
                float keep = Vel.Length();
                float away = -radial / keep;   // 1 = flying straight away
                Vel -= d * radial;
                if (Vel.LengthSquared() > 0.0001f)
                    Vel = Vector3.Normalize(Vel) * MathHelper.Lerp(keep, Vel.Length(), away * away * away * away);
            }
            h.Length = MathF.Min(h.Length, dist);
            bool reel = Down(Keys.LeftShift) && Gas > 0;
            Vel += d * (reel ? 45 : 0) * dt;
            if (reel) { Gas -= 8 * dt; reeling = true; }
        }

        return reeling;
    }

}
