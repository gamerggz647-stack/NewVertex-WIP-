// GLSL 1.10 (what MonoGame's OpenGL context guarantees). Matrices arrive as 4 vec4 columns.
public static class Shaders
{
    const string Varyings = """

        varying vec4 vColor;   // rgb, a = material (0 box, 0.5 character, 1 floor)
        varying vec4 vFace;    // position inside the face, face size
        varying vec3 vWorld;
        varying vec3 vNormal;
        varying vec3 vShadow;  // shadow map uv and depth
        varying vec2 vTex;
        varying float vWall;
        varying float vFlat;
        varying float vDepth;

        """;

    // posFixup is set by MonoGame (it flips the image when drawing into a render target)
    const string Finish = """
            gl_Position.y = gl_Position.y * posFixup.y;
            gl_Position.xy += posFixup.zw * gl_Position.ww;
            gl_Position.z = gl_Position.z * 2.0 - gl_Position.w;
        }
        """;

    public const string SceneVertex = """
        #version 110
        uniform vec4 vs_uniforms_vec4[13];   // world, viewProj, lightViewProj, shadow offset
        uniform vec4 posFixup;
        attribute vec4 aPos;
        attribute vec4 aNormal;
        attribute vec4 aColor;
        attribute vec4 aFace;
        """ + Varyings + """
        void main()
        {
            vec4 p = vec4(aPos.xyz, 1.0);
            vec4 world = vec4(dot(p, vs_uniforms_vec4[0]), dot(p, vs_uniforms_vec4[1]), dot(p, vs_uniforms_vec4[2]), 1.0);
            vec3 n = floor(aNormal.xyz * 2.0 + 0.5) - 1.0;
            vec4 d = vec4(n, 0.0);
            vec3 wn = normalize(vec3(dot(d, vs_uniforms_vec4[0]), dot(d, vs_uniforms_vec4[1]), dot(d, vs_uniforms_vec4[2])));

            vColor = vec4(aColor.rgb, aNormal.w);
            vFace = aFace;
            vWorld = world.xyz;
            vNormal = wn;
            // fixed per-side shade, used when sun lighting is off
            vFlat = dot(max(n, 0.0), vec3(0.8, 1.0, 0.9)) + dot(max(-n, 0.0), vec3(0.65, 0.4, 0.55));
            vec3 a = abs(n);
            vTex = (world.xz * a.y + vec2(world.z, -world.y) * a.x + vec2(world.x, -world.y) * a.z) / 8.0;
            vWall = 1.0 - a.y;

            vec4 s = vec4(world.xyz + wn * vs_uniforms_vec4[12].x, 1.0);
            vShadow = vec3(0.5 + 0.5 * dot(s, vs_uniforms_vec4[8]), 0.5 - 0.5 * dot(s, vs_uniforms_vec4[9]), dot(s, vs_uniforms_vec4[10]));

            gl_Position = vec4(dot(world, vs_uniforms_vec4[4]), dot(world, vs_uniforms_vec4[5]),
                               dot(world, vs_uniforms_vec4[6]), dot(world, vs_uniforms_vec4[7]));
            vDepth = gl_Position.w;

        """ + Finish;

    public const string ScenePixel = """
        #version 110
        uniform vec4 ps_uniforms_vec4[4];   // sun direction, fog color, switches, numbers
        uniform sampler2D ps_s0;            // detail texture
        uniform sampler2D ps_s1;            // shadow map
        """ + Varyings + """
        // 4 samples blended by hand, faded out at the edge of the map
        float shadowLight()
        {
            float size = ps_uniforms_vec4[3].z;
            vec2 t = vShadow.xy * size - 0.5;
            vec2 f = fract(t);
            vec2 base = (floor(t) + 0.5) / size;
            vec2 px = vec2(1.0 / size, 0.0);
            float z = vShadow.z - ps_uniforms_vec4[3].w;
            float a = step(z, texture2D(ps_s1, base).r);
            float b = step(z, texture2D(ps_s1, base + px.xy).r);
            float c = step(z, texture2D(ps_s1, base + px.yx).r);
            float d = step(z, texture2D(ps_s1, base + px.xx).r);
            float lit = mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
            vec2 edge = abs(vShadow.xy * 2.0 - 1.0);
            return mix(lit, 1.0, smoothstep(0.85, 1.0, max(edge.x, edge.y)));
        }

        void main()
        {
            vec4 on = ps_uniforms_vec4[2];   // x lighting, y textures, z outlines, w shadows
            vec3 color = vColor.rgb;
            float isFloor = step(0.75, vColor.a);
            float isBox = 1.0 - step(0.25, vColor.a);

            if (on.y > 0.5)
            {
                vec2 t = texture2D(ps_s0, vTex).rg;   // r = concrete, g = windows (walls only)
                color *= mix(1.0, t.r * 2.0 * mix(1.0, t.g, vWall * isBox), max(isBox, isFloor));
            }

            // floor grid, about 1 pixel wide, fading before the cells get too small to draw cleanly
            vec2 pw = max(fwidth(vWorld.xz), vec2(0.0001));
            vec2 minor = (1.0 - smoothstep(0.5, 1.5, abs(fract(vWorld.xz / 8.0 + 0.5) - 0.5) * 8.0 / pw))
                       * clamp((8.0 / pw - 4.0) / 8.0, 0.0, 1.0);
            vec2 major = (1.0 - smoothstep(0.5, 1.5, abs(fract(vWorld.xz / 64.0 + 0.5) - 0.5) * 64.0 / pw))
                       * clamp((64.0 / pw - 4.0) / 8.0, 0.0, 1.0);
            float top = isFloor * (1.0 - vWall);
            color = mix(color, vec3(0.333, 0.361, 0.424), max(minor.x, minor.y) * top);
            color = mix(color, vec3(0.569, 0.608, 0.686), max(major.x, major.y) * top);

            vec3 n = normalize(vNormal);
            float sun = max(dot(n, ps_uniforms_vec4[0].xyz), 0.0);
            float shadow = 1.0;
            if (on.w > 0.5) shadow = shadowLight();
            if (on.x > 0.5)
                color *= (0.62 + 0.08 * n.y + 0.06 * n.x + 0.02 * n.z) * vec3(0.95, 0.98, 1.05)
                       + vec3(1.0, 0.95, 0.85) * (0.5 * sun * shadow);
            else
                color *= vFlat * mix(1.0, 0.6 + 0.4 * shadow, step(0.001, sun));

            // outlines: darken pixels next to a face edge (no line geometry, so no flicker)
            vec2 fw = max(fwidth(vFace.xy), vec2(0.00001));
            vec2 dist = min(vFace.xy, vFace.zw - vFace.xy) / fw;
            vec2 size = vFace.zw / fw;
            float edge = (1.0 - smoothstep(0.5, 1.5, min(dist.x, dist.y)))
                       * clamp((min(size.x, size.y) - 3.0) / 9.0, 0.0, 1.0);
            color = mix(color, vec3(0.137, 0.137, 0.176), edge * on.z * (1.0 - isFloor));

            float fog = clamp((vDepth - ps_uniforms_vec4[3].x) * ps_uniforms_vec4[3].y, 0.0, 1.0);
            gl_FragColor = vec4(mix(color, ps_uniforms_vec4[1].rgb, fog), 1.0);
        }
        """;

    public const string DepthVertex = """
        #version 110
        uniform vec4 vs_uniforms_vec4[8];   // world, lightViewProj
        uniform vec4 posFixup;
        attribute vec4 aPos;
        varying float vZ;
        void main()
        {
            vec4 p = vec4(aPos.xyz, 1.0);
            vec4 world = vec4(dot(p, vs_uniforms_vec4[0]), dot(p, vs_uniforms_vec4[1]), dot(p, vs_uniforms_vec4[2]), 1.0);
            gl_Position = vec4(dot(world, vs_uniforms_vec4[4]), dot(world, vs_uniforms_vec4[5]),
                               dot(world, vs_uniforms_vec4[6]), 1.0);
            vZ = gl_Position.z;

        """ + Finish;

    public const string DepthPixel = """
        #version 110
        varying float vZ;
        void main() { gl_FragColor = vec4(vZ, 0.0, 0.0, 1.0); }
        """;
}
