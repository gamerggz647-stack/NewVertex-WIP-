public class Hook
{
    public bool Active;
    public Vector3 Anchor;
    public float Length, Travel;
    public bool Attached => Active && Travel >= 1;
}

public partial class Player
{
    static readonly Vector3[] Normals = { Vector3.Right, Vector3.Left, Vector3.Backward, Vector3.Forward };
    public Vector3 Pos = Spawn, Vel, WallNormal;
    public float Height = 1.8f, Gas = 100, Impact;
    public bool Grounded, Sliding, Crouched, WallRunning;
    public int AirJumpsRemaining => airJumpsRemaining;
    public readonly Hook[] Hooks = { new(), new() };
    float coyote, buffer, wallTime, slideCooldown, ledge;
    float forwardTap, backwardTap, leftTap, rightTap;
    int airJumpsRemaining = AirJumpCapacity;
    bool jumping;

    public Vector3 Center => Pos + Vector3.Up * Height / 2;

    public Action<Sfx> Sound = _ => { };
    Input input;
    bool Down(Keys key) => input.Down(key);
    bool Pressed(Keys key) => input.Pressed(key);

    static BoundingBox Box(Vector3 p, float h) =>
        new(new(p.X - Radius, p.Y, p.Z - Radius), new(p.X + Radius, p.Y + h, p.Z + Radius));

    public void Update(World w, Input inp, Vector3 look, float dt)
    {
        input = inp;
        float speedBefore = Vel.Length();
        if (Pressed(Keys.R) || Pos.Y < -20) Respawn();

        var flat = new Vector3(look.X, 0, look.Z);
        if (flat.LengthSquared() > 0.0001f) flat.Normalize();
        else flat = Vector3.Forward;
        var right = Vector3.Cross(flat, Vector3.Up);
        var wish = flat * ((Down(Keys.W) ? 1 : 0) - (Down(Keys.S) ? 1 : 0))
                 + right * ((Down(Keys.D) ? 1 : 0) - (Down(Keys.A) ? 1 : 0));
        if (wish != Vector3.Zero) wish.Normalize();

        bool gasForward = DoubleTapped(Keys.W, ref forwardTap, dt);
        bool gasBackward = DoubleTapped(Keys.S, ref backwardTap, dt);
        bool gasLeft = DoubleTapped(Keys.A, ref leftTap, dt);
        bool gasRight = DoubleTapped(Keys.D, ref rightTap, dt);

        bool hooked = Hooks[0].Attached || Hooks[1].Attached;
        float speed = new Vector2(Vel.X, Vel.Z).Length();
        coyote = Grounded ? .12f : coyote - dt;
        buffer = (Pressed(Keys.Space) ||(Down(Keys.Space) && Grounded)) ? 0.12f : buffer - dt;
        slideCooldown -= dt;

        UpdateSlide(w, speed);
        UpdateJumps(w, wish, speed);
        UpdateMovement(wish, hooked, dt);
        bool reeling = UpdateGrapple(dt);

        var gasDirection = flat * ((gasForward ? 1 : 0) - (gasBackward ? 1 : 0))
                         + right * ((gasRight ? 1 : 0) - (gasLeft ? 1 : 0));
        ApplyGas(gasDirection);
        ApplyGravity(speed, hooked, reeling, dt);
        Gas = MathHelper.Clamp(Gas + (Grounded ? 40 : 6) * dt, 0, 100);
        ApplySoftCap(speedBefore);
        Collide(w, dt);
    }

    void Respawn()
    {
            Pos = Spawn; Vel = Vector3.Zero; Gas = 100;
            airJumpsRemaining = AirJumpCapacity;
            Hooks[0].Active = Hooks[1].Active = false;
            Crouched = Sliding = false;
    }

        bool DoubleTapped(Keys key, ref float timer, float dt)
    {
        timer = MathF.Max(0, timer - dt);
        if (!Pressed(key)) return false;
        bool doubleTap = timer > 0;
        timer = DoubleTapWindow;
        return doubleTap;
    }
}
