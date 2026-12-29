
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
public class ScreenMessage
{
    public string text = "";
    public float seconds;
    public float alpha;

    public void Show(string message, float time = 6f)
    {
        text = message;
        seconds = time;
        alpha = 1f;
    }

    public void Update(float dt)
    {
        if (seconds <= 0)
            return;

        seconds -= dt;

        alpha = MathHelper.Clamp(seconds, 0f, 1f);
    }

    public void Draw(SpriteBatch sprite, SpriteFont font, Viewport view)
    {
        if (seconds <= 0 || string.IsNullOrEmpty(text))
            return;

        Vector2 size = font.MeasureString(text);

        Vector2 pos = new Vector2(
            (view.Width - size.X) / 2f,
            view.Height * 0.78f
        );

        sprite.DrawString(
            font,
            text,
            pos,
            Color.Wheat * alpha
        );
    }
}
