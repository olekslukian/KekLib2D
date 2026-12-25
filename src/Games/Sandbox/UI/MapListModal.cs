using System;
using System.Collections.Generic;
using ImGuiNET;
using Sandbox.Serialization;
using NumVec2 = System.Numerics.Vector2;
using NumVec4 = System.Numerics.Vector4;

namespace Sandbox.UI;

public sealed class MapListModal(MapStorage mapStorage, string popupId = "Load Map")
{
    private readonly MapStorage _mapStorage = mapStorage;
    private readonly string _popupId = popupId;
    private IReadOnlyList<string> _maps = [];
    private int _selectedIndex = -1;
    private bool _shouldOpen;
    private bool _shouldClose;

    public bool IsOpen { get; private set; }

    public void Open()
    {
        _maps = _mapStorage.ListMaps();
        _selectedIndex = _maps.Count > 0 ? 0 : -1;
        _shouldOpen = true;
        _shouldClose = false;
        IsOpen = true;
    }

    public void RequestClose()
    {
        if (IsOpen)
        {
            _shouldClose = true;
        }
    }

    public void Draw(Action<string> onMapSelected, NumVec2 viewportCenter)
    {
        if (_shouldOpen)
        {
            ImGui.OpenPopup(_popupId);
            _shouldOpen = false;
        }

        ImGui.SetNextWindowPos(viewportCenter, ImGuiCond.Always, new NumVec2(0.5f, 0.5f));

        bool isVisible = true;
        if (ImGui.BeginPopupModal(_popupId, ref isVisible, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoMove))
        {
            if (_shouldClose || !isVisible)
            {
                ImGui.CloseCurrentPopup();
                _shouldClose = false;
                IsOpen = false;
                ImGui.EndPopup();
                return;
            }

            string mapToLoad = null;

            ImGui.TextDisabled(_mapStorage.MapsDirectory);
            ImGui.Spacing();

            if (ImGui.BeginChild("MapListScroll", new NumVec2(360, 220), ImGuiChildFlags.Border))
            {
                if (_maps.Count == 0)
                {
                    ImGui.TextColored(new NumVec4(0.8f, 0.8f, 0.8f, 1f), "No maps found in maps directory.");
                }
                else
                {
                    for (int i = 0; i < _maps.Count; i++)
                    {
                        bool isSelected = i == _selectedIndex;
                        if (ImGui.Selectable(_maps[i], isSelected))
                        {
                            _selectedIndex = i;
                        }

                        if (ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
                        {
                            _selectedIndex = i;
                            mapToLoad = _maps[i];
                        }
                    }
                }
            }
            ImGui.EndChild();

            ImGui.Spacing();

            bool canLoad = _selectedIndex >= 0 && _selectedIndex < _maps.Count;
            ImGui.BeginDisabled(!canLoad);
            if (ImGui.Button("Load"))
            {
                mapToLoad = _maps[_selectedIndex];
            }
            ImGui.EndDisabled();

            ImGui.SameLine();

            if (ImGui.Button("Cancel"))
            {
                ImGui.CloseCurrentPopup();
                IsOpen = false;
                ImGui.EndPopup();
                return;
            }

            if (mapToLoad != null)
            {
                ImGui.CloseCurrentPopup();
                IsOpen = false;
                ImGui.EndPopup();
                onMapSelected?.Invoke(mapToLoad);
                return;
            }

            ImGui.EndPopup();
        }
        else if (!_shouldOpen)
        {
            IsOpen = false;
        }
    }
}
