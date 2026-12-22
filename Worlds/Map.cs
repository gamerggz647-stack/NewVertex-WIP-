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
            new Color(65, 70, 80));

        // =====================================================
        // PERIMETER WALLS
        // =====================================================

        Color perimeter = new Color(75, 85, 105);

        float wallT = 6f;
        float wallH = 36f;

        Add(-HalfSize - wallT, 0, -HalfSize - wallT,
            Size + wallT * 2, wallH, wallT, perimeter);

        Add(-HalfSize - wallT, 0, HalfSize,
            Size + wallT * 2, wallH, wallT, perimeter);

        Add(-HalfSize - wallT, 0, -HalfSize,
            wallT, wallH, Size, perimeter);

        Add(HalfSize, 0, -HalfSize,
            wallT, wallH, Size, perimeter);



        // =====================================================
        // MAIN SPEED RUNWAY
        // 960 UNITS LONG - COMPLETELY CLEAR INSIDE
        // =====================================================

        Color laneColor = new Color(220, 185, 65);

        // Side boundaries. The central 87 units remain clear.
        Add(-45f, 0, -480f,
            1.5f, 2.2f, 960f, laneColor);

        Add(43.5f, 0, -480f,
            1.5f, 2.2f, 960f, laneColor);

        // Start arch
        Add(-45f, 16f, -478f,
            90f, 2f, 3f, new Color(65, 210, 125));

        // Finish arch
        Add(-45f, 16f, 475f,
            90f, 2f, 3f, new Color(230, 75, 75));


        // =====================================================
        // WEST COURSE
        // Different obstacles and movement challenges
        // =====================================================

        // 1. Slide tunnel
        BuildSlideTunnel(
            -420, -440, 5, 25, 24);

        // 2. Slalom course
        BuildSlalom(
            -345, -390, 8, 20, 11);

        // 3. Long wall-run corridor
        BuildWallRunPair(
            -285, -445, 16, 115, 15);

        // 4. Wall-jump canyon
        BuildWallJumpCorridor(
            -175, -405, 17, 22, 135);

        // 5. Stepped climbing section
        BuildStairRun(
            -430, -240, 13, 14, 5, 0.9f);

        // 6. Precision jumping platforms
        BuildGapJumpPath(
            -350, -125,
            7, 5, 14, 12, 8, 1.5f);

        // 7. Grapple tower cluster
        BuildGrappleCluster(
            -455, 20, 3, 3, 44, 45);

        // 8. Second wall-run section
        BuildWallRunPair(
            -285, 65, 16, 120, 16);

        // 9. Low slide section
        BuildSlideTunnel(
            -170, 180, 5, 23, 24);

        // 10. Tall staircase
        BuildStairRun(
            -430, 250, 13, 14, 5, 0.95f);

        // 11. Diagonal precision platforms
        BuildGapJumpPath(
            -330, 300,
            7, 4.5f, 15, 12, 8, 2f);

        // 12. High grapple towers
        BuildGrappleCluster(
            -205, 300, 3, 3, 38, 42);

        // 13. Another wall-run transfer
        BuildWallRunPair(
            -115, -220, 15, 95, 13);


        // =====================================================
        // EAST COURSE
        // A different layout, not a mirrored copy
        // =====================================================

        // 1. Slide tunnel
        BuildSlideTunnel(
            365, -440, 5, 24, 25);

        // 2. Wide slalom
        BuildSlalom(
            300, -375, 8, 19, 13);

        // 3. Long wall-run corridor
        BuildWallRunPair(
            225, -450, 19, 130, 16);

        // 4. Tall wall-jump corridor
        BuildWallJumpCorridor(
            100, -400, 18, 24, 140);

        // 5. Wide staircase
        BuildStairRun(
            390, -250, 12, 17, 6, 1f);

        // 6. Diagonal jump route
        BuildGapJumpPath(
            280, -130,
            8, -5, 13, 12, 8, 1.5f);

        // 7. Large grapple area
        BuildGrappleCluster(
            80, 20, 4, 3, 40, 45);

        // 8. Extended wall-run section
        BuildWallRunPair(
            240, 65, 18, 140, 18);

        // 9. Low slide tunnel
        BuildSlideTunnel(
            95, 190, 5, 23, 25);

        // 10. High stairs
        BuildStairRun(
            365, 245, 13, 15, 5, 0.95f);

        // 11. Diagonal jumping route
        BuildGapJumpPath(
            265, 300,
            7, -4.5f, 15, 12, 8, 2f);

        // 12. Tall grapple towers
        BuildGrappleCluster(
            105, 300, 4, 3, 38, 42);


        // =====================================================
        // ELEVATED ROUTES
        // These are high enough to stay out of the main lane.
        // =====================================================

        Color beamColor = new Color(200, 105, 85);

        // West elevated bridges
        Add(-450, 25, -15,
            300, 1.5f, 3, beamColor);

        Add(-420, 22, 205,
            230, 1.5f, 3, beamColor);

        // East elevated bridges
        Add(130, 25, -15,
            310, 1.5f, 3, beamColor);

        Add(170, 22, 205,
            250, 1.5f, 3, beamColor);


    }


    // =========================================================
    // SLIDE TUNNEL
    // Suspended obstacles with low clearance underneath.
    // =========================================================

    void BuildSlideTunnel(
        float x,
        float z,
        int count,
        float spacing,
        float width)
    {
        Color c = new Color(65, 155, 205);

        for (int i = 0; i < count; i++)
        {
            Add(
                x, 1.25f, z + i * spacing,
                width, 1.5f, 4f,
                c
            );
        }
    }


    // =========================================================
    // SLALOM
    // Alternate obstacles to force direction changes.
    // =========================================================

    void BuildSlalom(
        float centerX,
        float startZ,
        int count,
        float spacing,
        float amplitude)
    {
        Color c = new Color(225, 135, 65);

        for (int i = 0; i < count; i++)
        {
            float offset = i % 2 == 0
                ? -amplitude
                : amplitude;

            Add(
                centerX + offset,
                0,
                startZ + i * spacing,
                3f, 8f, 3f,
                c
            );
        }
    }


    // =========================================================
    // WALL-RUN PAIR
    // Two parallel walls with a gap between them.
    // =========================================================

    void BuildWallRunPair(
        float x,
        float z,
        float gap,
        float length,
        float height)
    {
        Color c = new Color(185, 105, 80);

        Add(
            x, 0, z,
            2f, height, length,
            c
        );

        Add(
            x + gap + 2f, 0, z,
            2f, height, length,
            c
        );
    }


    // =========================================================
    // WALL-JUMP CORRIDOR
    // =========================================================

    void BuildWallJumpCorridor(
        float x,
        float z,
        float gap,
        float height,
        float length)
    {
        Color c = new Color(90, 155, 135);

        Add(
            x, 0, z,
            2f, height, length,
            c
        );

        Add(
            x + gap + 2f, 0, z,
            2f, height, length,
            c
        );
    }


    // =========================================================
    // STAIR RUN
    // Individual ascending steps.
    // =========================================================

    void BuildStairRun(
        float x,
        float z,
        int steps,
        float width,
        float depth,
        float rise)
    {
        Color c = new Color(195, 165, 90);

        for (int i = 0; i < steps; i++)
        {
            Add(
                x,
                i * rise,
                z + i * depth,
                width,
                rise,
                depth,
                c
            );
        }
    }


    // =========================================================
    // PRECISION JUMP PATH
    // Separated platforms with changing heights.
    // =========================================================

    void BuildGapJumpPath(
        float startX,
        float startZ,
        int count,
        float stepX,
        float spacingZ,
        float width,
        float depth,
        float firstY)
    {
        Color c = new Color(115, 145, 205);

        for (int i = 0; i < count; i++)
        {
            float x = startX + i * stepX;
            float y = firstY + (i % 3) * 1.25f;
            float z = startZ + i * spacingZ;

            Add(
                x, y, z,
                width, 1.5f, depth,
                c
            );
        }
    }


    // =========================================================
    // GRAPPLE TOWER CLUSTER
    // Multiple tall towers with different heights.
    // =========================================================

    void BuildGrappleCluster(
        float startX,
        float startZ,
        int cols,
        int rows,
        float gapX,
        float gapZ)
    {
        Color c = new Color(145, 105, 180);

        for (int ix = 0; ix < cols; ix++)
        {
            for (int iz = 0; iz < rows; iz++)
            {
                float height =
                    24f + ((ix * 7 + iz * 11) % 20);

                Add(
                    startX + ix * gapX,
                    0,
                    startZ + iz * gapZ,
                    6f, height, 6f,
                    c
                );
            }
        }
    }


}
