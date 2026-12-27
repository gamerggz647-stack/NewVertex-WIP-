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
    public Vector3 RenderPos;       // Pos blended between physics steps, for drawing
    public bool Teleported;
    public float Height = 1.8f, Gas = GasMax, Impact;
    public bool Grounded, Sliding, Crouched, WallRunning;
    public int AirJumpsRemaining => airJumpsRemaining;
    public readonly Hook[] Hooks = { new(), new() };

    float coyote, buffer, wallTime, slideCooldown, landTimer, ledge;
    float forwardTap, backwardTap, leftTap, rightTap;
    int airJumpsRemaining = AirJumpCapacity;
    bool wallRunRefunded;

    public Vector3 Center => Pos + Vector3.Up * Height / 2;
    public Action<Sfx> Sound = _ => { };
    Input input;
    bool Down(Keys key) => input.Down(key);
    bool Pressed(Keys key) => input.Pressed(key);
    int Axis(Keys plus, Keys minus) => (Down(plus) ? 1 : 0) - (Down(minus) ? 1 : 0);

    static BoundingBox Box(Vector3 p, float h) =>
        new(new(p.X - Radius, p.Y, p.Z - Radius), new(p.X + Radius, p.Y + h, p.Z + Radius));

    // Order matters: read input, change velocity, then move and collide.
    public void Update(World w, Input inp, Vector3 look, float dt)
    {
        input = inp;
        if (Pressed(Keys.R) || Pos.Y < -20) Respawn();
        float speedBefore = Vel.Length();

        var flat = new Vector3(look.X, 0, look.Z);
        if (flat.LengthSquared() > 0.0001f) flat.Normalize();
        else flat = Vector3.Forward;
        var right = Vector3.Cross(flat, Vector3.Up);
        var wish = flat * Axis(Keys.W, Keys.S) + right * Axis(Keys.D, Keys.A);
        if (wish != Vector3.Zero) wish.Normalize();

        // check all four every frame so their timers keep ticking
        int dashForward = DoubleTapped(Keys.W, ref forwardTap, dt) ? 1 : 0;
        int dashBack = DoubleTapped(Keys.S, ref backwardTap, dt) ? 1 : 0;
        int dashLeft = DoubleTapped(Keys.A, ref leftTap, dt) ? 1 : 0;
        int dashRight = DoubleTapped(Keys.D, ref rightTap, dt) ? 1 : 0;

        bool hooked = Hooks[0].Attached || Hooks[1].Attached;
        bool gasOpen = hooked && Down(Keys.LeftShift);      // Shift on a hook = gas
        float speed = new Vector2(Vel.X, Vel.Z).Length();

        coyote = Grounded ? CoyoteTime : coyote - dt;
        buffer = Pressed(Keys.Space) || (Down(Keys.Space) && Grounded) ? JumpBuffer : buffer - dt;
        slideCooldown -= dt;
        landTimer -= dt;

        UpdateSlide(w, speed);
        UpdateJumps(w, wish, speed);
        UpdateMovement(wish, hooked, gasOpen && Gas > 0, dt);
        bool thrusting = UpdateGrapple(ThrustInput(look, right), gasOpen, dt);

        ApplyGravity(speed, hooked, thrusting, dt);

        // no air refill while the valve is open, so an empty tank stays empty until you let go
        float regen = Grounded ? GroundRegen : gasOpen ? 0 : AirRegen;
        Gas = MathHelper.Clamp(Gas + regen * dt, 0, GasMax);
        ApplySoftCap(speedBefore);
        Collide(w, dt);
        HoldRopes(w);
    }

    void Respawn()
    {
        Teleported = true;
        Pos = Spawn; Vel = Vector3.Zero; Gas = GasMax; Height = 1.8f;
        airJumpsRemaining = AirJumpCapacity;
        Hooks[0].Active = Hooks[1].Active = false;
        Grounded = Crouched = Sliding = WallRunning = wallRunRefunded = false;
        coyote = buffer = wallTime = slideCooldown = landTimer = Impact = 0;
    }

    bool DoubleTapped(Keys key, ref float timer, float dt)
    {
        timer = MathF.Max(0, timer - dt);
        if (!Pressed(key)) return false;
        bool doubleTap = timer > 0;    // a third tap starts over
        return doubleTap;
    }
}
