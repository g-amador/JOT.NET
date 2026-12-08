namespace JOT.Demos.VoxelEditor;

/// <summary>
/// Demo-local scene layouts. The starter gives the editor a ground plane
/// and a few structures to look at; the self-test world adds a fully
/// enclosed block, whose faces contribute no geometry, so reloading the
/// <c>extras</c> grid is the only way to recover it.
/// </summary>
internal static class VoxelScenes
{
    /// <summary>
    /// Builds the starter layout: a grass plane, a pillar, a small block
    /// stack and one accent block.
    /// </summary>
    public static VoxelWorld CreateStarter()
    {
        var world = new VoxelWorld();

        for (var x = -5; x <= 5; ++x)
        {
            for (var z = -5; z <= 5; ++z)
            {
                world.Set(new Int3(x, 0, z), 3);
            }
        }

        for (var y = 1; y <= 3; ++y)
        {
            world.Set(new Int3(-4, y, -4), 13);
        }

        for (var x = 3; x <= 4; ++x)
        {
            for (var y = 1; y <= 2; ++y)
            {
                for (var z = 3; z <= 4; ++z)
                {
                    world.Set(new Int3(x, y, z), 5);
                }
            }
        }

        world.Set(new Int3(0, 1, 0), 14);

        return world;
    }

    /// <summary>
    /// Builds the starter layout plus a solid 3x3x3 cube, whose center
    /// block is fully enclosed.
    /// </summary>
    public static VoxelWorld CreateSelfTest()
    {
        var world = CreateStarter();

        for (var x = 20; x <= 22; ++x)
        {
            for (var y = 0; y <= 2; ++y)
            {
                for (var z = -1; z <= 1; ++z)
                {
                    world.Set(new Int3(x, y, z), 3);
                }
            }
        }

        return world;
    }
}
