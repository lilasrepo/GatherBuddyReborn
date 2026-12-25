namespace RebornMaterial;

public static partial class M3Widgets
{
	private static readonly string[] PluginCountLabels = CreatePluginCountLabels();

	private static string[] CreatePluginCountLabels()
	{
		var labels = new string[17];
		for (var i = 0; i < labels.Length; i++)
		{
			labels[i] = $"{i} plugins";
		}

		return labels;
	}

	public static Vector2 PluginPillSize(IReadOnlyList<M3PluginRequirement> plugins, bool any = false)
	{
		var (label, icon, _) = PluginPillState(plugins, any);
		return PillSize(label, icon);
	}

	public static void PluginPill(string id, IReadOnlyList<M3PluginRequirement> plugins, bool any = false)
	{
		var (label, icon, tone) = PluginPillState(plugins, any);
		DrawPluginPill(id, plugins, any, label, icon, tone, true);
	}

	public static bool RowPluginSwitch(string label, ref bool value, IReadOnlyList<M3PluginRequirement> plugins, string? supporting = null, bool any = false,
		bool enabled = true)
	{
		var (display, id) = RowParts(label, "_switch");
		var (pillLabel, pillIcon, pillTone) = PluginPillState(plugins, any);
		var pill = PillSize(pillLabel, pillIcon);
		var switchSize = SwitchSize();
		var gap = M3.Space2;
		var controlSize = new Vector2(pill.X + gap + switchSize.X, MathF.Max(pill.Y, switchSize.Y));

		var row = M3SettingRow.Begin(display, supporting, controlSize, disabled: !enabled);
		var origin = row.ControlPosition;
		ImGui.SetCursorScreenPos(origin + new Vector2(0f, (controlSize.Y - pill.Y) * 0.5f));
		DrawPluginPill(RowParts(label, "_plugins").Id, plugins, any, pillLabel, pillIcon, pillTone, enabled);
		ImGui.SetCursorScreenPos(origin + new Vector2(pill.X + gap, (controlSize.Y - switchSize.Y) * 0.5f));
		var changed = Switch(id, ref value, enabled);
		M3SettingRow.End(row);
		return changed;
	}

	private static void DrawPluginPill(string id, IReadOnlyList<M3PluginRequirement> plugins, bool any, string label, FontAwesomeIcon icon, Vector4 tone, bool enabled)
	{
		Pill(id, label, tone, icon, enabled: enabled);
		if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
		{
			M3Tooltip.Show(M3Plugins.Describe(plugins, any));
		}
	}

	private static (string Label, FontAwesomeIcon Icon, Vector4 Tone) PluginPillState(IReadOnlyList<M3PluginRequirement> plugins, bool any)
	{
		if (plugins.Count == 0)
		{
			return ("No plugins", FontAwesomeIcon.Check, M3.Severity(M3Severity.Neutral));
		}

		var ready = any ? M3Plugins.AnyLoaded(plugins) : M3Plugins.AllLoaded(plugins);
		string label;
		if (plugins.Count == 1)
		{
			label = plugins[0].Name;
		}
		else if (any)
		{
			label = "Plugin missing";
			for (var i = 0; i < plugins.Count; i++)
			{
				if (M3Plugins.IsLoaded(plugins[i]))
				{
					label = plugins[i].Name;
					break;
				}
			}
		}
		else
		{
			label = plugins.Count < PluginCountLabels.Length ? PluginCountLabels[plugins.Count] : $"{plugins.Count} plugins";
		}

		return (label, ready ? FontAwesomeIcon.Check : FontAwesomeIcon.Times, M3.Severity(ready ? M3Severity.Success : M3Severity.Error));
	}
}
