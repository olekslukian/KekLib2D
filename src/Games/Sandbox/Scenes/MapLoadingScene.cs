using System.IO;
using System.Threading.Tasks;
using ImGuiNET;
using KekLib2D.Core;
using KekLib3D.Voxels.Rendering;
using KekLib3D.Voxels.Serialization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sandbox.Serialization;
using Sandbox.UI;
using NumVec2 = System.Numerics.Vector2;
using NumVec4 = System.Numerics.Vector4;

namespace Sandbox.Scenes;

public sealed class MapLoadingScene(Game1 game, SandboxContext context, string mapName) : SandboxScene(game, context)
{
    private sealed record LoadedMapPayload(
        string FilePath,
        MapSize MapSize,
        VoxelMap VoxelMap,
        VertexPositionNormalTexture[] Vertices,
        short[] Indices);

    private readonly string _mapName = mapName;
    private Task<LoadedMapPayload> _loadTask;
    private string _errorMessage;
    private bool _transitioned;

    public override void OnEnter()
    {
        Core.IsMouseVisible = true;
        _loadTask = Task.Run(LoadMapInBackground);
    }

    public override void Update(GameTime gameTime)
    {
        if (_transitioned || _errorMessage != null || _loadTask == null || !_loadTask.IsCompleted)
        {
            return;
        }

        if (_loadTask.IsFaulted)
        {
            _errorMessage = $"Failed to load '{_mapName}': {_loadTask.Exception?.GetBaseException().Message ?? "Unknown error"}";
            return;
        }

        _transitioned = true;
        var payload = _loadTask.Result;
        Core.SceneManager.Replace(EditorScene.FromPreloaded(
            Game,
            Context,
            _mapName,
            payload.FilePath,
            payload.MapSize,
            payload.VoxelMap,
            payload.Vertices,
            payload.Indices));
    }

    public override void Draw(GameTime gameTime)
    {
    }

    public override void DrawImGui(GameTime gameTime)
    {
        var bounds = Game.Window.ClientBounds;
        var center = new NumVec2(bounds.Width * 0.5f, bounds.Height * 0.5f);

        ImGui.SetNextWindowPos(center, ImGuiCond.Always, new NumVec2(0.5f, 0.5f));

        const ImGuiWindowFlags flags =
            ImGuiWindowFlags.AlwaysAutoResize |
            ImGuiWindowFlags.NoMove |
            ImGuiWindowFlags.NoCollapse |
            ImGuiWindowFlags.NoTitleBar;

        if (ImGui.Begin("##LoadingMap", flags))
        {
            if (!string.IsNullOrEmpty(_errorMessage))
            {
                ImGui.TextColored(new NumVec4(1f, 0.35f, 0.35f, 1f), _errorMessage);
                ImGui.Spacing();

                if (ImGui.Button("Back to Main Menu"))
                {
                    Core.SceneManager.Replace(new MainMenuScene(Game, Context));
                }
            }
            else
            {
                const float spinnerRadius = 14f;
                ImGuiWidgets.Spinner(radius: spinnerRadius, thickness: 3.5f);
                ImGui.SameLine(0f, 12f);

                float offsetY = (spinnerRadius * 2f - ImGui.GetTextLineHeight()) * 0.5f;
                ImGui.SetCursorPosY(ImGui.GetCursorPosY() + offsetY);
                ImGui.Text($"Loading '{_mapName}'...");
            }
        }
        ImGui.End();
    }

    private LoadedMapPayload LoadMapInBackground()
    {
        var path = Context.MapStorage.GetMapPath(_mapName);
        var mapData = VoxelMapSerializer.LoadMap(path);

        if (mapData.MapSize.Width <= 0 || mapData.MapSize.Height <= 0)
        {
            throw new InvalidDataException("Invalid map size.");
        }

        var voxelMap = new VoxelMap();
        voxelMap.FromMapData(mapData);

        VoxelMesher.Build(
            voxelMap,
            Context.VoxelDataManager,
            Context.TextureAtlas,
            out var vertices,
            out var indices);

        return new LoadedMapPayload(path, mapData.MapSize, voxelMap, vertices, indices);
    }
}
