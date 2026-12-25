using KekLib3D;
using KekLib3D.Voxels;
using KekLib3D.Voxels.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.ImGuiNet;
using Sandbox.Scenes;
using Sandbox.Serialization;

namespace Sandbox;

public class Game1 : Core3D
{
    private ImGuiRenderer _imGuiRenderer;
    private SandboxContext _context;

    public Game1() : base("KekLib3D Sandbox", 1280, 720, true)
    {
        IsMouseVisible = true;
        ExitOnEscape = false;
    }

    protected override void LoadContent()
    {
        var gameSettings = GameSettings.FromFile("settings.ini", Content);
        var voxelDataManager = new VoxelDataManager();
        voxelDataManager.LoadFromXml(Content, "voxels.xml");

        var requiredTextures = voxelDataManager.GetAllUniqueTextureNames();
        var voxelTextureAtlas = new VoxelTextureAtlas(
            GraphicsDevice,
            Content,
            folderName: "voxel_textures",
            requiredTextures,
            textureSize: 32);

        var mapStorage = new MapStorage();
        _context = new SandboxContext(gameSettings, voxelDataManager, voxelTextureAtlas, mapStorage);

        base.LoadContent();
    }

    protected override void UnloadContent()
    {
        base.UnloadContent();
        _context?.TextureAtlas?.AltasTexture?.Dispose();
    }

    protected override void Initialize()
    {

        base.Initialize();

        GraphicsDevice.DepthStencilState = DepthStencilState.Default;
        GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;

        _imGuiRenderer = new ImGuiRenderer(this);
        _imGuiRenderer.RebuildFontAtlas();

        SceneManager.Replace(new MainMenuScene(this, _context));
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Black, 1.0f, 0);

        base.Draw(gameTime);

        _imGuiRenderer.BeginLayout(gameTime);

        foreach (var scene in SceneManager.GetVisibleScenes())
        {
            if (scene is SandboxScene sandboxScene)
            {
                sandboxScene.DrawImGui(gameTime);
            }
        }

        _imGuiRenderer.EndLayout();
    }
}
