
using System;
using Microsoft.Xna.Framework;

public class CameraRig
{
    public int Mode; // 0 first person, 1 action orbit

    public float Yaw, Pitch, Fov = 68, FaceYaw;
    public Vector3 Position;
    public Matrix View;

    float eye = 1.65f, bob, bobAmount, roll, dip, dipVel, shake, time;
    Vector3 pivot;


    public Vector3 Look => new(
        -MathF.Sin(Yaw) * MathF.Cos(Pitch),
        MathF.Sin(Pitch),
        -MathF.Cos(Yaw) * MathF.Cos(Pitch)
    );


    public Vector3 Right => new(
        MathF.Cos(Yaw), 0, -MathF.Sin(Yaw)
    );

    static float Damp(float a, float b, float k, float dt)
        => MathHelper.Lerp(a, b, 1 - MathF.Exp(-k * dt));

    public void Update(Player p, World w, float dt)
    {
        time += dt;

        var look = Look;
        var right = Right;

        float speed = p.Vel.Length();
        float flatSpeed = new Vector2(p.Vel.X, p.Vel.Z).Length();

        if (p.Impact != 0)
        {
            dipVel -= MathF.Max(p.Impact, 0) * .14f;

            if (MathF.Abs(p.Impact) > 9)
                shake = MathF.Abs(p.Impact) * .004f;

            p.Impact = 0;
        }

        dipVel += (-180 * dip - 18 * dipVel) * dt;
        dip += dipVel * dt;

        shake = Damp(shake, 0, 8, dt);

        eye = Damp(
            eye,
            p.Sliding ? .7f : p.Crouched ? .85f : 1.65f,
            14, dt
        );

        bool walking = p.Grounded && !p.Sliding;

        if (walking)
            bob += flatSpeed * dt * .9f;

        bobAmount = Damp(
            bobAmount,
            walking ? MathF.Min(flatSpeed / 13, 1) : 0,
            10, dt
        );

        float targetRoll =
            Vector3.Dot(p.Vel, right) * .003f
            + (p.WallRunning ? Vector3.Dot(p.WallNormal, right) * .18f : 0)
            + (p.Sliding ? .07f : 0);

        roll = Damp(roll, targetRoll, 8, dt);

        Fov = Damp(
            Fov,
            68 + MathHelper.Clamp((speed - 8) * .8f, 0, 28),
            6, dt
        );

        var jitter =
            right * MathF.Sin(time * 71) * shake
            + Vector3.Up * MathF.Cos(time * 89) * shake;

        // FIRST PERSON
        if (Mode == 0)
        {
            Position = p.RenderPos
                + Vector3.Up * (eye + dip + MathF.Sin(bob * 2) * .07f * bobAmount)
                + right * MathF.Cos(bob) * .06f * bobAmount
                + jitter;
        }
        // ACTION ORBIT
        else
        {
            var head = p.RenderPos + Vector3.Up * (eye + .1f);

            pivot = Vector3.Distance(pivot, head) > 5
                ? head
                : Vector3.Lerp(pivot, head, 1 - MathF.Exp(-12 * dt));

            var offset = -look * 7 + Vector3.Up * .8f;

            float length = offset.Length();
            offset /= length;

            if (w.Raycast(pivot, offset, length) is float t)
                length = MathF.Max(t - .3f, .3f);

            Position = pivot + offset * length + jitter;
        }

        var up = Vector3.Transform(
            Vector3.Up,
            Matrix.CreateFromAxisAngle(
                look,
                roll * (Mode == 0 ? 1 : .35f)
            )
        );

        View = Matrix.CreateLookAt(Position, Position + look, up);

        // CHARACTER FACING
        float goal = Mode == 0
            ? Yaw
            : flatSpeed > 1
                ? MathF.Atan2(-p.Vel.X, -p.Vel.Z)
                : FaceYaw;

        FaceYaw += MathHelper.WrapAngle(goal - FaceYaw)
            * (1 - MathF.Exp(-14 * dt));
    }
}
