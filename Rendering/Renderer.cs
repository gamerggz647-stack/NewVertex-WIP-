public class Renderer
{
    static readonly Color Sky = new(150, 185, 225);
    readonly GraphicsDevice device;
    readonly BasicEffect fx;
    readonly VertexBuffer solids, lines;   // static world, uploaded once

    public Renderer(GraphicsDevice d, World world)
    {
        device = d;
        fx = new(d) { VertexColorEnabled = true, FogEnabled = true, FogStart = 90, FogEnd = 520, FogColor = Sky.ToVector3() };
        var tri = new List<VertexPositionColor>();
        var line = new List<VertexPositionColor>();
        foreach (var (b, c) in world.Boxes) AddBox(tri, line, b.Min, b.Max, c);
        const float s = World.HalfSize;
        for (float i = -s; i <= s; i += 8)
        {
            var c = i % 64 == 0 ? new Color(145, 155, 175) : new Color(85, 92, 108);
            AddLine(line, new(i, .02f, -s), new(i, .02f, s), c);
            AddLine(line, new(-s, .02f, i), new(s, .02f, i), c);
        }
        solids = Upload(tri);
        lines = Upload(line);
    }

    VertexBuffer Upload(List<VertexPositionColor> v)
    {
        var buffer = new VertexBuffer(device, VertexPositionColor.VertexDeclaration, v.Count, BufferUsage.WriteOnly);
        buffer.SetData(v.ToArray());
        return buffer;
    }

    public void Draw(Player player, CameraRig cam)
    {
        device.Clear(Sky);
        device.BlendState = BlendState.Opaque;
        device.DepthStencilState = DepthStencilState.Default;
        device.RasterizerState = RasterizerState.CullNone;
        fx.View = cam.View;
        fx.Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(cam.Fov), device.Viewport.AspectRatio, .1f, 900);
        fx.World = Matrix.Identity;
        DrawBuffer(solids, PrimitiveType.TriangleList, 3);
        DrawBuffer(lines, PrimitiveType.LineList, 2);
        DrawCables(player, cam);
        if (cam.Mode != 0) DrawCharacter(player, cam);
    }

    void DrawBuffer(VertexBuffer b, PrimitiveType type, int per)
    {
        device.SetVertexBuffer(b);
        foreach (var pass in fx.CurrentTechnique.Passes)
        {
            pass.Apply();
            device.DrawPrimitives(type, 0, b.VertexCount / per);
        }
    }

    void DrawList(List<VertexPositionColor> v, PrimitiveType type, int per)
    {
        if (v.Count == 0) return;
        var data = v.ToArray();
        foreach (var pass in fx.CurrentTechnique.Passes)
        {
            pass.Apply();
            device.DrawUserPrimitives(type, data, 0, data.Length / per);
        }
    }

    void DrawCables(Player player, CameraRig cam)
    {
        var cable = new List<VertexPositionColor>();
        for (int i = 0; i < 2; i++)
        {
            var h = player.Hooks[i];
            if (!h.Active) continue;
            var side = cam.Right * (i == 0 ? -.35f : .35f);
            var from = cam.Mode == 0
                ? cam.Position + cam.Look * .6f + side - Vector3.Up * .3f
                : player.Center + side;
            var to = Vector3.Lerp(from, h.Anchor, MathF.Min(h.Travel, 1));
            AddLine(cable, from, to, Color.Black);
            AddLine(cable, from + Vector3.Up * .015f, to + Vector3.Up * .015f, Color.Black);
            AddLine(cable, to - Vector3.Up * .4f, to + Vector3.Up * .4f, Color.Orange);
            AddLine(cable, to - cam.Right * .4f, to + cam.Right * .4f, Color.Orange);
        }
        DrawList(cable, PrimitiveType.LineList, 2);
    }

    void DrawCharacter(Player player, CameraRig cam)
    {
        var tri = new List<VertexPositionColor>();
        var edge = new List<VertexPositionColor>();
        float h = player.Height;
        AddBox(tri, edge, new(-.3f, 0, -.2f), new(.3f, h * .72f, .2f), new(70, 110, 80));
        AddBox(tri, edge, new(-.22f, h * .74f, -.22f), new(.22f, h, .22f), new(230, 190, 150));
        AddBox(tri, edge, new(-.18f, h * .84f, -.25f), new(.18f, h * .9f, -.22f), new(30, 30, 40));
        AddBox(tri, edge, new(-.48f, h * .25f, -.1f), new(-.32f, h * .4f, .35f), new(170, 170, 180));
        AddBox(tri, edge, new(.32f, h * .25f, -.1f), new(.48f, h * .4f, .35f), new(170, 170, 180));
        fx.World = Matrix.CreateRotationX(player.Sliding ? .9f : 0) * Matrix.CreateRotationY(cam.FaceYaw)
                 * Matrix.CreateTranslation(player.Pos);
        DrawList(tri, PrimitiveType.TriangleList, 3);
        DrawList(edge, PrimitiveType.LineList, 2);
    }

    static void AddLine(List<VertexPositionColor> list, Vector3 a, Vector3 b, Color c)
    {
        list.Add(new(a, c)); list.Add(new(b, c));
    }

    static void AddBox(List<VertexPositionColor> tri, List<VertexPositionColor> line, Vector3 min, Vector3 max, Color c)
    {
        var p = new Vector3[8];
        for (int i = 0; i < 8; i++)
            p[i] = new((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z);

        void Face(int a, int b, int d, int e, float light)
        {
            var s = new Color((int)(c.R * light), (int)(c.G * light), (int)(c.B * light));
            // darker toward the ground for depth
            foreach (int i in new[] { a, b, d, a, d, e })
                tri.Add(new(p[i], p[i].Y == min.Y && max.Y - min.Y > 1.5f ? Color.Lerp(s, Color.Black, .25f) : s));
        }
        Face(0, 2, 6, 4, .65f); Face(1, 5, 7, 3, .8f); Face(0, 4, 5, 1, .4f);
        Face(2, 3, 7, 6, 1f); Face(0, 1, 3, 2, .55f); Face(4, 6, 7, 5, .9f);

        for (int i = 0; i < 8; i++)
            foreach (int bit in new[] { 1, 2, 4 })
                if ((i & bit) == 0) AddLine(line, p[i], p[i | bit], new(35, 35, 45));
    }

}
