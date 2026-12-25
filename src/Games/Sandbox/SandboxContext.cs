using KekLib3D.Voxels;
using KekLib3D.Voxels.Rendering;
using Sandbox.Serialization;

namespace Sandbox;

public sealed class SandboxContext(
    GameSettings settings,
    VoxelDataManager voxelDataManager,
    VoxelTextureAtlas textureAtlas,
    MapStorage mapStorage)
{
    public GameSettings Settings { get; } = settings;
    public VoxelDataManager VoxelDataManager { get; } = voxelDataManager;
    public VoxelTextureAtlas TextureAtlas { get; } = textureAtlas;
    public MapStorage MapStorage { get; } = mapStorage;
}
