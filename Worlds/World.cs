public partial class World
{
    public const float HalfSize = 512f;
    public const float Size = HalfSize * 2f;
    public readonly List<(BoundingBox B, Color C)> Boxes = new();

    // Spatial grid: collision only checks boxes in nearby cells.
    const float Cell = 32;
    readonly Dictionary<(int, int), List<BoundingBox>> cells = new();
    readonly List<BoundingBox> big = new();   // floor, perimeter, runway

    static int Index(float v) => (int)MathF.Floor(v / Cell);

    void Add(float x, float y, float z, float w, float h, float d, Color c)
    {
        var b = new BoundingBox(new(x, y, z), new(x + w, y + h, z + d));
        Boxes.Add((b, c));
        if (w > Cell * 4 || d > Cell * 4) { big.Add(b); return; }
        for (int i = Index(b.Min.X); i <= Index(b.Max.X); i++)
            for (int j = Index(b.Min.Z); j <= Index(b.Max.Z); j++)
            {
                if (!cells.TryGetValue((i, j), out var list)) cells[(i, j)] = list = new();
                list.Add(b);
            }
    }

    // Boxes that might touch the area (may repeat a box).
    public IEnumerable<BoundingBox> Near(BoundingBox a)
    {
        foreach (var b in big) yield return b;
        for (int i = Index(a.Min.X); i <= Index(a.Max.X); i++)
            for (int j = Index(a.Min.Z); j <= Index(a.Max.Z); j++)
                if (cells.TryGetValue((i, j), out var list))
                    foreach (var b in list) yield return b;
    }

    public bool Hits(BoundingBox a)
    {
        foreach (var b in Near(a))
            if (Overlap(a, b)) return true;
        return false;
    }

    public static bool Overlap(
        BoundingBox a,
        BoundingBox b)
    {
        return
            a.Min.X < b.Max.X &&
            a.Max.X > b.Min.X &&
            a.Min.Y < b.Max.Y &&
            a.Max.Y > b.Min.Y &&
            a.Min.Z < b.Max.Z &&
            a.Max.Z > b.Min.Z;
    }


    public float? Raycast(
        Vector3 origin,
        Vector3 dir,
        float max)
    {
        var ray = new Ray(origin, dir);

        float? best = null;

        foreach (var (b, _) in Boxes)
        {
            if (ray.Intersects(b) is float t &&
                t <= (best ?? max))
            {
                best = t;
            }
        }

        return best;
    }
}
