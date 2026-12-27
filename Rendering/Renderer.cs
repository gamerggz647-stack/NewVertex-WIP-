using static GlslEffect;

// The graphics engine: static world in one vertex buffer split into chunks, frustum culling,
// a shadow map that is only redrawn when something changes, and an optional upscale/MSAA pass.
public class Renderer
{
    static readonly Color Sky = new(150, 185, 225);
    static readonly Vector3 SunDir = Vector3.Normalize(new(.45f, .8f, .35f));
    const float ChunkSize = 128, FogStart = 90, FogEnd = 520;

    record struct Range(BoundingBox Bounds, int Start, int Triangles);

    readonly GraphicsDevice device;
    readonly GfxSettings settings;
    readonly Effect scene, depth;
    readonly EffectParameter world, viewProj, lightParam, shadowOffset, sun, fogColor, switches, numbers;
    readonly EffectParameter depthWorld, depthLight, detailParam, shadowParam;
    readonly VertexBuffer worldVerts, bodyVerts;
    readonly IndexBuffer worldIndices, bodyIndices;
    readonly Range[] ranges;               // chunks, then walls, then the floor (drawn last)
    readonly Vert[] cables = new Vert[18];
    readonly Texture2D detail;
    readonly SpriteBatch blit;
    readonly BoundingFrustum frustum = new(Matrix.Identity);
    readonly Matrix lightView;
    readonly float lightNear, lightFar;

    RenderTarget2D target, shadowMap;
    int targetSamples;
    Matrix lightViewProj, bodyWorld;
    Vector2 shadowCenter;
    bool shadowDirty = true, shadowHasBody;

    public int DrawCalls, Triangles, ChunksDrawn;
    public int ChunkCount => ranges.Length - 2;

    public Renderer(GraphicsDevice d, World map, GfxSettings s)
    {
        device = d;
        settings = s;
        blit = new(d);
        detail = DetailTexture(d);

        scene = GlslEffect.Create(d, Shaders.SceneVertex, Shaders.ScenePixel,
            [new("World", 4), new("ViewProj", 4), new("LightViewProj", 4), new("ShadowOffset", 1)],
            [new("Sun", 1), new("FogColor", 1), new("Switches", 1), new("Numbers", 1)],
            ["Detail", "ShadowMap"],
            ("aPos", VertexElementUsage.Position, 0), ("aNormal", VertexElementUsage.Color, 1),
            ("aColor", VertexElementUsage.Color, 0), ("aFace", VertexElementUsage.TextureCoordinate, 0));
        depth = GlslEffect.Create(d, Shaders.DepthVertex, Shaders.DepthPixel,
            [new("World", 4), new("LightViewProj", 4)], [], [],
            ("aPos", VertexElementUsage.Position, 0));
        var p = scene.Parameters;
        world = p["World"]; viewProj = p["ViewProj"]; lightParam = p["LightViewProj"];
        shadowOffset = p["ShadowOffset"]; sun = p["Sun"]; fogColor = p["FogColor"];
        switches = p["Switches"]; numbers = p["Numbers"];
        detailParam = p["Detail"]; shadowParam = p["ShadowMap"];
        depthWorld = depth.Parameters["World"]; depthLight = depth.Parameters["LightViewProj"];

        // ---- static world, grouped so each chunk is one run of the index buffer ----
        var boxes = MeshBuilder.SeparateFaces(map.Boxes);
        var all = Enumerable.Range(0, boxes.Length).ToArray();
        bool IsFloor(int i) => boxes[i].Max.Y <= 0;
        bool IsBig(int i) => boxes[i].Max.X - boxes[i].Min.X > ChunkSize || boxes[i].Max.Z - boxes[i].Min.Z > ChunkSize;
        var groups = all.Where(i => !IsBig(i))
            .GroupBy(i => (X: (int)MathF.Floor((boxes[i].Min.X + boxes[i].Max.X) / 2 / ChunkSize),
                           Z: (int)MathF.Floor((boxes[i].Min.Z + boxes[i].Max.Z) / 2 / ChunkSize)))
            .OrderBy(g => g.Key.X).ThenBy(g => g.Key.Z)
            .Select(g => g.ToArray()).ToList();
        groups.Add(all.Where(i => IsBig(i) && !IsFloor(i)).ToArray());
        groups.Add(all.Where(i => IsBig(i) && IsFloor(i)).ToArray());

        var mesh = new MeshBuilder();
        ranges = new Range[groups.Count];
        var bounds = boxes[0];
        for (int g = 0; g < groups.Count; g++)
        {
            int start = mesh.Indices.Count;
            var area = boxes[groups[g].Length > 0 ? groups[g][0] : 0];
            foreach (int i in groups[g])
            {
                var b = boxes[i];
                mesh.Add(b.Min, b.Max, map.Boxes[i].C, IsFloor(i) ? MeshBuilder.Floor : MeshBuilder.Box, b.Min.Y > 0);
                area = BoundingBox.CreateMerged(area, b);
            }
            ranges[g] = new(area, start, (mesh.Indices.Count - start) / 3);
            bounds = BoundingBox.CreateMerged(bounds, area);
        }
        (worldVerts, worldIndices) = Upload(mesh);

        // ---- player model, built once with height 1 and scaled when drawn ----
        var body = new MeshBuilder();
        body.Add(new(-.3f, 0, -.2f), new(.3f, .72f, .2f), new(70, 110, 80), MeshBuilder.Character);
        body.Add(new(-.22f, .74f, -.22f), new(.22f, 1, .22f), new(230, 190, 150), MeshBuilder.Character);
        body.Add(new(-.18f, .84f, -.25f), new(.18f, .9f, -.22f), new(30, 30, 40), MeshBuilder.Character);
        body.Add(new(-.48f, .25f, -.1f), new(-.32f, .4f, .35f), new(170, 170, 180), MeshBuilder.Character);
        body.Add(new(.32f, .25f, -.1f), new(.48f, .4f, .35f), new(170, 170, 180), MeshBuilder.Character);
        (bodyVerts, bodyIndices) = Upload(body);

        // the sun never moves: the light camera's rotation and depth range are fixed
        lightView = Matrix.CreateLookAt(SunDir * 1000, Vector3.Zero, Vector3.Up);
        float min = float.MaxValue, max = float.MinValue;
        foreach (var corner in bounds.GetCorners())
        {
            float z = Vector3.Transform(corner, lightView).Z;
            min = MathF.Min(min, z); max = MathF.Max(max, z);
        }
        lightNear = -max - 20;
        lightFar = -min + 20;
    }

    (VertexBuffer, IndexBuffer) Upload(MeshBuilder m)
    {
        var v = new VertexBuffer(device, Vert.Declaration, m.Verts.Count, BufferUsage.WriteOnly);
        v.SetData(m.Verts.ToArray());
        var i = new IndexBuffer(device, IndexElementSize.ThirtyTwoBits, m.Indices.Count, BufferUsage.WriteOnly);
        i.SetData(m.Indices.ToArray());
        return (v, i);
    }

    public void Draw(Player player, CameraRig cam, IReadOnlyCollection<RemotePlayer> others)
    {
        DrawCalls = Triangles = ChunksDrawn = 0;
        EnsureTargets();
        bodyWorld = BodyWorld(player.RenderPos, cam.FaceYaw, player.Height, player.Sliding);
        if (settings.Shadows > 0) DrawShadowMap(player, cam, others);
        else shadowDirty = true;

        device.SetRenderTarget(target);        // null = straight to the window
        device.Clear(Sky);
        device.BlendState = BlendState.Opaque;
        device.DepthStencilState = DepthStencilState.Default;
        device.RasterizerState = RasterizerState.CullCounterClockwise;
        device.SamplerStates[0] = SamplerState.AnisotropicWrap;
        device.SamplerStates[1] = SamplerState.PointClamp;

        int w = device.PresentationParameters.BackBufferWidth, h = device.PresentationParameters.BackBufferHeight;
        float fov = MathHelper.ToRadians(cam.Fov);
        var vp = cam.View * Matrix.CreatePerspectiveFieldOfView(fov, w / (float)h, .1f, settings.Fog ? FogEnd + 20 : 2000);
        bool shadows = settings.Shadows > 0;
        float texel = shadows ? ShadowRadius * 2 / shadowMap.Width : 0;

        world.SetValue(Matrix.Identity);
        viewProj.SetValue(vp);
        lightParam.SetValue(lightViewProj);
        shadowOffset.SetValue(new Vector4(texel, 0, 0, 0));
        sun.SetValue(new Vector4(SunDir, 0));
        fogColor.SetValue(Sky.ToVector4());
        switches.SetValue(new Vector4(On(settings.SunLight), On(settings.Textures), On(settings.Outlines), On(shadows)));
        numbers.SetValue(new Vector4(settings.Fog ? FogStart : 0, settings.Fog ? 1 / (FogEnd - FogStart) : 0,
            shadows ? shadowMap.Width : 1, .1f / (lightFar - lightNear)));
        detailParam.SetValue(detail);
        // never put the detail texture here: MonoGame keeps filtering per texture, not per slot
        shadowParam.SetValue(shadows ? shadowMap : null);

        frustum.Matrix = vp;
        DrawWorld(scene, ranges.Length);
        if (cam.Mode != 0)
        {
            world.SetValue(bodyWorld);
            DrawBody(scene);
        }
        foreach (var o in others)
        {
            world.SetValue(BodyWorld(o.Pos, o.Yaw, o.State.Height, o.State.Sliding));
            DrawBody(scene);
        }

        var right = cam.Right;
        var from = cam.Mode == 0
            ? cam.Position + cam.Look * .6f - Vector3.Up * .3f
            : player.RenderPos + Vector3.Up * player.Height / 2;
        for (int i = 0; i < 2; i++)
        {
            var hook = player.Hooks[i];
            if (hook.Active)
                DrawCable(from + right * (i == 0 ? -.35f : .35f), hook.Anchor, hook.Travel, cam, fov, h);
        }
        foreach (var o in others)
        {
            var mid = o.Pos + Vector3.Up * o.State.Height / 2;
            var side = Vector3.Transform(Vector3.Right * .35f, Matrix.CreateRotationY(o.Yaw));
            if (o.State.Left.Active) DrawCable(mid - side, o.State.Left.Anchor, o.State.Left.Travel, cam, fov, h);
            if (o.State.Right.Active) DrawCable(mid + side, o.State.Right.Anchor, o.State.Right.Travel, cam, fov, h);
        }
        device.Textures[1] = null;             // free the shadow map before it is drawn into again

        if (target != null)                    // copy the finished scene to the window
        {
            device.SetRenderTarget(null);
            blit.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp);
            blit.Draw(target, new Rectangle(0, 0, w, h), Color.White);
            blit.End();
        }
    }

    static float On(bool b) => b ? 1 : 0;
    static Matrix BodyWorld(Vector3 pos, float yaw, float height, bool sliding) =>
        Matrix.CreateScale(1, height, 1) * Matrix.CreateRotationX(sliding ? .9f : 0)
        * Matrix.CreateRotationY(yaw) * Matrix.CreateTranslation(pos);
    float ShadowRadius => settings.Shadows == 2 ? 128 : 96;

    void EnsureTargets()
    {
        var pp = device.PresentationParameters;
        int w = (int)(pp.BackBufferWidth * settings.Scale), h = (int)(pp.BackBufferHeight * settings.Scale);
        int samples = settings.Msaa ? 4 : 0;
        if (samples == 0 && settings.RenderScale == 0) { target?.Dispose(); target = null; }
        else if (target == null || target.Width != w || target.Height != h || targetSamples != samples)
        {
            target?.Dispose();
            target = new(device, w, h, false, SurfaceFormat.Color, DepthFormat.Depth24, samples, RenderTargetUsage.DiscardContents);
            targetSamples = samples;
        }

        int size = settings.Shadows == 2 ? 2048 : 1024;
        if (settings.Shadows > 0 && (shadowMap == null || shadowMap.Width != size))
        {
            shadowMap?.Dispose();
            shadowMap = new(device, size, size, false, SurfaceFormat.Single, DepthFormat.Depth24);
            shadowDirty = true;
        }
    }

    void DrawShadowMap(Player player, CameraRig cam, IReadOnlyCollection<RemotePlayer> others)
    {
        // Follow the player in big steps of whole texels: no shimmering, and the map is reused.
        float radius = ShadowRadius, step = radius * 2 / shadowMap.Width * 64;
        var c = Vector3.Transform(new Vector3(player.RenderPos.X, 30, player.RenderPos.Z), lightView);
        var center = new Vector2(MathF.Floor(c.X / step) * step, MathF.Floor(c.Y / step) * step);
        bool mine = cam.Mode != 0, body = mine || others.Count > 0;   // anything that moves
        if (!shadowDirty && !body && !shadowHasBody && center == shadowCenter) return;
        shadowCenter = center; shadowHasBody = body; shadowDirty = false;

        lightViewProj = lightView * Matrix.CreateOrthographicOffCenter(center.X - radius, center.X + radius,
            center.Y - radius, center.Y + radius, lightNear, lightFar);
        device.SetRenderTarget(shadowMap);
        device.Clear(Color.White);
        device.BlendState = BlendState.Opaque;
        device.DepthStencilState = DepthStencilState.Default;
        device.RasterizerState = RasterizerState.CullCounterClockwise;
        depthLight.SetValue(lightViewProj);
        depthWorld.SetValue(Matrix.Identity);
        frustum.Matrix = lightViewProj;
        DrawWorld(depth, ranges.Length - 1);   // the floor casts no shadow
        if (mine)
        {
            depthWorld.SetValue(bodyWorld);
            DrawBody(depth);
        }
        foreach (var o in others)
        {
            depthWorld.SetValue(BodyWorld(o.Pos, o.Yaw, o.State.Height, o.State.Sliding));
            DrawBody(depth);
        }
    }

    // Draws visible ranges; neighbours in the buffer are merged into one draw call.
    void DrawWorld(Effect effect, int count)
    {
        device.SetVertexBuffer(worldVerts);
        device.Indices = worldIndices;
        effect.CurrentTechnique.Passes[0].Apply();
        int start = 0, triangles = 0;
        for (int i = 0; i < count; i++)
        {
            var r = ranges[i];
            if (r.Triangles > 0 && frustum.Intersects(r.Bounds))
            {
                if (triangles == 0) start = r.Start;
                triangles += r.Triangles;
                if (effect == scene && i < ChunkCount) ChunksDrawn++;
            }
            else if (triangles > 0) { Issue(start, triangles); triangles = 0; }
        }
        if (triangles > 0) Issue(start, triangles);
    }

    void Issue(int start, int triangles)
    {
        device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, start, triangles);
        DrawCalls++; Triangles += triangles;
    }

    void DrawBody(Effect effect)
    {
        device.SetVertexBuffer(bodyVerts);
        device.Indices = bodyIndices;
        effect.CurrentTechnique.Passes[0].Apply();
        Issue(0, bodyIndices.IndexCount / 3);
    }

    // A cable and its anchor marker: camera-facing strips with a constant width on screen.
    void DrawCable(Vector3 from, Vector3 anchor, float travel, CameraRig cam, float fov, int height)
    {
        int n = 0;
        float pixel = 2 * MathF.Tan(fov / 2) / height;   // size of one pixel at distance 1
        var right = cam.Right;
        var to = Vector3.Lerp(from, anchor, MathF.Min(travel, 1));
        float thick = pixel * MathF.Max(1, height / 720f);
        Ribbon(ref n, from, to, Color.Black, cam.Position, thick);
        var mark = to + Vector3.Normalize(cam.Position - to) * .3f;   // in front of the wall, not inside it
        Ribbon(ref n, mark - Vector3.Up * .4f, mark + Vector3.Up * .4f, Color.Orange, cam.Position, thick);
        Ribbon(ref n, mark - right * .4f, mark + right * .4f, Color.Orange, cam.Position, thick);
        if (n == 0) return;
        world.SetValue(Matrix.Identity);
        switches.SetValue(Vector4.Zero);       // flat color, fog only
        device.RasterizerState = RasterizerState.CullNone;
        scene.CurrentTechnique.Passes[0].Apply();
        device.DrawUserPrimitives(PrimitiveType.TriangleList, cables, 0, n / 3, Vert.Declaration);
        DrawCalls++; Triangles += n / 3;
    }

    void Ribbon(ref int n, Vector3 a, Vector3 b, Color color, Vector3 eye, float halfWidth)
    {
        var side = Vector3.Cross(b - a, a - eye);
        if (side.LengthSquared() < 1e-10f) return;
        side.Normalize();
        var sa = side * (Vector3.Distance(a, eye) * halfWidth);
        var sb = side * (Vector3.Distance(b, eye) * halfWidth);
        var normal = MeshBuilder.Pack(Vector3.UnitY, MeshBuilder.Character);
        cables[n++] = new() { Position = a - sa, Normal = normal, Color = color };
        cables[n++] = new() { Position = a + sa, Normal = normal, Color = color };
        cables[n++] = new() { Position = b + sb, Normal = normal, Color = color };
        cables[n++] = new() { Position = a - sa, Normal = normal, Color = color };
        cables[n++] = new() { Position = b + sb, Normal = normal, Color = color };
        cables[n++] = new() { Position = b - sb, Normal = normal, Color = color };
    }

    // A small tiling texture made in code, with mipmaps so it never shimmers.
    // Red = concrete grain and seams (mean 0.5), green = window mask for walls.
    static Texture2D DetailTexture(GraphicsDevice device)
    {
        const int N = 256;
        var rng = new Random(7);
        var grids = new[] { 4, 16, 64 }.Select(n => (n, v: Enumerable.Range(0, n * n)
            .Select(_ => rng.NextSingle() * 2 - 1).ToArray())).ToArray();
        float Noise(int n, float[] g, int x, int y)
        {
            float fx = x * n / (float)N, fy = y * n / (float)N;
            int x0 = (int)fx, y0 = (int)fy;
            float tx = fx - x0, ty = fy - y0;
            float At(int i, int j) => g[j % n * n + i % n];     // wraps, so the texture tiles
            return MathHelper.Lerp(MathHelper.Lerp(At(x0, y0), At(x0 + 1, y0), tx),
                                   MathHelper.Lerp(At(x0, y0 + 1), At(x0 + 1, y0 + 1), tx), ty);
        }
        var pixels = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float v = .5f + Noise(grids[0].n, grids[0].v, x, y) * .045f
                        + Noise(grids[1].n, grids[1].v, x, y) * .03f + Noise(grids[2].n, grids[2].v, x, y) * .02f;
                int cx = x % 128, cy = y % 128;
                if (cx < 2 || cy < 2) v *= .8f;
                float window = cx >= 24 && cx < 104 && cy >= 32 && cy < 96 ? .7f : 1;
                pixels[y * N + x] = new Color(v, window, 0f);
            }

        var texture = new Texture2D(device, N, N, true, SurfaceFormat.Color);
        for (int level = 0, size = N; size >= 1; level++, size /= 2)
        {
            texture.SetData(level, null, pixels, 0, size * size);
            if (size == 1) break;
            var half = new Color[size / 2 * (size / 2)];
            for (int y = 0; y < size / 2; y++)
                for (int x = 0; x < size / 2; x++)
                {
                    var sum = pixels[2 * y * size + 2 * x].ToVector4() + pixels[2 * y * size + 2 * x + 1].ToVector4()
                            + pixels[(2 * y + 1) * size + 2 * x].ToVector4() + pixels[(2 * y + 1) * size + 2 * x + 1].ToVector4();
                    half[y * (size / 2) + x] = new Color(sum / 4);
                }
            pixels = half;
        }
        return texture;
    }
}
