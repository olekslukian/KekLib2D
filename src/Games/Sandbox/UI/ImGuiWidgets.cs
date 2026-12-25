using System;
using ImGuiNET;
using NumVec2 = System.Numerics.Vector2;

namespace Sandbox.UI;

public static class ImGuiWidgets
{
    public static void Spinner(float radius = 14f, float thickness = 3.5f, float speed = 4f)
    {
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new NumVec2(radius * 2f, radius * 2f));

        var center = new NumVec2(pos.X + radius, pos.Y + radius);
        var drawList = ImGui.GetWindowDrawList();

        uint trackColor = ImGui.GetColorU32(ImGuiCol.Border);
        drawList.AddCircle(center, radius, trackColor, 32, thickness);

        float startAngle = (float)ImGui.GetTime() * speed;
        uint arcColor = ImGui.GetColorU32(ImGuiCol.Text);

        drawList.PathClear();
        drawList.PathArcTo(center, radius, startAngle, startAngle + MathF.PI * 1.35f, 24);
        drawList.PathStroke(arcColor, ImDrawFlags.None, thickness);
    }
}
