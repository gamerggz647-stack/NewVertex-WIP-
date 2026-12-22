public class Input
{
    KeyboardState keys, oldKeys;
    public MouseState Mouse, OldMouse;

    public void Poll()
    {
        oldKeys = keys; OldMouse = Mouse;
        keys = Keyboard.GetState();
        Mouse = Microsoft.Xna.Framework.Input.Mouse.GetState();
    }

    public bool Down(Keys k) => keys.IsKeyDown(k);
    public bool Pressed(Keys k) => keys.IsKeyDown(k) && oldKeys.IsKeyUp(k);
}
