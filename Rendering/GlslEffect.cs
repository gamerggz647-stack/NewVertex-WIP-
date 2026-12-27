using System.IO;
using System.Text;

// Packs hand-written GLSL into MonoGame's effect format (MGFX version 10, OpenGL), so the game
// needs no content pipeline or shader compiler. Tied to MonoGame 3.8 DesktopGL.
public static class GlslEffect
{
    public record struct Uniform(string Name, int Vectors);   // 4 = matrix, 1 = vector

    const int Signature = 0x5846474D;   // "MGFX"

    public static Effect Create(GraphicsDevice device, string vertex, string pixel,
        Uniform[] vertexUniforms, Uniform[] pixelUniforms, string[] textures,
        params (string Name, VertexElementUsage Usage, byte Index)[] attributes)
    {
        using var stream = new MemoryStream();
        var w = new BinaryWriter(stream);
        int key = 17;
        foreach (char c in vertex + pixel) key = unchecked(key * 31 + c);
        w.Write(Signature); w.Write((byte)10); w.Write((byte)0); w.Write(key);

        // constant buffers
        var buffers = new[] { ("vs_uniforms_vec4", vertexUniforms), ("ps_uniforms_vec4", pixelUniforms) }
            .Where(b => b.Item2.Length > 0).ToArray();
        w.Write(buffers.Length);
        int parameter = 0;
        foreach (var (name, items) in buffers)
        {
            w.Write(name);
            w.Write((short)(items.Sum(u => u.Vectors) * 16));
            w.Write(items.Length);
            int offset = 0;
            foreach (var u in items)
            {
                w.Write(parameter++);
                w.Write((ushort)offset);
                offset += u.Vectors * 16;
            }
        }

        // shaders
        void Shader(bool isVertex, string code, int samplers, int buffer, (string, VertexElementUsage, byte)[] inputs)
        {
            var bytes = Encoding.ASCII.GetBytes(code);
            w.Write(isVertex); w.Write(bytes.Length); w.Write(bytes);
            w.Write((byte)samplers);
            for (int i = 0; i < samplers; i++)
            {
                w.Write((byte)0); w.Write((byte)i); w.Write((byte)i); w.Write(false);
                w.Write("ps_s" + i);
                w.Write((byte)(parameter + i));
            }
            w.Write((byte)(buffer < 0 ? 0 : 1));
            if (buffer >= 0) w.Write((byte)buffer);
            w.Write((byte)inputs.Length);
            foreach (var (name, usage, index) in inputs)
            {
                w.Write(name); w.Write((byte)usage); w.Write(index); w.Write((short)0);
            }
        }
        w.Write(2);
        Shader(true, vertex, 0, vertexUniforms.Length > 0 ? 0 : -1, attributes);
        Shader(false, pixel, textures.Length, pixelUniforms.Length > 0 ? buffers.Length - 1 : -1, []);

        // parameters
        void Parameter(EffectParameterClass kind, EffectParameterType type, string name, int rows, int columns)
        {
            w.Write((byte)kind); w.Write((byte)type); w.Write(name); w.Write("");
            w.Write(0); w.Write((byte)rows); w.Write((byte)columns); w.Write(0); w.Write(0);
        }
        w.Write(vertexUniforms.Length + pixelUniforms.Length + textures.Length);
        foreach (var u in vertexUniforms.Concat(pixelUniforms))
        {
            bool matrix = u.Vectors == 4;
            Parameter(matrix ? EffectParameterClass.Matrix : EffectParameterClass.Vector,
                EffectParameterType.Single, u.Name, matrix ? 4 : 1, 4);
            for (int i = 0; i < u.Vectors * 4; i++) w.Write(0f);
        }
        foreach (var name in textures)
            Parameter(EffectParameterClass.Object, EffectParameterType.Texture2D, name, 0, 0);

        // one technique with one pass
        w.Write(1); w.Write("Main"); w.Write(0);
        w.Write(1); w.Write("P0"); w.Write(0); w.Write(0); w.Write(1);
        w.Write(false); w.Write(false); w.Write(false);
        w.Write(Signature);
        return new Effect(device, stream.ToArray());
    }
}
