public class Hud
{
    readonly GraphicsDevice device;
    readonly SpriteBatch sprites;
    readonly Texture2D pixel;
    readonly PixelFont font;
    readonly float[] noise = new float[1024];

    public Hud(GraphicsDevice d)
    {
        device = d;
        sprites = new(d);
        font = new(d);
        pixel = new(d, 1, 1);
        pixel.SetData(new[] { Color.White });
        var rng = new Random(1);
        for (int i = 0; i < noise.Length; i++) noise[i] = rng.NextSingle();
    }

    void Rect(float x, float y, float width, float height, Color c) =>
        sprites.Draw(pixel, new Rectangle((int)x, (int)y, (int)width, (int)height), c);

    public void Draw(Player player, World world, CameraRig cam, double time, string status, string stats, SettingsMenu menu)
    {
        int w = device.Viewport.Width, h = device.Viewport.Height;
        var mid = new Vector2(w / 2, h / 2);
        float s = h / 720f;                          // same look at 720p and 1080p
        int text = Math.Max(2, h / 360);
        sprites.Begin(samplerState: SamplerState.PointClamp);

        float blur = MathHelper.Clamp((player.Vel.Length() - 18) / 30, 0, .5f);   // speed lines
        if (blur > 0)
        {
            int k = (int)(time * 30) * 127;          // new pattern 30 times a second at any frame rate
            for (int i = 0; i < 40; i++, k += 3)
            {
                float a = noise[k & 1023] * MathHelper.TwoPi;
                var start = mid + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (h * .45f + noise[(k + 1) & 1023] * 200 * s);
                sprites.Draw(pixel, start, null, Color.White * blur, a, Vector2.Zero,
                    new Vector2((60 + noise[(k + 2) & 1023] * 120) * s, 2 * s), SpriteEffects.None, 0);
            }
        }

        if (menu == null)
        {
            bool inRange = world.Raycast(cam.Position, cam.Look, 250) != null;
            Rect(mid.X - 2 * s, mid.Y - 2 * s, 4 * s, 4 * s, inRange ? Color.Lime : Color.White);
            for (int i = 0; i < 2; i++)
                if (player.Hooks[i].Attached) Rect(mid.X + (i == 0 ? -18 : 12) * s, mid.Y - 3 * s, 6 * s, 6 * s, Color.Orange);
        }

        Rect(20 * s, h - 30 * s, 200 * s, 10 * s, Color.Black * .4f);
        Rect(20 * s, h - 30 * s, player.Gas * 2 * s, 10 * s, Color.Cyan);
        Rect(20 * s, h - 48 * s, player.Vel.Length() * 5 * s, 10 * s, Color.Orange);
        for (int i = 0; i < Player.AirJumpCapacity; i++)
            Rect((20 + i * 17) * s, h - 66 * s, 12 * s, 8 * s,
                i < player.AirJumpsRemaining ? Color.Lime : Color.Black * .45f);

        font.Draw(sprites, status, (int)(20 * s), (int)(h - 74 * s) - 8 * text, Color.White, text);
        if (stats != null) font.Draw(sprites, stats, (int)(20 * s), (int)(14 * s), Color.White, text);
        const string hint = "TAB: GRAPHICS MENU";
        if (menu == null)
            font.Draw(sprites, hint, w - PixelFont.Width(hint, text) - (int)(20 * s), h - (int)(20 * s) - 8 * text,
                Color.White * .7f, text);
        else menu.Draw(sprites, pixel, font, device.Viewport);
        sprites.End();
    }
}
