using ImGuiNET;
using SilverSight.Sim.Design;
using SilverSight.Sim.World;

namespace SilverSight.Design;

// The level's mission (R12): shown in the properties panel when nothing is picked. A title, a briefing, and
// the objectives, each with what it asks for, what it is about, and the difficulty it starts on.
internal sealed partial class DesignerUi
{
    private static readonly string[] DifficultyNames = ["agent", "secret", "covert"];
    private string _missionTitle = string.Empty;
    private string _missionBriefing = string.Empty;
    private string _missionOf = string.Empty;

    private void DrawMission(LevelDef level)
    {
        ImGui.SeparatorText("Mission");
        if (level.Mission is not MissionDef mission)
        {
            ImGui.TextWrapped("This level is only a place. Add an objective to make it a mission.");
            if (ImGui.Button("Add an objective"))
            {
                editor.Apply("Add objective", LevelEdit.AddObjective(level, new ObjectiveDef(string.Empty, ObjectiveKind.Reach, "Get there")));
            }

            return;
        }

        // The boxes are filled from the level when it changes under them (an undo, another level opened).
        string stamp = $"{level.Id}/{mission.Title}/{mission.Briefing.Length}/{string.Join('|', mission.Briefing)}";
        if (_missionOf != stamp)
        {
            _missionOf = stamp;
            _missionTitle = mission.Title;
            _missionBriefing = string.Join("\n\n", mission.Briefing);
        }

        ImGui.PushItemWidth(200f);
        if (ImGui.InputText("title", ref _missionTitle, 60, OnEnter))
        {
            editor.Apply("Change title", LevelEdit.SetMission(level, mission with { Title = _missionTitle.Trim() }));
        }

        float target = mission.TargetSeconds;
        if (Number("time to beat (s)", ref target, 30f))
        {
            editor.Apply("Change target time", LevelEdit.SetMission(level, mission with { TargetSeconds = MathF.Max(0f, target) }));
        }

        ImGui.PopItemWidth();
        ImGui.TextDisabled("Briefing: a blank line between paragraphs.");
        ImGui.InputTextMultiline("##briefing", ref _missionBriefing, 2000, new System.Numerics.Vector2(-1f, 90f));
        if (ImGui.IsItemDeactivatedAfterEdit())
        {
            string[] paragraphs = [.. _missionBriefing.Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(text => text.Replace('\n', ' '))];
            editor.Apply("Change briefing", LevelEdit.SetMission(level, mission with { Briefing = paragraphs }));
        }

        for (int i = 0; i < mission.Objectives.Length; i++)
        {
            ObjectiveDef objective = mission.Objectives[i];
            ImGui.PushID(objective.Id);
            if (ImGui.TreeNode($"{i + 1}. {objective.Text}###node"))
            {
                DrawObjective(level, mission, objective);
                ImGui.TreePop();
            }

            ImGui.PopID();
        }

        if (ImGui.Button("Add an objective"))
        {
            editor.Apply("Add objective", LevelEdit.AddObjective(level, new ObjectiveDef(string.Empty, ObjectiveKind.Reach, "Get there")));
        }

        ImGui.SameLine();
        if (ImGui.Button("No mission"))
        {
            editor.Apply("Remove mission", LevelEdit.SetMission(level, null));
        }
    }

    private void DrawObjective(LevelDef level, MissionDef mission, ObjectiveDef objective)
    {
        void Set(Func<ObjectiveDef, ObjectiveDef> change) => editor.Apply("Change objective", LevelEdit.ChangeObjective(level, objective.Id, change));
        ImGui.PushItemWidth(190f);
        ImGui.TextDisabled($"id: {objective.Id}");

        string text = objective.Text;
        if (ImGui.InputText("says", ref text, 80, OnEnter))
        {
            Set(o => o with { Text = text.Trim() });
        }

        ObjectiveKind kind = Choose("asks for", objective.Kind);
        if (kind != objective.Kind)
        {
            Set(o => o with { Kind = kind });
        }

        ImGui.TextWrapped(kind switch
        {
            ObjectiveKind.Reach or ObjectiveKind.Escape => "Targets: room names.",
            ObjectiveKind.Collect => "Targets: item names, or what a safe or terminal hands over.",
            ObjectiveKind.Use or ObjectiveKind.Open => "Targets: device names.",
            ObjectiveKind.Disable => "Targets: cameras, lights, lamps, beams, alarm buttons.",
            ObjectiveKind.Destroy => "Targets: devices or drums.",
            ObjectiveKind.Rescue => "Targets: hostages by name, or none for all of them.",
            ObjectiveKind.Avoid => "A rule. No targets.",
            _ => "Targets: people by name.",
        });

        if (kind != ObjectiveKind.Avoid)
        {
            string targets = string.Join(", ", objective.Targets);
            if (ImGui.InputText("targets", ref targets, 300, OnEnter))
            {
                Set(o => o with { Targets = [.. targets.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)] });
            }
        }
        else
        {
            AvoidRule rule = Choose("forbids", objective.Rule);
            if (rule != objective.Rule)
            {
                Set(o => o with { Rule = rule });
            }

            string until = Other(mission, objective, "lasts until", objective.Until, "the end");
            if (until != (objective.Until ?? string.Empty))
            {
                Set(o => o with { Until = until.Length == 0 ? null : until });
            }
        }

        if (kind == ObjectiveKind.Rescue)
        {
            int count = objective.Count;
            if (ImGui.InputInt("how many (0 = all)", ref count))
            {
                Set(o => o with { Count = Math.Max(0, count) });
            }
        }

        if (ImGui.BeginCombo("from difficulty", objective.From))
        {
            foreach (string name in DifficultyNames)
            {
                if (ImGui.Selectable(name, name == objective.From) && name != objective.From)
                {
                    Set(o => o with { From = name });
                }
            }

            ImGui.EndCombo();
        }

        string after = Other(mission, objective, "given after", objective.After, "the start");
        if (after != (objective.After ?? string.Empty))
        {
            Set(o => o with { After = after.Length == 0 ? null : after });
        }

        string radio = objective.Radio ?? string.Empty;
        if (ImGui.InputText("radio line", ref radio, 80, OnEnter))
        {
            Set(o => o with { Radio = radio.Trim().Length == 0 ? null : radio.Trim() });
        }

        ImGui.PopItemWidth();
        if (ImGui.SmallButton("Up"))
        {
            editor.Apply("Move objective", LevelEdit.MoveObjective(level, objective.Id, -1));
        }

        ImGui.SameLine();
        if (ImGui.SmallButton("Down"))
        {
            editor.Apply("Move objective", LevelEdit.MoveObjective(level, objective.Id, 1));
        }

        ImGui.SameLine();
        if (ImGui.SmallButton("Remove"))
        {
            editor.Apply("Remove objective", LevelEdit.RemoveObjective(level, objective.Id));
        }
    }

    /// <summary>A drop-down of the mission's other objectives. Returns the id chosen, or empty for none.</summary>
    private static string Other(MissionDef mission, ObjectiveDef objective, string label, string? current, string none)
    {
        string chosen = current ?? string.Empty;
        if (ImGui.BeginCombo(label, current ?? none))
        {
            if (ImGui.Selectable(none, current is null))
            {
                chosen = string.Empty;
            }

            foreach (ObjectiveDef other in mission.Objectives)
            {
                if (other.Id != objective.Id && ImGui.Selectable($"{other.Id}: {other.Text}", other.Id == current))
                {
                    chosen = other.Id;
                }
            }

            ImGui.EndCombo();
        }

        return chosen;
    }
}
