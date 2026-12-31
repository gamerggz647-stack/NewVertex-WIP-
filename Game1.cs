using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
public class Game1 : Game
{
    const double Step = 1.0 / 120;       // physics tick, same as before
    static readonly string[] Views = { "FIRST PERSON", "ACTION" };
    readonly GraphicsDeviceManager graphics;
    readonly GfxSettings settings = new();
    readonly SettingsMenu menu;
    readonly World world = new();
    readonly Player player = new();
    readonly CameraRig cam = new();
    readonly Input input = new();
    readonly LanSession lan = new();
    AudioSystem audio;
    Renderer renderer;
    Hud hud;
    readonly ScreenMessage screenMsg = new();
    bool menuOpen, wasLive;
    int skipLook, frames;
    double lag, clock, statsTime, statusTime;
    Vector3 previous;
    string status = "", stats = "";
    SpriteBatch Sprite;


    public Game1()
    {
        Content.RootDirectory = "Content";
        graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 720,
            GraphicsProfile = GraphicsProfile.HiDef,   // float shadow map, 32-bit indices
            SynchronizeWithVerticalRetrace = true,
        };
        IsFixedTimeStep = false;         // draw at the monitor's rate; physics keeps its own 120 Hz
        Window.Title = "NewVertex";
        menu = new(settings);
    }
    protected override void Initialize(){
        screenMsg.Show(
           "WASD: Move | SPACE: Jump | SHIFT: Slide | V: Camera",
            8f
        );
        base.Initialize();
      }

    protected override void LoadContent()
    {
        renderer = new(GraphicsDevice, world, settings);
        hud = new(GraphicsDevice);
        audio = new();
        cam.Update(player, world, .01f);
        player.Sound = audio.Play;
        previous = player.RenderPos = player.Pos;
        Sprite = new SpriteBatch(GraphicsDevice);
        // optional shortcuts: --host, --join, --join 192.168.1.10
        var args = Environment.GetCommandLineArgs();
        int join = Array.IndexOf(args, "--join");
        if (args.Contains("--host")) lan.Host();
        else if (join >= 0) lan.Join(join + 1 < args.Length ? args[join + 1] : null);


    }

    protected override void Update(GameTime time)

    {

        input.Poll();
        double dt = time.ElapsedGameTime.TotalSeconds;
        if (input.Tapped(Keys.Escape)) { if (menuOpen) menuOpen = false; else Exit(); }
        else if (input.Tapped(Keys.Tab)) menuOpen = !menuOpen;
        screenMsg.Update((float)(dt));

        if (input.Tapped(Keys.F11))
        {
            settings.Fullscreen = !settings.Fullscreen;
            ApplyDisplay();
        }
        else if (menuOpen && IsActive && menu.Update(input, GraphicsDevice.Viewport)) ApplyDisplay();

        bool live = IsActive && !menuOpen;
        IsMouseVisible = !live;

        if (live)
        {
            if (!wasLive) input.Consume();           // drop presses made in the menu
            Look();
            if (input.Tapped(Keys.V))
            {
                cam.Mode = cam.Mode == 0 ? 1 : 0;
            }

            if (input.Tapped(Keys.H)) lan.Host();
            if (input.Tapped(Keys.J)) lan.Join();

            if (wasLive)
            {
                HookInput(0, input.Mouse.LeftButton, input.OldMouse.LeftButton);
                HookInput(1, input.Mouse.RightButton, input.OldMouse.RightButton);
            }

            lag = Math.Min(lag + dt, .1);            // after a hitch, don't try to catch up forever
            while (lag >= Step)
            {
                previous = player.Pos;
                player.Update(world, input, cam.Look, (float)Step);
                input.Consume();
                if (player.Teleported) { player.Teleported = false; previous = player.Pos; }
                lag -= Step;
            }
            Vector3 cameraFlatForward = new Vector3(cam.Look.X, 0f, cam.Look.Y);

            // blend the last two physics states so motion is smooth at any refresh rate
            player.RenderPos = Vector3.Lerp(previous, player.Pos, (float)(lag / Step));
            cam.Update(player, world, (float)Math.Min(dt, 1.0 / 30));
        }
        // outside "live", so the connection stays up in the menu and in an unfocused window
        lan.Update(MyState(), (float)Math.Min(dt, .25));

        audio.SetWind(live ? player.Vel.Length() : 0);

        statusTime -= dt;
        if (statusTime <= 0)
        {
            statusTime = .1;
            status = $"{player.Vel.Length():0} M/S  {Views[cam.Mode]}"
                + (player.Sliding ? "  SLIDE" : player.WallRunning ? "  WALL RUN" : "")
                + "  " + lan.Status;
        }

        wasLive = live;
        base.Update(time);
    }


    PlayerState MyState() => new()
    {
        Pos = player.RenderPos,
        Vel = player.Vel,
        Yaw = cam.FaceYaw,
        Height = player.Height,
        Sliding = player.Sliding,
        Left = State(player.Hooks[0]),
        Right = State(player.Hooks[1]),
    };


    static HookState State(Hook h) => new() { Active = h.Active, Anchor = h.Anchor, Travel = h.Travel };

    void ApplyDisplay()
    {
        var screen = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        graphics.IsFullScreen = settings.Fullscreen;
        graphics.PreferredBackBufferWidth = settings.Fullscreen ? Math.Min(1920, screen.Width) : 1280;
        graphics.PreferredBackBufferHeight = settings.Fullscreen ? Math.Min(1080, screen.Height) : 720;
        graphics.SynchronizeWithVerticalRetrace = settings.VSync;
        graphics.ApplyChanges();
        skipLook = 5;                    // the window moves: ignore mouse jumps for a few frames
    }

    void Look()
    {
        int cx = Window.ClientBounds.Width / 2, cy = Window.ClientBounds.Height / 2;
        if (wasLive && skipLook == 0)
        {
            cam.Yaw -= (input.Mouse.X - cx) * .0022f;
            cam.Pitch = MathHelper.Clamp(cam.Pitch - (input.Mouse.Y - cy) * .0022f, -1.5f, 1.5f);
        }
        if (skipLook > 0) skipLook--;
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
        clock += time.ElapsedGameTime.TotalSeconds;
        frames++;
        if (clock - statsTime >= .5)
        {
            stats = $"{frames / (clock - statsTime):0} FPS  {renderer.DrawCalls} DRAWS  {renderer.Triangles} TRIS  "
                  + $"CHUNKS {renderer.ChunksDrawn}/{renderer.ChunkCount}";
            statsTime = clock;
            frames = 0;
        }
        renderer.Draw(player, cam, lan.Players.Values);
        var text = clock < 10 && !lan.Active ? "WASD:MOVE  SPACE:JUMP  SHIFT:ACCELERATION C:SLIDE  V:CAMERA" : status;
        hud.Draw(player, world, cam, clock, text, settings.Stats ? stats : null, menuOpen ? menu : null);
        base.Draw(time);
    }

}
