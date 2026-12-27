public class CameraRig
{
    public int Mode;               // 0 first person, 1 over-shoulder, 2 action orbit
    public float Yaw, Pitch, Shoulder = 1, Fov = 68, FaceYaw;
    public Vector3 Position;
    public Matrix View;
    float eye = 1.65f, bob, bobAmount, roll, dip, dipVel, shake, time;
    Vector3 pivot;

    public Vector3 Look => new(-MathF.Sin(Yaw) * MathF.Cos(Pitch), MathF.Sin(Pitch), -MathF.Cos(Yaw) * MathF.Cos(Pitch));
    public Vector3 Right => new(MathF.Cos(Yaw), 0, -MathF.Sin(Yaw));

    static float Damp(float a, float b, float k, float dt) => MathHelper.Lerp(a, b, 1 - MathF.Exp(-k * dt));

    public void Update(Player p, World w, float dt)
    {
        time += dt;
        var look = Look;
        var right = Right;
        float speed = p.Vel.Length(), flatSpeed = new Vector2(p.Vel.X, p.Vel.Z).Length();

        if (p.Impact != 0)   // positive = landing, negative = kick only
        {
            dipVel -= MathF.Max(p.Impact, 0) * .14f;
            if (MathF.Abs(p.Impact) > 9) shake = MathF.Abs(p.Impact) * .004f;
            p.Impact = 0;
        }
        dipVel += (-180 * dip - 18 * dipVel) * dt;
        dip += dipVel * dt;
        shake = Damp(shake, 0, 8, dt);
        eye = Damp(eye, p.Sliding ? .7f : p.Crouched ? .85f : 1.65f, 14, dt);

        bool walking = p.Grounded && !p.Sliding;
        if (walking) bob += flatSpeed * dt * .9f;
        bobAmount = Damp(bobAmount, walking ? MathF.Min(flatSpeed / 13, 1) : 0, 10, dt);

        float targetRoll = Vector3.Dot(p.Vel, right) * .003f
            + (p.WallRunning ? Vector3.Dot(p.WallNormal, right) * .18f : 0)
            + (p.Sliding ? .07f : 0);
        roll = Damp(roll, targetRoll, 8, dt);
        Fov = Damp(Fov, 68 + MathHelper.Clamp((speed - 8) * .8f, 0, 28), 6, dt);

        var jitter = right * MathF.Sin(time * 71) * shake + Vector3.Up * MathF.Cos(time * 89) * shake;
        if (Mode == 0)
            Position = p.RenderPos + Vector3.Up * (eye + dip + MathF.Sin(bob * 2) * .07f * bobAmount)
                     + right * MathF.Cos(bob) * .06f * bobAmount + jitter;
        else
        {
            var head = p.RenderPos + Vector3.Up * (eye + .1f);
            pivot = Vector3.Distance(pivot, head) > 5 ? head
                  : Vector3.Lerp(pivot, head, 1 - MathF.Exp(-(Mode == 2 ? 12 : 30) * dt));
            var offset = -look * (Mode == 1 ? 3.5f : 7)
                       + (Mode == 1 ? right * Shoulder * 1.1f + Vector3.Up * .2f : Vector3.Up * .8f);
            float length = offset.Length();
            offset /= length;
            if (w.Raycast(pivot, offset, length) is float t) length = MathF.Max(t - .3f, .3f);
            Position = pivot + offset * length + jitter;
        }

        var up = Vector3.Transform(Vector3.Up, Matrix.CreateFromAxisAngle(look, roll * (Mode == 0 ? 1 : .35f)));
        View = Matrix.CreateLookAt(Position, Position + look, up);

        // Character facing: camera in shooter cam, movement direction in orbit cam
        float goal = Mode != 2 ? Yaw : flatSpeed > 1 ? MathF.Atan2(-p.Vel.X, -p.Vel.Z) : FaceYaw;
        FaceYaw += MathHelper.WrapAngle(goal - FaceYaw) * (1 - MathF.Exp(-14 * dt));
    }
}
