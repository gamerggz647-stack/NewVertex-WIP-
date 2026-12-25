// Level layout. Add or generate content here.
public partial class World
{
    public World()
    {

        // =====================================================
        // WORLD FLOOR
        // =====================================================

        Add(-HalfSize, -1, -HalfSize,
            Size, 1, Size,
            new Color(55, 58, 65));

        // =====================================================
        // PERIMETER WALLS
        // =====================================================

        Color perimeter = new Color(70, 75, 90);

        float wallT = 8f;
        float wallH = 80f;

        Add(-HalfSize - wallT, 0, -HalfSize - wallT,
            Size + wallT * 2, wallH, wallT, perimeter);

        Add(-HalfSize - wallT, 0, HalfSize,
            Size + wallT * 2, wallH, wallT, perimeter);

        Add(-HalfSize - wallT, 0, -HalfSize,
            wallT, wallH, Size, perimeter);

        Add(HalfSize, 0, -HalfSize,
            wallT, wallH, Size, perimeter);


        // =====================================================
        // BUILDING PILLARS - AOT STYLE HOOK TESTING MAP
        // Dense field of tall structures for grappling
        // =====================================================

        // Main dense city grid (center area)
        BuildBuildingGrid(
            -320, -320,
            9, 9,
            72f, 72f,
            18f, 28f,
            55f, 95f);

        // West dense cluster (taller towers)
        BuildBuildingGrid(
            -480, -200,
            4, 6,
            85f, 70f,
            22f, 32f,
            70f, 120f);

        // East dense cluster
        BuildBuildingGrid(
            200, -220,
            4, 6,
            85f, 70f,
            20f, 30f,
            65f, 110f);

        // North tall row (very high for long swings)
        BuildBuildingGrid(
            -280, 280,
            8, 3,
            75f, 90f,
            24f, 36f,
            80f, 140f);

        // South tall row
        BuildBuildingGrid(
            -280, -450,
            8, 3,
            75f, 90f,
            24f, 36f,
            80f, 140f);

        // Scattered mega towers for long-distance hooks
        BuildMegaTowers();
    }


    // =========================================================
    // BUILDING GRID
    // Creates a grid of rectangular building-like pillars
    // with varied heights and slight size variation.
    // =========================================================

    void BuildBuildingGrid(
        float startX,
        float startZ,
        int cols,
        int rows,
        float gapX,
        float gapZ,
        float minWidth,
        float maxWidth,
        float minHeight,
        float maxHeight)
    {
        // Building colors (different shades of concrete / stone)
        Color[] palette =
        {
            new Color(95, 100, 115),
            new Color(85, 90, 105),
            new Color(105, 110, 125),
            new Color(75, 80, 95),
            new Color(110, 105, 120),
            new Color(90, 95, 110)
        };

        for (int ix = 0; ix < cols; ix++)
        {
            for (int iz = 0; iz < rows; iz++)
            {
                // Deterministic pseudo-random variation from position
                int seed = ix * 17 + iz * 31;
                float t = (seed % 100) / 100f;

                float width = minWidth + t * (maxWidth - minWidth);
                float depth = minWidth + ((seed * 3) % 100) / 100f * (maxWidth - minWidth);
                float height = minHeight + ((seed * 7) % 100) / 100f * (maxHeight - minHeight);

                // Slight position jitter so the grid doesn't look perfectly aligned
                float jitterX = ((seed * 13) % 20) - 10f;
                float jitterZ = ((seed * 19) % 20) - 10f;

                float x = startX + ix * gapX + jitterX;
                float z = startZ + iz * gapZ + jitterZ;

                Color c = palette[seed % palette.Length];

                // Main building body
                Add(x, 0, z, width, height, depth, c);

                // Occasional rooftop protrusion / antenna-like top
                if ((seed % 5) == 0)
                {
                    float topH = 8f + (seed % 12);
                    Add(
                        x + width * 0.25f,
                        height,
                        z + depth * 0.25f,
                        width * 0.4f,
                        topH,
                        depth * 0.4f,
                        new Color(70, 75, 90)
                    );
                }
            }
        }
    }


    // =========================================================
    // MEGA TOWERS
    // Very tall isolated buildings for long-range hook swings
    // =========================================================

    void BuildMegaTowers()
    {
        Color dark = new Color(65, 70, 85);
        Color mid = new Color(80, 85, 100);
        Color light = new Color(100, 105, 120);

        // Four corner mega towers
        Add(-420, 0, -420, 40, 160, 40, dark);
        Add( 380, 0, -420, 38, 150, 38, mid);
        Add(-420, 0,  380, 42, 170, 42, dark);
        Add( 380, 0,  380, 36, 145, 36, light);

        // Center-ish tall spires
        Add(-80, 0,  40, 28, 130, 28, mid);
        Add( 60, 0, -60, 30, 140, 30, dark);
        Add(-40, 0,-180, 26, 125, 26, light);
        Add(120, 0, 160, 32, 155, 32, mid);

        // Extra high pair for extreme range tests
        Add(-200, 0,  80, 22, 180, 22, dark);
        Add( 180, 0, -90, 24, 175, 24, mid);
    }
}
