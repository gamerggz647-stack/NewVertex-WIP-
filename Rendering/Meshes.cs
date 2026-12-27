using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential)]
public struct Vert : IVertexType
{
    public Vector3 Position;
    public Color Normal;    // rgb = normal, a = material (tagged as color 1 so MonoGame scales it to 0..1)
    public Color Color;
    public Vector4 Face;    // position inside the face and face size (for outlines)

    public static readonly VertexDeclaration Declaration = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Color, VertexElementUsage.Color, 1),
        new VertexElement(16, VertexElementFormat.Color, VertexElementUsage.Color, 0),
        new VertexElement(20, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 0));
    VertexDeclaration IVertexType.VertexDeclaration => Declaration;
}

public class MeshBuilder
{
    public const byte Box = 0, Character = 128, Floor = 255;
    public readonly List<Vert> Verts = new();
    public readonly List<int> Indices = new();

    // corner bits: 1 = max X, 2 = max Y, 4 = max Z. Faces are clockwise seen from outside.
    static readonly (int A, int B, int C, int D, Vector3 N)[] Faces =
    {
        (0, 2, 6, 4, -Vector3.UnitX), (1, 5, 7, 3, Vector3.UnitX), (0, 4, 5, 1, -Vector3.UnitY),
        (2, 3, 7, 6, Vector3.UnitY), (0, 1, 3, 2, -Vector3.UnitZ), (4, 6, 7, 5, Vector3.UnitZ),
    };

    public static Color Pack(Vector3 n, byte material)
    {
        static int P(float v) => v > 0 ? 255 : v < 0 ? 0 : 128;
        return new Color(P(n.X), P(n.Y), P(n.Z), material);
    }

    public void Add(Vector3 min, Vector3 max, Color color, byte material, bool bottom = true)
    {
        var p = new Vector3[8];
        for (int i = 0; i < 8; i++)
            p[i] = new((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z);
        var dark = Color.Lerp(color, Color.Black, .25f);    // darker toward the ground

        foreach (var f in Faces)
        {
            if (!bottom && f.N.Y < 0) continue;
            Vector3 a = p[f.A], b = p[f.B], c = p[f.C], d = p[f.D];
            float width = Vector3.Distance(a, b), height = Vector3.Distance(b, c);
            int first = Verts.Count;
            void V(Vector3 q, float u, float v) => Verts.Add(new Vert
            {
                Position = q, Normal = Pack(f.N, material),
                Color = q.Y == min.Y && max.Y - min.Y > 1.5f ? dark : color,
                Face = new(u, v, width, height),
            });
            V(a, 0, 0); V(b, width, 0); V(c, width, height); V(d, 0, height);
            foreach (int i in new[] { 0, 1, 2, 0, 2, 3 }) Indices.Add(first + i);
        }
    }

    // Two faces almost on the same plane flicker ("z-fighting"). Push the front one out a little.
    // Only the drawn boxes change; collision is untouched.
    public static BoundingBox[] SeparateFaces(List<(BoundingBox B, Color C)> source)
    {
        const float Gap = .15f;
        var boxes = source.Select(s => s.B).ToArray();
        static float Get(Vector3 v, int axis) => axis == 0 ? v.X : axis == 1 ? v.Y : v.Z;
        static void Move(ref Vector3 v, int axis, float d)
        {
            if (axis == 0) v.X += d; else if (axis == 1) v.Y += d; else v.Z += d;
        }
        static bool Cross(BoundingBox a, BoundingBox b, int axis) =>
            Get(a.Min, axis) < Get(b.Max, axis) && Get(a.Max, axis) > Get(b.Min, axis);

        for (int i = 0; i < boxes.Length; i++)
            for (int j = 0; j < boxes.Length; j++)
                for (int axis = 0; axis < 3; axis++)
                {
                    var a = boxes[i];
                    var b = boxes[j];
                    if (i == j || !Cross(a, b, (axis + 1) % 3) || !Cross(a, b, (axis + 2) % 3)) continue;
                    float front = Get(b.Max, axis) - Get(a.Max, axis);      // b ahead of a on the + side
                    if (front >= 0 && front < Gap - .001f && (front > 0 || j > i))
                        Move(ref boxes[j].Max, axis, Gap - front);
                    front = Get(a.Min, axis) - Get(b.Min, axis);            // and on the - side
                    if (front >= 0 && front < Gap - .001f && (front > 0 || j > i) && !(axis == 1 && a.Min.Y <= 0))
                        Move(ref boxes[j].Min, axis, front - Gap);
                }
        return boxes;
    }
}
