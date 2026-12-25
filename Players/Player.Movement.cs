public partial class Player
{
    void UpdateSlide(World w, float speed)
    {
        if (Down(Keys.LeftControl) || Down(Keys.C)) Crouched = true;
        else if (Crouched && !w.Hits(Box(Pos, 1.8f))) Crouched = false;
        Height = Crouched ? 1 : 1.8f;
        if (Crouched && Grounded && !Sliding && speed > SlideStartSpeed && slideCooldown <= 0)
        {
            Sliding = true; slideCooldown = 1;
            // small kick; the limit stops slide-hopping from building endless speed
            if (speed < SlideBoostBelow) Vel += new Vector3(Vel.X, 0, Vel.Z) / speed * SlideBoost;
        }
        if (!Crouched || !Grounded || speed < 4) Sliding = false;
    }

    // Ground jump, wall jump, and buffered air jumps
    void UpdateJumps(World w, Vector3 wish, float speed)
    {
        WallNormal = Vector3.Zero;
        if (!Grounded)
            foreach (var n in Normals)
                if (w.Hits(Box(Pos - n * .12f + Vector3.Up * .3f, Height - .5f))) { WallNormal = n; break; }

        if (buffer <= 0) return;
        if (coyote > 0) Jump(JumpPower);
        else if (WallNormal != Vector3.Zero)
        {
            Vel += WallNormal * 10; Jump(JumpPower);
            airJumpsRemaining = Math.Min(airJumpsRemaining + 1, AirJumpCapacity);
            wallTime = 0; wallRunRefunded = false;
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

    // Ground / slide / air movement
    void UpdateMovement(Vector3 wish, bool hooked, bool gassing, float dt)
    {
        if (Sliding) { Friction(.6f, dt); Accelerate(wish, 6, 1.5f, dt); }
        else if (Grounded && !hooked)
        {
            // no friction right after landing, so a slightly late jump keeps its momentum
            if (landTimer <= 0) Friction(9, dt);
            Accelerate(wish, Crouched ? Crouch : Down(Keys.LeftShift) ? Sprint : Run, 12, dt);
        }
        else if (!gassing)      // on gas, WASD steers the thrust instead
        {
            Accelerate(wish, 5, 3, dt);
            if (hooked) Vel += wish * SwingControl * dt;
        }
    }



    void ApplyGravity(float speed, bool hooked, bool thrusting, float dt)
    {
        WallRunning = WallNormal != Vector3.Zero && Down(Keys.W) && speed > 5 &&
                      Vel.Y < 3 && wallTime < WallRunTime && !hooked;
        if (WallRunning)
        {
            wallTime += dt;
            Vel.Y = MathF.Max(Vel.Y - 6 * dt, -2);
            // one air jump back per wall, not one every time you re-tap W
            if (!wallRunRefunded)
            {
                airJumpsRemaining = Math.Min(airJumpsRemaining + 1, AirJumpCapacity);
                wallRunRefunded = true;
            }
        }
        else Vel.Y -= Gravity * (thrusting ? ThrustGravity : 1) * dt;
    }

    void ApplySoftCap(float speedBefore)
    {
        float gain = Vel.Length() - speedBefore;
        if (gain > 0 && speedBefore > SoftCapStart)
        {
            float factor = MathF.Pow(0.5f, (speedBefore - SoftCapStart) / SoftCapHalfStep);
            Vel = Vector3.Normalize(Vel) * (speedBefore + gain * factor);
        }
    }

    void Jump(float power)
    {
        Vel.Y = power; buffer = coyote = 0;
        Grounded = Sliding = false;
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
