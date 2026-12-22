public partial class Player
{
    void UpdateSlide(World w, float speed)
    {
        // SLIDING
        if (Down(Keys.LeftControl) || Down(Keys.C)) Crouched = true;
        else if (Crouched && !w.Hits(Box(Pos, 1.8f))) Crouched = false;
        Height = Crouched ? 1 : 1.8f;

        if (Crouched && Grounded && !Sliding && speed > 10.5f && slideCooldown <= 0)
        {
            Sliding = true; slideCooldown = 1;


        }
        if (!Crouched || !Grounded || speed < 4) Sliding = false;
    }

    void UpdateJumps(World w, Vector3 wish, float speed)
    {
        // Ground jump, wall jump, and three buffered air jumps
        WallNormal = Vector3.Zero;
        if (!Grounded)
            foreach (var n in Normals)
                if (w.Hits(Box(Pos - n * .12f + Vector3.Up * .3f, Height - .5f))) { WallNormal = n; break; }

        if (buffer > 0)
        {
            if (coyote > 0) Jump(JumpPower);
            else if (WallNormal != Vector3.Zero)
            {
                Vel += WallNormal * 10; Jump(JumpPower);
                airJumpsRemaining = Math.Min(airJumpsRemaining + 1, AirJumpCapacity);
                wallTime = 0;
                WallNormal = Vector3.Zero;
            }
            else if (airJumpsRemaining > 0)
            {
                airJumpsRemaining--; Jump(AirJumpPower);
                if (wish != Vector3.Zero)
                {
                    var v = wish * MathF.Max(speed, Run);
                    Vel.X = v.X; Vel.Z = v.Z;
                }
            }
        }
        if (jumping && !(HoldToJumpHigher ? Down(Keys.Space) : Pressed(Keys.Space)) && Vel.Y > 0) { Vel.Y *= .5f; jumping = false; }
    }

    void UpdateMovement(Vector3 wish, bool hooked, float dt)
    {
        // Ground / slide / air movement
        if (Sliding) { Friction(.6f, dt); Accelerate(wish, 6, 1.5f, dt); }
        else if (Grounded && !hooked)
        {
            Friction(9, dt);
            Accelerate(wish, Crouched ? Crouch : Down(Keys.LeftShift) ? Sprint : Run, 12, dt);
        }
        else
        {
            Accelerate(wish, 5, 3, dt);
            if (hooked) Vel += wish * 14 * dt;   // swing control
        }
    }

    void ApplyGas(Vector3 gasDirection)
    {
        if (gasDirection.LengthSquared() > 0.0001f && Gas >= 15)
        {
            gasDirection.Normalize();
            Gas -= 15;
            Sound(Sfx.Gas);
            Vel = gasDirection * (Vel.Length() + GasBoost);
            jumping = false; Impact = -15;
        }
    }

    void ApplyGravity(float speed, bool hooked, bool reeling, float dt)
    {
        // Wall run / gravity. Entering a wall run grants one charge, not one every frame.
        bool wasWallRunning = WallRunning;
        WallRunning = WallNormal != Vector3.Zero && Down(Keys.W) && speed > 5 && Vel.Y < 3 && wallTime < 1.6f && !hooked;
        if (WallRunning)
        {
            wallTime += dt;
            Vel.Y = MathF.Max(Vel.Y - 6 * dt, -2);
            if (!wasWallRunning)
                airJumpsRemaining = Math.Min(airJumpsRemaining + 1, AirJumpCapacity);
        }
        else Vel.Y -= Gravity * (reeling ? .4f : 1) * dt;
    }

    void ApplySoftCap(float speedBefore)
    {
        float speedAfter = Vel.Length();
        float gain = speedAfter - speedBefore;
        if (gain > 0 && speedBefore > Soft_Cap_Start)
        {
            float factor = MathF.Pow(0.5f, (speedBefore - Soft_Cap_Start) / halfStep);
            float newSpeed = speedBefore + gain * factor;
            Vel = Vector3.Normalize(Vel) * newSpeed;
        }
    }

    void Jump(float power)
    {
        Vel.Y = power; buffer = coyote = 0;
        Grounded = Sliding = false; jumping = true;
        Sound(Sfx.Jump);
    }

    void Friction(float amount, float dt)
    {
        float s = MathF.Sqrt(Vel.X * Vel.X + Vel.Z * Vel.Z);
        if (s < .01f) return;
        float k = MathF.Max(s - MathF.Max(s, 4) * amount * dt, 0) / s;
        Vel.X *= k; Vel.Z *= k;
    }

    // Quake-style acceleration: keeps momentum, allows air strafing
    void Accelerate(Vector3 wish, float speed, float accel, float dt)
    {
        float add = speed - Vector3.Dot(Vel, wish);
        if (add > 0) Vel += wish * MathF.Min(accel * speed * dt, add);
    }

}
