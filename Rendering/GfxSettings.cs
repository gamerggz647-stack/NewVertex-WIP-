// Everything the TAB menu can switch.
public class GfxSettings
{
    public bool Fullscreen, Stats;
    public bool VSync = true, SunLight = true, Textures = true, Outlines = true, Fog = true, Msaa = true;
    public int Shadows = 2;      // 0 off, 1 low, 2 high
    public int RenderScale;      // 0 = 100%, 1 = 75%, 2 = 50%
    public float Scale => RenderScale switch { 1 => .75f, 2 => .5f, _ => 1 };
}
