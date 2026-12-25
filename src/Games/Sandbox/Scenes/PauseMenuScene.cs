using System;
using ImGuiNET;
using KekLib2D.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sandbox.UI;
using NumVec2 = System.Numerics.Vector2;
using NumVec4 = System.Numerics.Vector4;

namespace Sandbox.Scenes;

public sealed class PauseMenuScene(Game1 game, SandboxContext context, EditorScene editor) : SandboxScene(game, context)
{
    private const string UnsavedModalId = "Unsaved Changes";
    private const float StatusDuration = 2f;

    private readonly EditorScene _editor = editor;
    private readonly MapListModal _mapListModal = new(context.MapStorage);

    private Action _pendingAction;
    private bool _openUnsavedModal;
    private bool _closeUnsavedModal;
    private bool _isUnsavedModalOpen;

    private string _statusMessage;
    private bool _statusIsError;
    private float _statusTimer;

    public override bool DrawBelow => true;
    public override bool UpdateBelow => false;

    public override void OnEnter()
    {
        Core.IsMouseVisible = true;
    }

    public override void Update(GameTime gameTime)
    {
        if (_statusTimer > 0f)
        {
            _statusTimer = Math.Max(0f, _statusTimer - (float)gameTime.ElapsedGameTime.TotalSeconds);
            if (_statusTimer <= 0f)
            {
                _statusMessage = null;
            }
        }

        if (Core.Input.Keyboard.IsKeyPressed(Keys.Escape))
        {
            if (_isUnsavedModalOpen)
            {
                _closeUnsavedModal = true;
            }
            else if (_mapListModal.IsOpen)
            {
                _mapListModal.RequestClose();
            }
            else
            {
                Core.SceneManager.Pop();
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

        if (ImGui.Begin("Paused", ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoCollapse))
        {
            string dirtyMarker = _editor.HasUnsavedChanges ? "*" : string.Empty;
            ImGui.TextDisabled($"{_editor.MapName}{dirtyMarker}");
            ImGui.Spacing();

            if (ImGui.Button("Resume", new NumVec2(180, 0)))
            {
                Core.SceneManager.Pop();
            }

            if (ImGui.Button("Save Map", new NumVec2(180, 0)))
            {
                if (TrySaveEditor())
                {
                    SetStatus("Saved!", isError: false);
                }
            }

            if (ImGui.Button("Load Map", new NumVec2(180, 0)))
            {
                _mapListModal.Open();
            }

            if (ImGui.Button("Main Menu", new NumVec2(180, 0)))
            {
                TryLeave(() => Core.SceneManager.Replace(new MainMenuScene(Game, Context)));
            }

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            if (ImGui.Button("Exit", new NumVec2(180, 0)))
            {
                TryLeave(() => Core.Exit());
            }

            if (!string.IsNullOrEmpty(_statusMessage))
            {
                ImGui.Spacing();
                var color = _statusIsError
                    ? new NumVec4(1f, 0.35f, 0.35f, 1f)
                    : new NumVec4(0.4f, 1f, 0.4f, 1f);
                ImGui.TextColored(color, _statusMessage);
            }
        }
        ImGui.End();

        _mapListModal.Draw(mapName => TryLeave(() => LoadAndReplace(mapName)), center);
        DrawUnsavedChangesModal(center);
    }

    private void TryLeave(Action action)
    {
        if (!_editor.HasUnsavedChanges)
        {
            action();
            return;
        }

        _pendingAction = action;
        _openUnsavedModal = true;
        _closeUnsavedModal = false;
    }

    private void DrawUnsavedChangesModal(NumVec2 viewportCenter)
    {
        if (_openUnsavedModal)
        {
            ImGui.OpenPopup(UnsavedModalId);
            _openUnsavedModal = false;
            _isUnsavedModalOpen = true;
        }

        ImGui.SetNextWindowPos(viewportCenter, ImGuiCond.Always, new NumVec2(0.5f, 0.5f));

        bool isVisible = true;
        if (ImGui.BeginPopupModal(UnsavedModalId, ref isVisible, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoMove))
        {
            _isUnsavedModalOpen = true;

            if (_closeUnsavedModal || !isVisible)
            {
                _pendingAction = null;
                _closeUnsavedModal = false;
                _isUnsavedModalOpen = false;
                ImGui.CloseCurrentPopup();
                ImGui.EndPopup();
                return;
            }

            ImGui.Text($"'{_editor.MapName}' has unsaved changes.");
            ImGui.Text("Save before continuing?");
            ImGui.Spacing();

            if (ImGui.Button("Save & Continue"))
            {
                if (TrySaveEditor())
                {
                    var action = _pendingAction;
                    _pendingAction = null;
                    _isUnsavedModalOpen = false;
                    ImGui.CloseCurrentPopup();
                    ImGui.EndPopup();
                    action?.Invoke();
                    return;
                }

                _pendingAction = null;
                _isUnsavedModalOpen = false;
                ImGui.CloseCurrentPopup();
                ImGui.EndPopup();
                return;
            }

            ImGui.SameLine();

            if (ImGui.Button("Discard & Continue"))
            {
                var action = _pendingAction;
                _pendingAction = null;
                _isUnsavedModalOpen = false;
                ImGui.CloseCurrentPopup();
                ImGui.EndPopup();
                action?.Invoke();
                return;
            }

            ImGui.SameLine();

            if (ImGui.Button("Cancel"))
            {
                _pendingAction = null;
                _isUnsavedModalOpen = false;
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }
        else if (!_openUnsavedModal)
        {
            _isUnsavedModalOpen = false;
        }
    }

    private bool TrySaveEditor()
    {
        try
        {
            _editor.Save();
            return true;
        }
        catch (Exception ex)
        {
            SetStatus($"Save failed: {ex.Message}", isError: true);
            return false;
        }
    }

    private void LoadAndReplace(string mapName)
    {
        Core.SceneManager.Replace(new MapLoadingScene(Game, Context, mapName));
    }

    private void SetStatus(string message, bool isError)
    {
        _statusMessage = message;
        _statusIsError = isError;
        _statusTimer = isError ? 5f : StatusDuration;
    }
}
