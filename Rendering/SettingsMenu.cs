// The TAB menu. Arrows/WASD + Enter, or hover and click (right click steps back).
public class SettingsMenu
{
    record Item(string Name, Func<string> Value, Action<int> Change);

    static readonly string[] Quality = { "OFF", "LOW", "HIGH" }, Scales = { "100%", "75%", "50%" };
    readonly GfxSettings s;
    readonly Item[] items;
    int selected;

    public SettingsMenu(GfxSettings settings)
    {
        s = settings;
        static string OnOff(bool b) => b ? "ON" : "OFF";
        static int Cycle(int value, int step) => (value + step + 3) % 3;
        items =
        [
            new("FULLSCREEN 1920X1080 (F11)", () => OnOff(s.Fullscreen), _ => s.Fullscreen = !s.Fullscreen),
            new("V-SYNC", () => OnOff(s.VSync), _ => s.VSync = !s.VSync),
            new("SUN LIGHTING", () => OnOff(s.SunLight), _ => s.SunLight = !s.SunLight),
            new("SHADOWS", () => Quality[s.Shadows], d => s.Shadows = Cycle(s.Shadows, d)),
            new("TEXTURES", () => OnOff(s.Textures), _ => s.Textures = !s.Textures),
            new("OUTLINES", () => OnOff(s.Outlines), _ => s.Outlines = !s.Outlines),
            new("FOG", () => OnOff(s.Fog), _ => s.Fog = !s.Fog),
            new("ANTI-ALIASING", () => s.Msaa ? "4X" : "OFF", _ => s.Msaa = !s.Msaa),
            new("RENDER SCALE", () => Scales[s.RenderScale], d => s.RenderScale = Cycle(s.RenderScale, d)),
            new("STATS", () => OnOff(s.Stats), _ => s.Stats = !s.Stats),
        ];
    }

    static int Size(Viewport v) => Math.Max(2, v.Height / 360);

    Rectangle Row(Viewport v, int i)
    {
        int size = Size(v), width = 46 * 6 * size, height = 14 * size;
        int top = (v.Height - height * items.Length) / 2;
        return new((v.Width - width) / 2, top + height * i, width, height);
    }

    // Returns true when the window itself has to change (fullscreen or v-sync).
    public bool Update(Input input, Viewport view)
    {
        bool full = s.Fullscreen, vsync = s.VSync;
        int n = items.Length;
        if (input.Tapped(Keys.Up) || input.Tapped(Keys.W)) selected = (selected + n - 1) % n;
        if (input.Tapped(Keys.Down) || input.Tapped(Keys.S)) selected = (selected + 1) % n;
        if (input.Tapped(Keys.Right) || input.Tapped(Keys.D) || input.Tapped(Keys.Enter) || input.Tapped(Keys.Space))
            items[selected].Change(1);
        if (input.Tapped(Keys.Left) || input.Tapped(Keys.A)) items[selected].Change(-1);

        var mouse = input.Mouse;
        var old = input.OldMouse;
        for (int i = 0; i < n; i++)
        {
            if (!Row(view, i).Contains(mouse.Position)) continue;
            if (mouse.Position != old.Position) selected = i;
            if (mouse.LeftButton == ButtonState.Pressed && old.LeftButton == ButtonState.Released)
                items[selected = i].Change(1);
            if (mouse.RightButton == ButtonState.Pressed && old.RightButton == ButtonState.Released)
                items[selected = i].Change(-1);
        }
        return full != s.Fullscreen || vsync != s.VSync;
    }

    public void Draw(SpriteBatch sprites, Texture2D pixel, PixelFont font, Viewport view)
    {
        int size = Size(view);
        var first = Row(view, 0);
        var last = Row(view, items.Length - 1);
        var panel = new Rectangle(first.X - 8 * size, first.Y - 24 * size,
            first.Width + 16 * size, last.Bottom - first.Y + 46 * size);
        sprites.Draw(pixel, view.Bounds, Color.Black * .25f);
        sprites.Draw(pixel, panel, new Color(20, 24, 32) * .92f);
        const string title = "GRAPHICS", hint = "ARROWS/MOUSE: CHANGE    TAB: CLOSE";
        font.Draw(sprites, title, (view.Width - PixelFont.Width(title, size)) / 2, panel.Y + 8 * size, Color.Orange, size);
        font.Draw(sprites, hint, (view.Width - PixelFont.Width(hint, size)) / 2, last.Bottom + 9 * size, Color.Gray, size);
        for (int i = 0; i < items.Length; i++)
        {
            var row = Row(view, i);
            if (i == selected) sprites.Draw(pixel, row, new Color(60, 110, 190));
            int y = row.Y + 3 * size;
            font.Draw(sprites, items[i].Name, row.X + 6 * size, y, Color.White, size);
            var value = items[i].Value();
            font.Draw(sprites, value, row.Right - 6 * size - PixelFont.Width(value, size), y,
                value == "OFF" ? Color.Gray : Color.Lime, size);
        }
    }
}
