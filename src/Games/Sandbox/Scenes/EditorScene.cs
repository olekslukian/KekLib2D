using System;
using ImGuiNET;
using KekLib2D.Core;
using KekLib2D.Core.Input;
using KekLib3D;
using KekLib3D.Base;
using KekLib3D.Components;
using KekLib3D.Graphics;
using KekLib3D.Voxels.Rendering;
using KekLib3D.Voxels.Serialization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Sandbox.Rendering;
using Sandbox.Serialization;
using Sandbox.UI;
using NumVec2 = System.Numerics.Vector2;
using NumVec4 = System.Numerics.Vector4;

namespace Sandbox.Scenes;

public sealed class EditorScene : SandboxScene
{
    private const float SaveFeedbackDuration = 2f;

    private readonly MapData? _initialMapData;
    private VoxelMap _preloadedMap;
    private VertexPositionNormalTexture[] _preloadedVertices;
    private short[] _preloadedIndices;
    private FpsCamera _camera;
    private PlayerWithFpsCamera _player;
    private SandboxGrid _grid;
    private VoxelMap _voxelMap;
    private VoxelRenderer _voxelRenderer;
    private VoxelHighlight _voxelHighlight;
    private VoxelController _voxelController;
    private Crosshair _crosshair;
    private UIController _menuController;
    private VoxelSelector _voxelSelector;

    private int _suppressLookFrames;
    private bool _waitForMouseButtonsUp;
    private float _saveFeedbackTimer;
    private string _saveError;

    public string MapName { get; }
    public string MapFilePath { get; }
    public MapSize MapSize { get; }
    public bool HasUnsavedChanges { get; private set; }

    private EditorScene(
        Game1 game,
        SandboxContext context,
        string mapName,
        string mapFilePath,
        MapSize mapSize,
        MapData? initialMapData,
        bool hasUnsavedChanges) : base(game, context)
    {
        MapName = mapName;
        MapFilePath = mapFilePath;
        MapSize = mapSize;
        _initialMapData = initialMapData;
        HasUnsavedChanges = hasUnsavedChanges;
    }

    public static EditorScene CreateNew(Game1 game, SandboxContext context, string mapName, int width, int height)
    {
        var path = context.MapStorage.GetMapPath(mapName);
        var size = new MapSize { Width = width, Height = height };
        return new EditorScene(game, context, mapName, path, size, initialMapData: null, hasUnsavedChanges: true);
    }

    public static EditorScene FromLoaded(Game1 game, SandboxContext context, string mapName, string filePath, MapData mapData)
    {
        return new EditorScene(game, context, mapName, filePath, mapData.MapSize, mapData, hasUnsavedChanges: false);
    }

    public static EditorScene FromPreloaded(
        Game1 game,
        SandboxContext context,
        string mapName,
        string filePath,
        MapSize mapSize,
        VoxelMap voxelMap,
        VertexPositionNormalTexture[] vertices,
        short[] indices)
    {
        var scene = new EditorScene(game, context, mapName, filePath, mapSize, initialMapData: null, hasUnsavedChanges: false)
        {
            _preloadedMap = voxelMap,
            _preloadedVertices = vertices,
            _preloadedIndices = indices
        };
        return scene;
    }

    public override void Initialize()
    {
        base.Initialize();

        var graphicsDevice = Core.GraphicsDevice;
        var settings = Context.Settings;

        _menuController = new UIController(Core.Input);
        _voxelSelector = new VoxelSelector(_menuController, Context.VoxelDataManager);

        _camera = new FpsCamera(
            graphicsDevice.PresentationParameters.BackBufferWidth,
            graphicsDevice.PresentationParameters.BackBufferHeight,
            new Vector3(0, 10, 0))
        {
            Fov = settings.Fov,
        };

        var basePlayer = new ControllablePlayer("user", Core.Input)
        {
            Speed = settings.MovingSpeed,
            IsMouseGrabbed = false,
            AreControlsEnabled = false,
        };

        _player = new PlayerWithFpsCamera(basePlayer, _camera, Core3D.BasicEffect)
        {
            MouseSensitivity = settings.MouseSensitivity,
        };

        _grid = new SandboxGrid(graphicsDevice, MapSize.Width, MapSize.Height, 1f, Color.Gray);

        _voxelRenderer = new VoxelRenderer(graphicsDevice);
        if (_preloadedMap != null)
        {
            _voxelMap = _preloadedMap;
            _voxelMap.Changed += OnVoxelMapChanged;
            _voxelRenderer.Upload(_preloadedVertices, _preloadedIndices);
            _voxelMap.ClearDirty();

            _preloadedMap = null;
            _preloadedVertices = null;
            _preloadedIndices = null;
        }
        else
        {
            _voxelMap = new VoxelMap();
            if (_initialMapData.HasValue)
            {
                _voxelMap.FromMapData(_initialMapData.Value);
            }
            _voxelMap.Changed += OnVoxelMapChanged;

            if (_voxelMap.IsDirty)
            {
                _voxelRenderer.Build(_voxelMap, Context.VoxelDataManager, Context.TextureAtlas);
                _voxelMap.ClearDirty();
            }
        }

        _voxelHighlight = new VoxelHighlight(graphicsDevice, Core3D.BasicEffect);
        _voxelController = new VoxelController(Core.Input, _voxelHighlight, _voxelMap, graphicsDevice, _camera, _grid);

        _crosshair = new Crosshair(graphicsDevice, Core.SpriteBatch)
        {
            Size = settings.CrosshairSize,
            Thickness = settings.CrosshairThickness,
            Color = new Color(settings.CrosshairColor)
        };
    }

    public override void OnEnter()
    {
        if (!_menuController.IsMenuShown)
        {
            PrepareForEditMode();
        }

        SyncInputMode();
    }

    public override void OnPause()
    {
        _player.IsMouseGrabbed = false;
        _player.AreControlsEnabled = false;
        _voxelController.IsEnabled = false;
        _voxelHighlight.Hide();
        Core.IsMouseVisible = true;
    }

    public override void OnResume()
    {
        if (!_menuController.IsMenuShown)
        {
            PrepareForEditMode();
        }

        SyncInputMode();
    }

    public void Save()
    {
        VoxelMapSerializer.SaveMap(
            MapFilePath,
            _voxelMap,
            Context.VoxelDataManager,
            new Vector2(MapSize.Width, MapSize.Height));

        HasUnsavedChanges = false;
        _saveError = null;
        _saveFeedbackTimer = SaveFeedbackDuration;
    }

    public override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_saveFeedbackTimer > 0f)
        {
            _saveFeedbackTimer = Math.Max(0f, _saveFeedbackTimer - dt);
        }

        var keyboard = Core.Input.Keyboard;
        if (keyboard.IsKeyPressed(Keys.Escape))
        {
            Core.SceneManager.Push(new PauseMenuScene(Game, Context, this));
            return;
        }

        bool ctrlHeld = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
        if (keyboard.IsKeyPressed(Keys.Enter) || (ctrlHeld && keyboard.IsKeyPressed(Keys.S)))
        {
            TrySave();
        }

        if (_waitForMouseButtonsUp
            && !Core.Input.Mouse.IsButtonDown(MouseButton.Left)
            && !Core.Input.Mouse.IsButtonDown(MouseButton.Right))
        {
            _waitForMouseButtonsUp = false;
        }

        bool wasMenuShown = _menuController.IsMenuShown;
        _menuController.Update();
        if (wasMenuShown && !_menuController.IsMenuShown)
        {
            PrepareForEditMode();
        }

        SyncInputMode();

        _player.Update(gameTime);
        _voxelController.Update(gameTime, selectedVoxelId: _voxelSelector.SelectedVoxelId);

        if (_voxelMap.IsDirty)
        {
            _voxelRenderer.Build(_voxelMap, Context.VoxelDataManager, Context.TextureAtlas);
            _voxelMap.ClearDirty();
        }
    }

    public override void Draw(GameTime gameTime)
    {
        var graphicsDevice = Core.GraphicsDevice;
        var basicEffect = Core3D.BasicEffect;

        graphicsDevice.DepthStencilState = DepthStencilState.Default;
        graphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
        graphicsDevice.SamplerStates[0] = SamplerState.PointClamp;

        basicEffect.World = Matrix.Identity;
        _player.Draw(gameTime);

        basicEffect.LightingEnabled = false;
        basicEffect.TextureEnabled = true;
        basicEffect.VertexColorEnabled = false;
        basicEffect.DiffuseColor = Vector3.One;
        basicEffect.Texture = Context.TextureAtlas.AltasTexture;

        foreach (var pass in basicEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _voxelRenderer.Draw();
        }

        basicEffect.LightingEnabled = false;
        basicEffect.TextureEnabled = false;
        basicEffect.VertexColorEnabled = true;
        basicEffect.DiffuseColor = Color.Gray.ToVector3();
        _grid.Draw(basicEffect);
        _voxelHighlight.Draw();

        _crosshair.Draw();
    }

    public override void DrawImGui(GameTime gameTime)
    {
        ImGui.SetNextWindowPos(new NumVec2(12, 12), ImGuiCond.Always);
        ImGui.SetNextWindowBgAlpha(0.55f);

        const ImGuiWindowFlags hudFlags =
            ImGuiWindowFlags.NoDecoration |
            ImGuiWindowFlags.AlwaysAutoResize |
            ImGuiWindowFlags.NoSavedSettings |
            ImGuiWindowFlags.NoFocusOnAppearing |
            ImGuiWindowFlags.NoNav |
            ImGuiWindowFlags.NoInputs |
            ImGuiWindowFlags.NoMove;

        if (ImGui.Begin("##EditorHud", hudFlags))
        {
            string dirtyMarker = HasUnsavedChanges ? "*" : string.Empty;
            ImGui.Text($"{MapName}{dirtyMarker} ({MapSize.Width}x{MapSize.Height})");

            if (_saveFeedbackTimer > 0f)
            {
                ImGui.SameLine();
                ImGui.TextColored(new NumVec4(0.4f, 1f, 0.4f, 1f), "Saved!");
            }
            else if (!string.IsNullOrEmpty(_saveError))
            {
                ImGui.TextColored(new NumVec4(1f, 0.35f, 0.35f, 1f), _saveError);
            }
        }
        ImGui.End();

        if (Core.SceneManager.ActiveScene == this)
        {
            _voxelSelector.Draw();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_voxelMap != null)
            {
                _voxelMap.Changed -= OnVoxelMapChanged;
            }

            _grid?.Dispose();
            _voxelHighlight?.Dispose();
            _crosshair?.Dispose();
            _voxelRenderer?.Dispose();
            _player?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void OnVoxelMapChanged()
    {
        HasUnsavedChanges = true;
    }

    private void TrySave()
    {
        try
        {
            Save();
        }
        catch (Exception ex)
        {
            _saveError = $"Save failed: {ex.Message}";
            Console.WriteLine(_saveError);
        }
    }

    private void PrepareForEditMode()
    {
        CenterMouse();
        _suppressLookFrames = 1;
        _waitForMouseButtonsUp = true;
    }

    private void CenterMouse()
    {
        int centerX = (int)(_camera.ScreenWidth * 0.5f);
        int centerY = (int)(_camera.ScreenHeight * 0.5f);
        Core.Input.Mouse.SetPosition(centerX, centerY);
    }

    private void SyncInputMode()
    {
        if (_menuController.IsMenuShown)
        {
            _player.IsMouseGrabbed = false;
            _player.AreControlsEnabled = false;
            _voxelController.IsEnabled = false;
            _voxelHighlight.Hide();
            Core.IsMouseVisible = true;
            return;
        }

        Core.IsMouseVisible = false;
        _player.IsMouseGrabbed = true;

        if (_suppressLookFrames > 0)
        {
            _suppressLookFrames--;
            CenterMouse();
            _player.AreControlsEnabled = false;
            _voxelController.IsEnabled = false;
            return;
        }

        _player.AreControlsEnabled = true;
        _voxelController.IsEnabled = !_waitForMouseButtonsUp;
    }
}
