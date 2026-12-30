using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public readonly record struct M3DialogAction(
	string Label,
	M3ButtonStyle Style = M3ButtonStyle.Text,
	FontAwesomeIcon Icon = FontAwesomeIcon.None,
	bool Enabled = true);

public static class M3Dialog
{
	private const uint BlockConfirmFrame = 0x4D334346;

	private const ImGuiWindowFlags Flags = ImGuiWindowFlags.AlwaysAutoResize
		| ImGuiWindowFlags.NoTitleBar
		| ImGuiWindowFlags.NoSavedSettings;

	public static void Open(string id)
	{
		ImGui.OpenPopup(id);
	}

	public static Scope Begin(string id, string headline, string? supporting = null, FontAwesomeIcon icon = FontAwesomeIcon.None, float width = 360f, bool dismissible = true)
	{
		var scale = M3.Scale;

		ImGui.SetNextWindowSizeConstraints(new Vector2(width * scale, 0f), new Vector2(MathF.Max(width, 560f) * scale, 720f * scale));
		KeepOnTop();

		var previousOpacity = M3.SwapWindowOpacity(1f);
		var s = M3.Scheme;
		PushOpaque(s);

		bool open;
		using (ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, new Vector2(24f, 24f) * scale)
			.Push(ImGuiStyleVar.WindowRounding, M3.ShapeExtraLarge))
		{
			open = ImGui.BeginPopupModal(id, Flags);
		}

		if (!open)
		{
			PopOpaque(previousOpacity);
			return default;
		}

		M3.CaptureEscape();
		if (ConfirmPressed() && !CanConfirm())
		{
			ImGui.GetStateStorage().SetInt(BlockConfirmFrame, ImGui.GetFrameCount());
		}

		if (dismissible && ImGui.IsKeyPressed(ImGuiKey.Escape, false) && !ImGui.IsAnyItemActive()
			&& ImGui.IsWindowFocused(ImGuiFocusedFlags.ChildWindows | ImGuiFocusedFlags.NoPopupHierarchy))
		{
			ImGui.CloseCurrentPopup();
		}

		var contentWidth = ImGui.GetContentRegionAvail().X;
		var centred = icon != FontAwesomeIcon.None;

		if (centred)
		{
			var iconSize = M3Draw.MeasureIcon(icon);
			var origin = ImGui.GetCursorScreenPos();
			ImGui.Dummy(new Vector2(contentWidth, iconSize.Y));
			M3Draw.Icon(ImGui.GetWindowDrawList(), icon, new Vector2(origin.X + ((contentWidth - iconSize.X) * 0.5f), origin.Y), s.Secondary);
			ImGui.Dummy(new Vector2(0f, 8f * scale));
		}

		using (ImRaii.PushFont(M3.HeadlineSmall))
		{
			var headlineWidth = ImGui.CalcTextSize(headline).X;
			if (centred && headlineWidth <= contentWidth)
			{
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ((contentWidth - headlineWidth) * 0.5f));
				ImGui.TextUnformatted(headline);
			}
			else
			{
				M3Draw.TextWrapped(headline);
			}
		}

		if (!string.IsNullOrEmpty(supporting))
		{
			ImGui.Dummy(new Vector2(0f, 8f * scale));
			using var color = ImRaii.PushColor(ImGuiCol.Text, M3.TextColor(s.OnSurfaceVariant));
			M3Draw.TextWrapped(supporting);
		}

		ImGui.Dummy(new Vector2(0f, 8f * scale));
		return new Scope(true, previousOpacity);
	}

	private static void PushOpaque(M3Scheme scheme)
	{
		ImGui.PushStyleVar(ImGuiStyleVar.Alpha, 1f);
		ImGui.PushStyleColor(ImGuiCol.PopupBg, M3.Alpha(scheme.SurfaceContainerHigh, 1f));
		ImGui.PushStyleColor(ImGuiCol.Text, M3.TextColor(scheme.OnSurface));
		ImGui.PushStyleColor(ImGuiCol.TextDisabled, M3.TextColor(scheme.OnSurfaceVariant, M3.DisabledContent));
	}

	private static void PopOpaque(float previousOpacity)
	{
		ImGui.PopStyleColor(3);
		ImGui.PopStyleVar();
		_ = M3.SwapWindowOpacity(previousOpacity);
	}

	private static unsafe void KeepDimBehind()
	{
		ImGui.PushFont(default);
		ImGui.GetWindowDrawList().PushTextureID(ImGui.GetDrawListSharedData().TexIdCommon);
		ImGui.PopFont();
	}

	private static unsafe void KeepOnTop()
	{
		var host = ImGui.GetWindowViewport();
		if (host.IsNull)
		{
			host = ImGui.GetMainViewport();
		}

		ImGui.SetNextWindowPos(host.Pos + (host.Size * 0.5f), ImGuiCond.Appearing, new Vector2(0.5f));

		var windowClass = new ImGuiWindowClass
		{
			ParentViewportId = uint.MaxValue,
			ViewportFlagsOverrideSet = ImGui.GetPlatformIO().Viewports.Size > 1
				? ImGuiViewportFlags.NoAutoMerge | ImGuiViewportFlags.TopMost
				: ImGuiViewportFlags.None,
		};
		ImGui.SetNextWindowClass(new ImGuiWindowClassPtr(&windowClass));
	}

	public static int Actions(ReadOnlySpan<M3DialogAction> actions)
	{
		return Actions(actions, true);
	}

	public static int Actions(ReadOnlySpan<M3DialogAction> actions, bool closeOnPress)
	{
		return Actions(actions, closeOnPress, -1);
	}

	public static int Actions(ReadOnlySpan<M3DialogAction> actions, bool closeOnPress, int defaultAction)
	{
		var gap = M3.Space2;
		if (defaultAction < 0)
		{
			for (var i = actions.Length - 1; i >= 0; i--)
			{
				if (actions[i].Enabled && actions[i].Style == M3ButtonStyle.Filled)
				{
					defaultAction = i;
					break;
				}
			}
		}

		ImGui.Dummy(new Vector2(0f, M3.Space3));
		var left = ImGui.GetCursorPosX();
		var available = MathF.Max(1f, ImGui.GetContentRegionAvail().X);
		var appearing = ImGui.IsWindowAppearing();

		var pressed = -1;
		var widths = actions.Length <= 16 ? stackalloc float[actions.Length] : new float[actions.Length];
		for (var i = 0; i < actions.Length; i++)
		{
			widths[i] = MathF.Min(M3Widgets.ButtonWidth(actions[i].Icon, actions[i].Label), available);
		}

		var rowStart = 0;
		while (rowStart < actions.Length)
		{
			var rowEnd = rowStart;
			var rowWidth = 0f;
			while (rowEnd < actions.Length)
			{
				var width = widths[rowEnd];
				var next = rowWidth + (rowEnd > rowStart ? gap : 0f) + width;
				if (rowEnd > rowStart && next > available)
				{
					break;
				}

				rowWidth = next;
				rowEnd++;
			}

			ImGui.SetCursorPosX(left + MathF.Max(0f, available - rowWidth));
			for (var i = rowStart; i < rowEnd; i++)
			{
				if (i > rowStart)
				{
					ImGui.SameLine(0f, gap);
				}

				var action = actions[i];
				if (appearing && i == defaultAction)
				{
					ImGui.SetKeyboardFocusHere();
				}

				ImGui.PushID(i);
				var clicked = M3Widgets.Button("##dialog_action", action.Label, action.Style, action.Icon, widths[i], action.Enabled);
				ImGui.PopID();
				if (clicked)
				{
					pressed = i;
				}
			}

			rowStart = rowEnd;
		}

		if (pressed < 0 && defaultAction >= 0 && defaultAction < actions.Length && actions[defaultAction].Enabled
			&& ConfirmPressed() && CanConfirm()
			&& ImGui.GetStateStorage().GetInt(BlockConfirmFrame, -1) != ImGui.GetFrameCount())
		{
			pressed = defaultAction;
		}

		if (pressed >= 0 && closeOnPress)
		{
			ImGui.CloseCurrentPopup();
		}

		return pressed;
	}

	private static bool ConfirmPressed()
	{
		return ImGui.IsKeyPressed(ImGuiKey.Enter, false) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter, false);
	}

	private static bool CanConfirm()
	{
		return ImGui.IsWindowFocused(ImGuiFocusedFlags.ChildWindows | ImGuiFocusedFlags.NoPopupHierarchy)
			&& !ImGui.IsAnyItemActive() && !ImGui.GetIO().WantTextInput;
	}

	public struct Scope(bool open, float previousOpacity = 1f) : IDisposable
	{
		private bool _disposed;

		public readonly bool IsOpen => open;

		public void Dispose()
		{
			if (_disposed || !open)
			{
				return;
			}

			_disposed = true;
			KeepDimBehind();
			ImGui.EndPopup();
			PopOpaque(previousOpacity);
		}
	}
}
