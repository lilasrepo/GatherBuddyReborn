using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace RebornMaterial;

public sealed class M3WindowFold
{
	private static readonly Vector2 MaximumSize = new(10000f, 10000f);
	private static readonly string[] PercentLabels = CreatePercentLabels();

	private static string[] CreatePercentLabels()
	{
		var labels = new string[101];
		for (var i = 0; i <= 100; i++)
		{
			labels[i] = $"{i}%";
		}

		return labels;
	}

	private bool _minimized;
	private float _time;

	private bool _layout;
	private bool _settled;
	private bool _checkedLeftover;

	private Vector2 _restoreSize;
	private Vector2 _anchorOpen;
	private Vector2 _anchorFolded;

	private Vector2 _windowPos;
	private Vector2 _windowSize;
	private Vector2 _openPadding;
	private float _rounding;
	private bool _stylePushed;
	private bool _pendingMinimize;
	private bool _pendingSettingsSave;

	private Vector2 _boundsMin;
	private Vector2 _boundsMax;
	private bool _hasBounds;
	private Vector2 _barMin;
	private Vector2 _barMax;
	private bool _hasBar;
	private Vector2 _foldedBarSize;
	private bool _held;

	public bool IsMinimized => _minimized;

	public bool IsActive => _layout;

	public float Amount
	{
		get
		{
			var t = _time;
			return t < 0.5f ? 4f * t * t * t : 1f - (MathF.Pow((-2f * t) + 2f, 3f) * 0.5f);
		}
	}

	public float BarTop { get; set; }

	public bool BlocksGameInput { get; set; } = true;

	public Vector2 OpenPadding => _openPadding;

	public float Rounding => _rounding;

	public float ContentAlpha => ImGui.GetStyle().Alpha * (1f - MathF.Min(1f, Amount * 1.4f));

	private Vector2 AnchorInset => Vector2.Round(new Vector2(_openPadding.X, _openPadding.Y + BarTop));

	public void Restore()
	{
		_pendingMinimize = false;
		if (!_minimized)
		{
			return;
		}

		if (_time >= 1f)
		{
			_anchorOpen = OpenAnchorNear(_anchorFolded);
		}

		_minimized = false;
	}

	public void Minimize()
	{
		if (_minimized)
		{
			return;
		}

		if (_windowSize == Vector2.Zero)
		{
			_pendingMinimize = true;
			return;
		}

		var inset = AnchorInset;
		Toggle(new Vector2(_windowPos.X + _windowSize.X - inset.X, _windowPos.Y + inset.Y));
	}

	public void Reset()
	{
		_pendingMinimize = false;
		_pendingSettingsSave = false;
		_hasBar = false;
		if (!_layout)
		{
			return;
		}

		Restore();
		_time = 0f;
	}

	public bool Prepare(Window window, int actionCount, in M3WindowBrand brand, bool showClose = true, bool showPinned = false, bool showClickthrough = false, bool showMenu = false)
	{
		return Prepare(window, actionCount, 0, brand, showClose, showPinned, showClickthrough, showMenu);
	}

	public bool Prepare(Window window, int actionCount, int foldedActionCount, in M3WindowBrand brand, bool showClose = true, bool showPinned = false, bool showClickthrough = false, bool showMenu = false)
	{
		var style = ImGui.GetStyle();
		_openPadding = style.WindowPadding;
		_rounding = style.WindowRounding;

		if (!_checkedLeftover)
		{
			_checkedLeftover = true;
			ReopenLeftover(window);
		}

		var resting = _minimized && _time >= 1f;

		var target = _minimized ? 1f : 0f;
		if (_time != target)
		{
			var duration = M3Motion.Scaled(M3Motion.EmphasisedDuration);
			var step = duration <= 0f ? 1f : ImGui.GetIO().DeltaTime / duration;
			_time = _minimized ? MathF.Min(1f, _time + step) : MathF.Max(0f, _time - step);
		}

		KeepBarOnScreen(window, resting);

		if (!_layout)
		{
			return false;
		}

		if (_settled && !_minimized && _time <= 0f)
		{
			_layout = false;
			_settled = false;
			return true;
		}

		if (_pendingSettingsSave)
		{
			_pendingSettingsSave = false;
			if (!window.Flags.HasFlag(ImGuiWindowFlags.NoSavedSettings))
			{
				SaveSettings();
			}
		}

		var folded = Amount;
		var barSize = M3Widgets.WindowActionsSize(actionCount, foldedActionCount, brand, folded, showClose, showPinned, showClickthrough, showMenu);
		var anchor = Vector2.Lerp(_anchorOpen, _anchorFolded, folded);
		var inset = AnchorInset * (1f - folded);
		var size = Vector2.Round(Vector2.Lerp(_restoreSize, barSize, folded));

		window.Position = resting ? null : Vector2.Round(new Vector2(anchor.X + inset.X - size.X, anchor.Y - inset.Y));
		window.PositionCondition = ImGuiCond.Always;
		window.Size = (size + new Vector2(0.5f)) / ImGuiHelpers.GlobalScale;
		window.SizeCondition = ImGuiCond.Always;
		window.SizeConstraints = new WindowSizeConstraints()
		{
			MinimumSize = Vector2.One,
			MaximumSize = MaximumSize,
		};

		window.Flags |= ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoSavedSettings
			| (resting && !window.IsPinned ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoMove);
		_settled = !_minimized && _time <= 0f;

		_rounding = float.Lerp(_rounding, barSize.Y * 0.5f, folded);
		ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, _rounding);
		ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Lerp(_openPadding, Vector2.Zero, folded));
		_stylePushed = true;
		return false;
	}

	public void PopStyle()
	{
		if (_stylePushed)
		{
			ImGui.PopStyleVar(2);
			_stylePushed = false;
		}
	}

	public void BeginDraw()
	{
		PopStyle();
		_windowPos = ImGui.GetWindowPos();
		_windowSize = ImGui.GetWindowSize();
		_hasBounds = TryGetBounds(out _boundsMin, out _boundsMax);
		_held = ImGui.IsMouseDown(ImGuiMouseButton.Left) && ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows);
		M3Gamepad.ReportFocus(BlocksGameInput);
	}

	public (Vector2 Pos, Vector2 Size) OpenRect()
	{
		if (!_layout)
		{
			return (_windowPos, _windowSize);
		}

		var inset = AnchorInset;
		return (new Vector2(_anchorOpen.X + inset.X - _restoreSize.X, _anchorOpen.Y - inset.Y), _restoreSize);
	}

	public ImRaii.IEndObject BeginContent(string id, bool clickthrough = false)
	{
		var (pos, size) = OpenRect();
		ImGui.SetCursorScreenPos(pos + _openPadding);
		return ImRaii.Child(id, Vector2.Max(Vector2.One, size - (_openPadding * 2f)), false,
			ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBackground
			| (clickthrough ? ImGuiWindowFlags.NoInputs : ImGuiWindowFlags.None));
	}

	public int DrawBar(string id, ReadOnlySpan<M3WindowAction> actions, in M3WindowBrand brand, out bool closed, Vector4? fill = null, string closeTooltip = "Close")
	{
		return DrawBar(id, actions, default, brand, true, false, false, false, out _, out closed, out _, out _, fill, closeTooltip);
	}

	public int DrawBar(string id, ReadOnlySpan<M3WindowAction> actions, ReadOnlySpan<TitleBarButton> titleButtons, in M3WindowBrand brand, bool showClose, bool showPinned, bool showClickthrough, bool showMenu, out bool unpinned, out bool closed, out bool menuClicked, out bool unclickthrough, Vector4? fill = null, string closeTooltip = "Close", bool clickthrough = false)
	{
		return DrawBar(id, actions, titleButtons, default, brand, showClose, showPinned, showClickthrough, showMenu, out unpinned, out closed, out menuClicked, out unclickthrough, out _, fill, closeTooltip, clickthrough);
	}

	public int DrawBar(string id, ReadOnlySpan<M3WindowAction> actions, ReadOnlySpan<TitleBarButton> titleButtons, ReadOnlySpan<M3WindowAction> foldedActions, in M3WindowBrand brand, bool showClose, bool showPinned, bool showClickthrough, bool showMenu, out bool unpinned, out bool closed, out bool menuClicked, out bool unclickthrough, out int foldedPressed, Vector4? fill = null, string closeTooltip = "Close", bool clickthrough = false)
	{
		if (_pendingMinimize)
		{
			_pendingMinimize = false;
			_foldedBarSize = M3Widgets.WindowActionsSize(actions.Length + titleButtons.Length, foldedActions.Length, brand, 1f, showClose, showPinned, showClickthrough, showMenu);
			Minimize();
		}

		var folded = Amount;

		Vector2 anchor;
		if (!_layout)
		{
			var inset = AnchorInset;
			anchor = new Vector2(_windowPos.X + _windowSize.X - inset.X, _windowPos.Y + inset.Y);
		}
		else
		{
			if (_minimized && _time >= 1f)
			{
				_anchorFolded = new Vector2(_windowPos.X + _windowSize.X, _windowPos.Y);
			}

			anchor = Vector2.Lerp(_anchorOpen, _anchorFolded, folded);
		}

		var barSize = M3Widgets.WindowActionsSize(actions.Length + titleButtons.Length, foldedActions.Length, brand, folded, showClose, showPinned, showClickthrough, showMenu);
		_barMin = new Vector2(anchor.X - barSize.X, anchor.Y);
		_barMax = new Vector2(anchor.X, anchor.Y + barSize.Y);
		_hasBar = true;
		_foldedBarSize = folded >= 1f
			? barSize
			: M3Widgets.WindowActionsSize(actions.Length + titleButtons.Length, foldedActions.Length, brand, 1f, showClose, showPinned, showClickthrough, showMenu);
		ImGui.SetCursorScreenPos(new Vector2(anchor.X - barSize.X, anchor.Y));
		using var bar = ImRaii.Child(id, barSize, false,
			ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBackground
			| (clickthrough ? ImGuiWindowFlags.NoInputs : ImGuiWindowFlags.None));
		if (!bar)
		{
			unpinned = false;
			closed = false;
			menuClicked = false;
			unclickthrough = false;
			foldedPressed = -1;
			return -1;
		}

		var pressed = M3Widgets.WindowActions(id, anchor, actions, titleButtons, foldedActions, brand, folded, showClose, showPinned, showClickthrough, showMenu, out var toggled, out closed, out unpinned, out menuClicked, out unclickthrough, out foldedPressed, fill, closeTooltip);
		if (toggled)
		{
			Toggle(anchor);
		}

		return pressed;
	}

	public static bool DrawOptionsPopup(Window window, string id, ref float? windowOpacity, ref float? backgroundBlur)
	{
		var previousOpacity = M3.SwapWindowOpacity(1f);
		try
		{
			using var menuAlpha = ImRaii.PushStyle(ImGuiStyleVar.Alpha, 1f);
			using var menu = M3Menu.Begin(id);
			if (!menu.IsOpen)
			{
				return false;
			}

			var hasTopItems = false;
			if (window.AllowPinning)
			{
				hasTopItems = true;
				if (M3Menu.Item("##opt_pin", window.IsPinned ? "Unpin window" : "Pin window", FontAwesomeIcon.Thumbtack, selected: window.IsPinned))
				{
					window.SetPinned(!window.IsPinned);
				}
			}

			if (window.AllowClickthrough)
			{
				hasTopItems = true;
				if (M3Menu.Item("##opt_clickthrough", window.IsClickthrough ? "Disable clickthrough" : "Enable clickthrough", FontAwesomeIcon.MousePointer, selected: window.IsClickthrough))
				{
					window.SetClickthrough(!window.IsClickthrough);
				}
			}

			if (M3Api13.SupportsTopMost && !window.ForceMainWindow && !ImGuiHelpers.CheckIsWindowOnMainViewport())
			{
				hasTopItems = true;
				if (M3Menu.Item("##opt_topmost", "Always on top", FontAwesomeIcon.ArrowUp, selected: window.IsTopMost))
				{
					window.IsTopMost = !window.IsTopMost;
				}
			}

			if (hasTopItems)
			{
				M3Menu.Divider();
			}

			M3Menu.Heading("Opacity");
			var opacity = windowOpacity ?? 1f;
			var pad = 12f * M3.Scale;
			ImGui.SetCursorPosX(ImGui.GetCursorPosX() + pad);
			var opacityPct = Math.Clamp((int)MathF.Round(opacity * 100f), 0, 100);
			if (M3Widgets.Slider("##opt_opacity", ref opacity, 0.1f, 1f, PercentLabels[opacityPct], 160f * M3.Scale))
			{
				windowOpacity = opacity >= 0.995f ? null : opacity;
			}

			if (windowOpacity.HasValue && M3Menu.Item("##opt_reset_opacity", "Reset opacity", FontAwesomeIcon.Undo))
			{
				windowOpacity = null;
			}

			if (window.AllowBackgroundBlur)
			{
				M3Menu.Heading("Background blur");
				var blur = backgroundBlur ?? 0f;
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + pad);
				var blurPct = Math.Clamp((int)MathF.Round(blur * 100f), 0, 100);
				if (M3Widgets.Slider("##opt_blur", ref blur, 0f, 1f, PercentLabels[blurPct], 160f * M3.Scale))
				{
					backgroundBlur = blur <= 0.005f ? null : blur;
				}

				if (backgroundBlur.HasValue && M3Menu.Item("##opt_reset_blur", "Reset blur", FontAwesomeIcon.Undo))
				{
					backgroundBlur = null;
				}
			}

			M3Menu.Divider();
			if (M3Menu.Item("##opt_reset", "Reset size & position", FontAwesomeIcon.Undo))
			{
				window.SetPinned(false);
				window.SetClickthrough(false);
				window.IsTopMost = false;
				window.BgAlpha = null;
				windowOpacity = null;
				backgroundBlur = null;
				return true;
			}

			return false;
		}
		finally
		{
			_ = M3.SwapWindowOpacity(previousOpacity);
		}
	}

	private void Toggle(Vector2 anchor)
	{
		if (_minimized)
		{
			Restore();
			return;
		}

		if (!_layout)
		{
			_restoreSize = _windowSize;
			_anchorOpen = anchor;
			_anchorFolded = anchor;
			_layout = true;
			_pendingSettingsSave = true;
		}

		_anchorFolded = ClampFoldedAnchor(_anchorFolded);
		_minimized = true;
	}

	private void KeepBarOnScreen(Window window, bool resting)
	{
		if (!_hasBar || !_hasBounds || _held)
		{
			return;
		}

		if (_layout ? !resting : !(window.IsPinned || window.IsClickthrough))
		{
			return;
		}

		var delta = BoundsOffset(_barMin, _barMax);
		if (delta == Vector2.Zero)
		{
			return;
		}

		_windowPos = Vector2.Round(_windowPos + delta);
		_barMin += delta;
		_barMax += delta;
		ImGui.SetNextWindowPos(_windowPos, ImGuiCond.Always);
	}

	private Vector2 ClampFoldedAnchor(Vector2 anchor)
	{
		if (!_hasBounds || _foldedBarSize.X <= 0f || _foldedBarSize.Y <= 0f)
		{
			return anchor;
		}

		return anchor + BoundsOffset(new Vector2(anchor.X - _foldedBarSize.X, anchor.Y), new Vector2(anchor.X, anchor.Y + _foldedBarSize.Y));
	}

	private Vector2 BoundsOffset(Vector2 min, Vector2 max)
	{
		var delta = Vector2.Zero;
		if (max.X > _boundsMax.X)
		{
			delta.X = _boundsMax.X - max.X;
		}

		if (min.X + delta.X < _boundsMin.X)
		{
			delta.X = _boundsMin.X - min.X;
		}

		if (min.Y < _boundsMin.Y)
		{
			delta.Y = _boundsMin.Y - min.Y;
		}
		else if (max.Y > _boundsMax.Y)
		{
			delta.Y = _boundsMax.Y - max.Y;
		}

		return Vector2.Round(delta);
	}

	private static bool TryGetBounds(out Vector2 min, out Vector2 max)
	{
		var main = ImGui.GetMainViewport();
		var viewport = ImGui.GetWindowViewport();
		if (viewport.IsNull)
		{
			viewport = main;
		}

		min = viewport.WorkPos;
		max = viewport.WorkPos + viewport.WorkSize;
		if (viewport.ID != main.ID)
		{
			min = main.WorkPos;
			max = main.WorkPos + main.WorkSize;
			var center = viewport.Pos + (viewport.Size * 0.5f);
			var monitors = ImGui.GetPlatformIO().Monitors;
			var bestDistSq = float.PositiveInfinity;
			for (var i = 0; i < monitors.Size; i++)
			{
				var monitor = monitors[i];
				var monitorMin = monitor.MainPos;
				var monitorMax = monitor.MainPos + monitor.MainSize;
				if (center.X >= monitorMin.X && center.X < monitorMax.X && center.Y >= monitorMin.Y && center.Y < monitorMax.Y)
				{
					min = monitor.WorkPos;
					max = monitor.WorkPos + monitor.WorkSize;
					break;
				}

				var clamped = Vector2.Clamp(center, monitorMin, monitorMax);
				var distSq = Vector2.DistanceSquared(center, clamped);
				if (distSq < bestDistSq)
				{
					bestDistSq = distSq;
					min = monitor.WorkPos;
					max = monitor.WorkPos + monitor.WorkSize;
				}
			}
		}

		return max.X > min.X && max.Y > min.Y;
	}

	private static unsafe void SaveSettings()
	{
		var path = ImGui.GetIO().IniFilename;
		if (path != null)
		{
			ImGui.SaveIniSettingsToDisk(path);
		}
	}

	private void ReopenLeftover(Window window)
	{
		var existing = ImGuiP.FindWindowByName(window.WindowName);
		if (existing.IsNull
			|| !existing.Flags.HasFlag(ImGuiWindowFlags.NoSavedSettings)
			|| window.Flags.HasFlag(ImGuiWindowFlags.NoSavedSettings))
		{
			return;
		}

		var saved = ImGuiP.FindWindowSettings(existing.ID);
		var size = saved.IsNull ? Vector2.Zero : new Vector2(saved.Size.X, saved.Size.Y);
		if (size.X <= 0f || size.Y <= 0f)
		{
			if (window.Size is not { } fallback)
			{
				return;
			}

			size = Vector2.Round(fallback * ImGuiHelpers.GlobalScale);
		}

		var corner = new Vector2(existing.Pos.X + existing.SizeFull.X, existing.Pos.Y);
		ImGuiP.SetWindowPos(existing, OpenPositionNear(corner, size), ImGuiCond.Always);
		ImGuiP.SetWindowSize(existing, size, ImGuiCond.Always);
	}

	private Vector2 OpenAnchorNear(Vector2 folded)
	{
		var pos = OpenPositionNear(folded, _restoreSize);
		var inset = AnchorInset;
		return new Vector2(pos.X + _restoreSize.X - inset.X, pos.Y + inset.Y);
	}

	private Vector2 OpenPositionNear(Vector2 folded, Vector2 size)
	{
		var inset = AnchorInset;
		var pos = new Vector2(folded.X + inset.X - size.X, folded.Y - inset.Y);

		Vector2 min;
		Vector2 max;
		if (_hasBounds)
		{
			min = _boundsMin;
			max = _boundsMax;
		}
		else
		{
			var viewport = ImGuiP.GetCurrentWindowRead().IsNull ? default : ImGui.GetWindowViewport();
			if (viewport.IsNull)
			{
				viewport = ImGui.GetMainViewport();
			}

			min = viewport.WorkPos;
			max = viewport.WorkPos + viewport.WorkSize;
		}

		if (folded.X >= min.X && folded.X <= max.X && folded.Y >= min.Y && folded.Y <= max.Y)
		{
			pos.X = Math.Clamp(pos.X, min.X, MathF.Max(min.X, max.X - size.X));
			pos.Y = Math.Clamp(pos.Y, min.Y, MathF.Max(min.Y, max.Y - size.Y));
		}

		return pos;
	}
}
