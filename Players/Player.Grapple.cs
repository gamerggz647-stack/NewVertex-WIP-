// Hooks and gas. WASD chooses where the gas pushes; the rope does the rest.
// The rope only ever gets shorter: it takes up slack and never lets you farther out.
public partial class Player
{
    public bool Fire(int i, World w, Vector3 eye, Vector3 aim)
    {
        if (w.Raycast(eye, aim, HookRange) is not float t) return false;
        var h = Hooks[i];
        h.Active = true; h.Anchor = eye + aim * t; h.Travel = 0;
        return true;
    }

    // W = where you look, S = straight up, A/D = sideways. Zero = no key.
    Vector3 ThrustInput(Vector3 look, Vector3 right)
    {
        var dir = right * Axis(Keys.D, Keys.A);
        if (Down(Keys.W)) dir += look;
        if (Down(Keys.S)) dir += Vector3.Up;
        return dir.LengthSquared() > .0001f ? Vector3.Normalize(dir) : Vector3.Zero;
    }

    // Returns true while gas is pushing.
    bool UpdateGrapple(Vector3 dir, bool gasOpen, float dt)
    {

        var towardAnchors = Vector3.Zero;
        foreach (var h in Hooks)
        {
            if (!h.Active) continue;
            var d = h.Anchor - Center;
            if (h.Travel < 1) FlyHook(h, d.Length(), dt);
            else if (d.LengthSquared() > 4) towardAnchors += Vector3.Normalize(d);
        }
        if (WallNormal != Vector3.Zero){
            float into = Vector3.Dot(dir, WallNormal);
            if (into < 0)
            {
                dir = dir - (WallNormal * into);
            }
            if (into <= 0){
                dir = Vector3.Zero;
            }
        }

        // Shift with no direction reels you in
        if (dir == Vector3.Zero && towardAnchors.LengthSquared() > .0001f)
            dir = Vector3.Normalize(towardAnchors);

        bool thrusting = gasOpen && Gas > 0 && dir != Vector3.Zero;
        if (thrusting)
        {
            Thrust(dir, dt);                // once per frame, not once per hook
            Gas -= ThrustCost * dt;
        }

        foreach (var h in Hooks)
            if (h.Attached) ConstrainRope(h);
        return thrusting;
    }

    void FlyHook(Hook h, float dist, float dt)
    {
        h.Travel += dt * HookSpeed / MathF.Max(dist, 1);
        if (h.Travel < 1) return;
        Sound(Sfx.Attach);
        h.Length = dist; Impact = -10;

        if (Grounded) Vel.Y = MathF.Max(Vel.Y, 6);
    }

    // First turn the velocity toward dir (keeping speed), then push along dir.
    void Thrust(Vector3 dir, float dt)
    {
        float speed = Vel.Length();
        if (speed > 1)
            Vel = Vector3.Normalize(Vel / speed + dir * (SteerRate * dt)) * speed;
        float push = Vector3.Dot(Vel, dir) < 0 ? ThrustAccel * BrakeBoost : ThrustAccel;
        Vel += dir * push * dt;
    }

    // Turns outward speed into swinging speed.
    void ConstrainRope(Hook h)
    {
        var d = h.Anchor - Center;
        float dist = d.Length();
        if (dist < 2) return;
        if (dist < h.Length - .01f) h.Length = dist;                    // take up slack (ignore tiny wobble)
        d /= dist;
        float radial = Vector3.Dot(Vel, d);                             // + toward anchor, - away
        if (radial >= 0) return;
        float keep = Vel.Length();
        float away = -radial / keep;                                    // 1 = flying straight away
        Vel -= d * radial;
        if (Vel.LengthSquared() > .0001f)
            Vel = Vector3.Normalize(Vel) * MathHelper.Lerp(keep, Vel.Length(), away * away * away * away);
    }

    // Straight per-frame steps drift outside the circle, so slide back after moving.
    void HoldRopes(World w, float dt)
    {
        float fall = -Vel.Y;
        float time = 4f;
        dt = time;
        int steps = 1 + (int)(Vel.Length() * dt / .25f);
        ledge = float.MinValue;
        foreach (var h in Hooks)
        {
            if (!h.Attached) continue;
            var d = h.Anchor - Center;
            float dist = d.Length();
            if (dist < 2 || dist <= h.Length) continue;
            var back = d / dist * (dist - h.Length);
            Move(w, 0, back.X, false); Move(w, 2, back.Z, false); Move(w, 1, back.Y, false);
        }

    }
}
