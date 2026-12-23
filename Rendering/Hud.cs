public class Hud
{
    readonly GraphicsDevice device;
    readonly SpriteBatch sprites;
    readonly Texture2D pixel;
    readonly Random rng = new();

    public Hud(GraphicsDevice d)
    {
        device = d;
        sprites = new(d);
        pixel = new(d, 1, 1);
        pixel.SetData(new[] { Color.White });
    }

    public void Draw(Player player, World world, CameraRig cam)
    {
        int w = device.Viewport.Width, h = device.Viewport.Height;
        var mid = new Vector2(w / 2, h / 2);
        sprites.Begin();
        void Rect(int x, int y, int width, int height, Color c) => sprites.Draw(pixel, new Rectangle(x, y, width, height), c);

        float blur = MathHelper.Clamp((player.Vel.Length() - 18) / 30, 0, .5f);   // speed lines
        if (blur > 0)
            for (int i = 0; i < 40; i++)
            {
                float a = rng.NextSingle() * MathHelper.TwoPi;
                var start = mid + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (h * .45f + rng.Next(200));
                sprites.Draw(pixel, start, null, Color.White * blur, a, Vector2.Zero, new Vector2(60 + rng.Next(120), 2), SpriteEffects.None, 0);
            }

        bool inRange = world.Raycast(cam.Position, cam.Look, 250) != null;
        Rect(w / 2 - 2, h / 2 - 2, 4, 4, inRange ? Color.Lime : Color.White);
        for (int i = 0; i < 2; i++)
            if (player.Hooks[i].Attached) Rect(w / 2 + (i == 0 ? -18 : 12), h / 2 - 3, 6, 6, Color.Orange);
        Rect(20, h - 30, 200, 10, Color.Black * .4f);
        Rect(20, h - 30, (int)(player.Gas * 2), 10, Color.Cyan);
        Rect(20, h - 48, (int)(player.Vel.Length() * 5), 10, Color.Orange);
        for (int i = 0; i < Player.AirJumpCapacity; i++)
            Rect(20 + i * 17, h - 66, 12, 8,
                i < player.AirJumpsRemaining ? Color.Lime : Color.Black * .45f);
        sprites.End();
    }
}
