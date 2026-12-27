public class Input
{
    static readonly Keys[] AllKeys = Enum.GetValues<Keys>();
    readonly bool[] latched = new bool[256];
    KeyboardState keys, oldKeys;
    public MouseState Mouse, OldMouse;

    // once per drawn frame
    public void Poll()
    {
        oldKeys = keys; OldMouse = Mouse;
        keys = Keyboard.GetState();
        Mouse = Microsoft.Xna.Framework.Input.Mouse.GetState();
        foreach (var k in AllKeys)
            if (Tapped(k)) latched[(int)k] = true;
    }

    public bool Down(Keys k) => keys.IsKeyDown(k);
    public bool Tapped(Keys k) => keys.IsKeyDown(k) && oldKeys.IsKeyUp(k);   // this frame: menu, toggles
    public bool Pressed(Keys k) => latched[(int)k];     // since the last physics step: player
    public void Consume() => Array.Clear(latched);      // so no press is lost or counted twice
}
