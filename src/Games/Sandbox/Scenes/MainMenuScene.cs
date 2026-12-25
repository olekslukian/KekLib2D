using ImGuiNET;
using KekLib2D.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sandbox.Serialization;
using Sandbox.UI;
using NumVec2 = System.Numerics.Vector2;
using NumVec4 = System.Numerics.Vector4;

namespace Sandbox.Scenes;

public sealed class MainMenuScene(Game1 game, SandboxContext context) : SandboxScene(game, context)
{
    private const string NewMapPopupId = "New Map Settings";

    private readonly NewMapSettings _newMapSettings = new();
    private readonly MapListModal _mapListModal = new(context.MapStorage);

    private bool _openNewMapModal;
    private bool _closeNewMapModal;
    private bool _isNewMapModalOpen;
    private bool _confirmOverwrite;
    private string _newMapError;

    public override void OnEnter()
    {
        Core.IsMouseVisible = true;
    }

    public override void Update(GameTime gameTime)
    {
        if (Core.Input.Keyboard.IsKeyPressed(Keys.Escape))
        {
            if (_isNewMapModalOpen)
            {
                _closeNewMapModal = true;
            }
            else if (_mapListModal.IsOpen)
            {
                _mapListModal.RequestClose();
            }
        }
    }

    public override void Draw(GameTime gameTime)
    {
    }

    public override void DrawImGui(GameTime gameTime)
    {
        var bounds = Game.Window.ClientBounds;
        var center = new NumVec2(bounds.Width * 0.5f, bounds.Height * 0.5f);

        ImGui.SetNextWindowPos(center, ImGuiCond.Always, new NumVec2(0.5f, 0.5f));

        if (ImGui.Begin("Voxel Editor", ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoCollapse))
        {
            if (ImGui.Button("New Map", new NumVec2(180, 0)))
            {
                _newMapError = null;
                _confirmOverwrite = false;
                _openNewMapModal = true;
                _closeNewMapModal = false;
            }

            if (ImGui.Button("Load Map", new NumVec2(180, 0)))
            {
                _mapListModal.Open();
            }

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            if (ImGui.Button("Exit", new NumVec2(180, 0)))
            {
                Core.Exit();
            }
        }
        ImGui.End();

        DrawNewMapModal(center);
        _mapListModal.Draw(HandleLoadMap, center);
    }

    private void DrawNewMapModal(NumVec2 viewportCenter)
    {
        if (_openNewMapModal)
        {
            ImGui.OpenPopup(NewMapPopupId);
            _openNewMapModal = false;
            _isNewMapModalOpen = true;
        }

        ImGui.SetNextWindowPos(viewportCenter, ImGuiCond.Always, new NumVec2(0.5f, 0.5f));

        bool isVisible = true;
        if (ImGui.BeginPopupModal(NewMapPopupId, ref isVisible, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoMove))
        {
            _isNewMapModalOpen = true;

            if (_closeNewMapModal || !isVisible)
            {
                ImGui.CloseCurrentPopup();
                _closeNewMapModal = false;
                _isNewMapModalOpen = false;
                ImGui.EndPopup();
                return;
            }

            string name = _newMapSettings.Name;
            int width = _newMapSettings.Width;
            int height = _newMapSettings.Height;

            if (ImGui.InputText("Name", ref name, 100))
            {
                _newMapSettings.Name = name;
                _confirmOverwrite = false;
                _newMapError = null;
            }

            if (ImGui.InputInt("Width", ref width))
            {
                _newMapSettings.Width = width;
                _newMapError = null;
            }

            if (ImGui.InputInt("Height", ref height))
            {
                _newMapSettings.Height = height;
                _newMapError = null;
            }

            bool nameValid = MapStorage.TryValidateMapName(_newMapSettings.Name, out var normalizedName, out var nameError);
            bool alreadyExists = nameValid && Context.MapStorage.MapExists(normalizedName);

            if (alreadyExists)
            {
                ImGui.Spacing();
                ImGui.TextColored(new NumVec4(1f, 0.85f, 0.2f, 1f), $"Map '{normalizedName}' already exists and will be overwritten.");
                ImGui.Checkbox("Confirm overwrite", ref _confirmOverwrite);
            }

            if (!string.IsNullOrEmpty(_newMapError))
            {
                ImGui.Spacing();
                ImGui.TextColored(new NumVec4(1f, 0.35f, 0.35f, 1f), _newMapError);
            }

            ImGui.Spacing();

            if (ImGui.Button("Create"))
            {
                if (!nameValid)
                {
                    _newMapError = nameError;
                }
                else if (_newMapSettings.Width <= 0 || _newMapSettings.Height <= 0)
                {
                    _newMapError = "Width and height must be greater than 0.";
                }
                else if (alreadyExists && !_confirmOverwrite)
                {
                    _newMapError = "Confirm overwrite or choose a different map name.";
                }
                else
                {
                    _isNewMapModalOpen = false;
                    ImGui.CloseCurrentPopup();
                    Core.SceneManager.Replace(EditorScene.CreateNew(
                        Game,
                        Context,
                        normalizedName,
                        _newMapSettings.Width,
                        _newMapSettings.Height));
                    ImGui.EndPopup();
                    return;
                }
            }

            ImGui.SameLine();

            if (ImGui.Button("Cancel"))
            {
                _isNewMapModalOpen = false;
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }
        else if (!_openNewMapModal)
        {
            _isNewMapModalOpen = false;
        }
    }

    private void HandleLoadMap(string mapName)
    {
        Core.SceneManager.Replace(new MapLoadingScene(Game, Context, mapName));
    }
}

public class NewMapSettings
{
    public string Name { get; set; } = "new_map";
    public int Width { get; set; } = 100;
    public int Height { get; set; } = 100;
}
