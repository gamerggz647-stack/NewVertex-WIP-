public class Game1 : Game
{
    readonly World world = new();
    readonly Player player = new();
    readonly CameraRig cam = new();
    readonly Input input = new();
    AudioSystem audio;
    Renderer renderer;
    Hud hud;
    bool captured = true, wasLive;
    int frame;

    public Game1()
    {
        _ = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 1280, PreferredBackBufferHeight = 720, PreferMultiSampling = true };
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 120);
    }

    protected override void LoadContent()
    {
        renderer = new(GraphicsDevice, world);
        hud = new(GraphicsDevice);
        audio = new();
        player.Sound = audio.Play;
        cam.Update(player, world, .01f);
    }

    protected override void Update(GameTime time)
    {
        input.Poll();
        float dt = (float)time.ElapsedGameTime.TotalSeconds;
        if (input.Pressed(Keys.Escape)) Exit();
        if (input.Pressed(Keys.Tab)) captured = !captured;
        bool live = IsActive && captured;
        IsMouseVisible = !live;

        if (live)
        {
            Look();
            if (input.Pressed(Keys.V)) cam.Mode = (cam.Mode + 1) % 3;
            if (input.Pressed(Keys.X)) cam.Shoulder *= -1;
            if (wasLive)
            {
                HookInput(0, input.Mouse.LeftButton, input.OldMouse.LeftButton);
                HookInput(1, input.Mouse.RightButton, input.OldMouse.RightButton);
            }
            player.Update(world, input, cam.Look, dt);
            cam.Update(player, world, dt);
        }
        audio.SetWind(live ? player.Vel.Length() : 0);

        if (++frame % 12 == 0)
            Window.Title = $"Speed {player.Vel.Length():0.0} m/s | {new[] { "First person", "Shoulder", "Action" }[cam.Mode]}"
                + (player.Sliding ? " | SLIDE" : player.WallRunning ? " | WALL RUN" : "");

        wasLive = live;
        base.Update(time);
    }

    void Look()
    {
        int cx = GraphicsDevice.Viewport.Width / 2, cy = GraphicsDevice.Viewport.Height / 2;
        if (wasLive)
        {
            cam.Yaw -= (input.Mouse.X - cx) * .0022f;
            cam.Pitch = MathHelper.Clamp(cam.Pitch - (input.Mouse.Y - cy) * .0022f, -1.5f, 1.5f);
        }
        Mouse.SetPosition(cx, cy);
    }

    void HookInput(int i, ButtonState now, ButtonState before)
    {
        if (now == ButtonState.Released) player.Hooks[i].Active = false;
        else if (before == ButtonState.Released)
        {
            // left/right hooks aim slightly apart, falling back to the crosshair
            var side = Vector3.Transform(cam.Look, Matrix.CreateRotationY(i == 0 ? .04f : -.04f));
            if (player.Fire(i, world, cam.Position, side) || player.Fire(i, world, cam.Position, cam.Look))
                audio.Play(Sfx.Hook);
        }
    }

    protected override void Draw(GameTime time)
    {
        renderer.Draw(player, cam);
        hud.Draw(player, world, cam);
        base.Draw(time);
    }
}
