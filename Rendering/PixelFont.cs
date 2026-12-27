// Tiny 5x7 font built in code (no content pipeline). Characters space to Z, lower case is upper-cased.
public class PixelFont
{
    // 5 column bytes per character, lowest bit = top row
    const string Glyphs =
        "000000000000005F00000007000700147F147F14242A7F2A12231308646236495522500005030000001C2241000041221C00" +
        "082A1C2A0808083E08080050300000080808080800606000002010080402" +
        "3E5149453E00427F400042615149462141454B311814127F1027454545393C4A49493001710905033649494936064949291E" +
        "0036360000005636000000081422411414141414412214080002015109063249" + "79413E" +
        "7E1111117E7F494949363E414141227F4141221C7F494949417F090909013E4149497A7F0808087F00417F41002040413F01" +
        "7F081422417F404040407F020C027F7F0408107F3E4141413E7F090909063E4151215E7F0919294646494949310101" + "7F0101" +
        "3F4040403F1F2040201F3F4038403F631408146307087008076151494543";

    readonly Texture2D atlas;
    readonly int count;

    public PixelFont(GraphicsDevice device)
    {
        var bits = Convert.FromHexString(Glyphs);
        count = bits.Length / 5;
        var pixels = new Color[count * 6 * 8];
        for (int g = 0; g < count; g++)
            for (int x = 0; x < 5; x++)
                for (int y = 0; y < 8; y++)
                    if ((bits[g * 5 + x] >> y & 1) != 0) pixels[y * count * 6 + g * 6 + x] = Color.White;
        atlas = new(device, count * 6, 8);
        atlas.SetData(pixels);
    }

    public static int Width(string text, int scale) => (text.Length * 6 - 1) * scale;

    public void Draw(SpriteBatch sprites, string text, int x, int y, Color color, int scale)
    {
        for (int pass = 0; pass < 2; pass++)   // shadow first, so text stays readable on the sky
        {
            int px = x + (pass == 0 ? scale : 0), py = y + (pass == 0 ? scale : 0);
            foreach (char ch in text)
            {
                int g = char.ToUpperInvariant(ch) - ' ';
                if (g > 0 && g < count)
                    sprites.Draw(atlas, new Rectangle(px, py, 6 * scale, 8 * scale), new Rectangle(g * 6, 0, 6, 8),
                        pass == 0 ? Color.Black * .6f : color);
                px += 6 * scale;
            }
        }
    }
}
