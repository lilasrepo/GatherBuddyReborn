using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using System.Runtime.InteropServices;

namespace RebornMaterial;

public abstract class M3FoldWindow : M3Window
{
	private const ImGuiWindowFlags FoldFlags = ImGuiWindowFlags.NoTitleBar
		| ImGuiWindowFlags.NoCollapse
		| ImGuiWindowFlags.NoScrollbar
		| ImGuiWindowFlags.NoScrollWithMouse;

	private static M3FoldWindow? _snackbarHost;
	private static int _snackbarDrawnFrame = -1;

	private readonly M3WindowFold _fold = new();
	private readonly string _brandLabel;
	private readonly Vector2 _defaultSize;
	private readonly WindowSizeConstraints? _defaultConstraints;
	private readonly List<TitleBarButton> _sortedTitleButtons = [];
	private int _shownActions = int.MaxValue;
	private Vector2 _headerMin;
	private Vector2 _headerMax;
	private bool _hasHeaderRect;
	private bool _allowDoubleClickFold;
	private bool _draggingHeader;
	private Vector2 _dragOffset;
	private Vector2 _lastWindowPos;
	private Vector2 _lastWindowSize;
	private float? _backgroundBlur;
	private bool _pushedBlurBg;
	private bool _resetSizeAndPos;
	private bool _foldDisabledFade;

	protected M3FoldWindow(string name, string brandLabel, Vector2 initialSize, WindowSizeConstraints? constraints = null)
		: base(name, FoldFlags)
	{
		_brandLabel = brandLabel;
		_defaultSize = initialSize;
		_defaultConstraints = constraints;
		Size = initialSize;
		SizeCondition = ImGuiCond.FirstUseEver;
		SizeConstraints = constraints;
	}

	protected string BrandLabel => _brandLabel;

	protected M3WindowBrand Brand => M3Brand.For(_brandLabel);

	protected virtual M3WindowAction[] WindowActions => [];

	protected virtual M3WindowAction[] FoldedActions => [];

	protected virtual int MinimumActions => 0;

	protected virtual ImGuiWindowFlags ExtraFlags => ImGuiWindowFlags.None;

	protected virtual bool PreventResize => false;

	protected ImGuiWindowFlags ClickthroughFlags => IsClickthrough ? ImGuiWindowFlags.NoInputs : ImGuiWindowFlags.None;

	protected virtual bool ShowWindowOptionsMenu => true;

	protected WindowSizeConstraints? DefaultConstraints => _defaultConstraints;

	public bool IsMinimized => _fold.IsMinimized;

	protected bool IsFoldActive => _fold.IsActive;

	public float? BackgroundBlur
	{
		get => _backgroundBlur;
		set => _backgroundBlur = value;
	}

	protected int TotalWindowActionCount => WindowActions.Length + TitleBarButtons.Count;

	protected int ShownActions => Math.Min(_shownActions, TotalWindowActionCount);

	public void Restore()
	{
		_fold.Restore();
	}

	public void Minimize()
	{
		_fold.Minimize();
	}

	public void OpenAndRestore()
	{
		_fold.Restore();
		if (IsOpen)
		{
			BringToFront();
		}
		else
		{
			IsOpen = true;
		}
	}

	protected sealed override void PreDrawThemed()
	{
		_hasHeaderRect = false;
		Flags = FoldFlags | ExtraFlags
			| ClickthroughFlags
			| (PreventResize ? ImGuiWindowFlags.NoResize : ImGuiWindowFlags.None)
			| (IsPinned ? ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize : ImGuiWindowFlags.None);
		PreDrawFold();
		try
		{
			if (_fold.Prepare(this, ShownActions, FoldedActions.Length, Brand, ShowCloseButton, IsPinned, IsClickthrough, ShowWindowOptionsMenu))
			{
				Position = null;
				Size = _defaultSize;
				SizeCondition = ImGuiCond.FirstUseEver;
				SizeConstraints = _defaultConstraints;
			}

			if (this.AllowBackgroundBlur && BackgroundBlur is { } blur && blur > 0f && !BgAlpha.HasValue)
			{
				ImGui.PushStyleColor(ImGuiCol.WindowBg, M3.Alpha(M3.Scheme.Surface, float.Lerp(0.97f, 0.55f, Math.Clamp(blur, 0f, 1f))));
				_pushedBlurBg = true;
			}
		}
		catch
		{
			if (_pushedBlurBg)
			{
				ImGui.PopStyleColor();
				_pushedBlurBg = false;
			}

			_fold.PopStyle();
			throw;
		}
	}

	protected sealed override void PostDrawThemed()
	{
		if (_pushedBlurBg)
		{
			ImGui.PopStyleColor();
			_pushedBlurBg = false;
		}

		_fold.PopStyle();
		if (_fold.IsActive)
		{
			if (!DisableFadeInFadeOut)
			{
				DisableFadeInFadeOut = true;
				_foldDisabledFade = true;
			}
		}
		else
		{
			ReleaseFadeOverride();
		}

		PostDrawFold();
	}

	private void ReleaseFadeOverride()
	{
		if (_foldDisabledFade)
		{
			_foldDisabledFade = false;
			DisableFadeInFadeOut = false;
		}
	}

	protected virtual void PreDrawFold()
	{
	}

	protected virtual void PostDrawFold()
	{
	}

	public override void OnClose()
	{
		if (_snackbarHost == this)
		{
			_snackbarHost = null;
			M3Snackbar.HostClosed();
		}

		_draggingHeader = false;
		_resetSizeAndPos = false;
		_fold.Reset();
		ReleaseFadeOverride();
		base.OnClose();
	}

	protected void DrawSnackbar(Vector2 areaMin, Vector2 areaMax)
	{
		if (_snackbarHost == null || !_snackbarHost.IsOpen || _snackbarHost.IsMinimized || ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows))
		{
			_snackbarHost = this;
		}

		var frame = ImGui.GetFrameCount();
		if (_snackbarHost == this && _snackbarDrawnFrame != frame)
		{
			_snackbarDrawnFrame = frame;
			M3Snackbar.Draw(areaMin, areaMax);
		}
	}

	public sealed override void Draw()
	{
		_lastWindowPos = ImGui.GetWindowPos();
		_lastWindowSize = ImGui.GetWindowSize();
		ImGuiP.GetCurrentWindow().InheritNoInputs = IsClickthrough;
		if (this.AllowBackgroundBlur && BackgroundBlur is { } blur && blur > 0f)
		{
			// porting-note(api13): ImGuiHelpers.PrependBlurBehind is Dalamud 15; never reached, AllowBackgroundBlur is false here.
		}

		_fold.BlocksGameInput = BlocksGameInput;
		_fold.BeginDraw();
		DrawAlways();

		if (_fold.Amount < 1f)
		{
			using var alpha = ImRaii.PushStyle(ImGuiStyleVar.Alpha, _fold.ContentAlpha);
			DrawBackdrop(_fold.Rounding);

			using var content = _fold.BeginContent("##fold_content", IsClickthrough);
			if (content)
			{
				DrawOpen();
			}
		}

		SortTitleBarButtons();
		var actions = WindowActions;
		var titleButtons = CollectionsMarshal.AsSpan(_sortedTitleButtons);
		var total = actions.Length + titleButtons.Length;
		var first = total - Math.Min(_shownActions, total);
		var shownActions = first < actions.Length ? actions.AsSpan(first) : default;
		var firstTitle = Math.Max(0, first - actions.Length);
		var shownTitleButtons = firstTitle < titleButtons.Length ? titleButtons[firstTitle..] : default;

		var pressed = _fold.DrawBar("##fold_actions", shownActions, shownTitleButtons, FoldedActions, Brand, ShowCloseButton, IsPinned, IsClickthrough, ShowWindowOptionsMenu,
			out var unpinned, out var closed, out var menuClicked, out var unclickthrough, out var foldedPressed, M3.Scheme.SurfaceContainerHigh, clickthrough: IsClickthrough);
		if (foldedPressed >= 0)
		{
			OnFoldedAction(foldedPressed);
		}

		if (unclickthrough)
		{
			this.SetClickthrough(false);
		}

		if (pressed >= 0)
		{
			OnWindowAction(first + pressed);
		}

		if (unpinned)
		{
			this.SetPinned(false);
		}

		if (closed)
		{
			OnCloseRequested();
		}

		if (menuClicked && ShowWindowOptionsMenu)
		{
			ImGui.OpenPopup("##m3_window_options");
		}

		ProcessHeaderInteraction();
		DrawWindowOptionsPopup();
		if (_resetSizeAndPos && !_fold.IsActive)
		{
			_resetSizeAndPos = false;
			var resetSize = _defaultSize * ImGuiHelpers.GlobalScale;
			var viewport = ImGui.GetWindowViewport();
			if (viewport.IsNull)
			{
				viewport = ImGui.GetMainViewport();
			}

			var center = Vector2.Max(viewport.WorkPos, viewport.WorkPos + ((viewport.WorkSize - resetSize) * 0.5f));
			ImGui.SetWindowSize(resetSize, ImGuiCond.Always);
			ImGui.SetWindowPos(center, ImGuiCond.Always);
		}

		DrawLast();
	}

	protected abstract void DrawOpen();

	protected virtual void DrawAlways()
	{
	}

	protected virtual void DrawLast()
	{
	}

	protected virtual void DrawBackdrop(float rounding)
	{
		var backdropAlpha = BgAlpha ?? (this.AllowBackgroundBlur && BackgroundBlur is { } blur && blur > 0f
			? float.Lerp(1f, 0.45f, Math.Clamp(blur, 0f, 1f))
			: 1f);
		M3Draw.WindowBackdrop(rounding, alpha: backdropAlpha);
	}

	protected void HandleHeaderInteraction(Vector2 min, Vector2 max, bool allowDoubleClickFold = true)
	{
		_headerMin = min;
		_headerMax = max;
		_hasHeaderRect = true;
		_allowDoubleClickFold = allowDoubleClickFold;
	}

	private void SortTitleBarButtons()
	{
		_sortedTitleButtons.Clear();
		var source = TitleBarButtons;
		for (var i = 0; i < source.Count; i++)
		{
			var button = source[i];
			var insertAt = _sortedTitleButtons.Count;
			while (insertAt > 0 && _sortedTitleButtons[insertAt - 1].Priority > button.Priority)
			{
				insertAt--;
			}

			_sortedTitleButtons.Insert(insertAt, button);
		}
	}

	private void ProcessHeaderInteraction()
	{
		if (IsClickthrough)
		{
			_draggingHeader = false;
			return;
		}

		Vector2 min;
		Vector2 max;
		bool allowDoubleClick;
		if (_fold.IsMinimized && _fold.Amount >= 1f)
		{
			min = _lastWindowPos;
			max = _lastWindowPos + _lastWindowSize;
			allowDoubleClick = true;
		}
		else if (_hasHeaderRect)
		{
			min = _headerMin;
			max = _headerMax;
			allowDoubleClick = _allowDoubleClickFold;
		}
		else
		{
			_draggingHeader = false;
			return;
		}

		var hoveringHeader = !ImGui.IsAnyItemHovered()
			&& !ImGui.IsAnyItemActive()
			&& ImGui.IsMouseHoveringRect(min, max, false)
			&& ImGui.IsWindowHovered(ImGuiHoveredFlags.ChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);

		var doubleClicked = allowDoubleClick && hoveringHeader && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left);
		if (doubleClicked)
		{
			if (IsMinimized)
			{
				Restore();
			}
			else
			{
				Minimize();
			}
		}

		if (ImGui.GetIO().ConfigWindowsMoveFromTitleBarOnly && !IsPinned && !Flags.HasFlag(ImGuiWindowFlags.NoMove))
		{
			if (!doubleClicked && hoveringHeader && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
			{
				_draggingHeader = true;
				_dragOffset = ImGui.GetMousePos() - _lastWindowPos;
			}

			if (_draggingHeader)
			{
				if (ImGui.IsMouseDown(ImGuiMouseButton.Left))
				{
					ImGui.SetWindowPos(ImGui.GetMousePos() - _dragOffset, ImGuiCond.Always);
				}
				else
				{
					_draggingHeader = false;
				}
			}
		}
		else
		{
			_draggingHeader = false;
		}
	}

	private void DrawWindowOptionsPopup()
	{
		if (!ShowWindowOptionsMenu)
		{
			return;
		}

		if (M3WindowFold.DrawOptionsPopup(this, "##m3_window_options", ref _windowOpacity, ref _backgroundBlur))
		{
			_fold.Restore();
			_resetSizeAndPos = true;
		}
	}

	protected virtual void OnWindowAction(int index)
	{
	}

	protected virtual void OnFoldedAction(int index)
	{
	}

	protected virtual void OnCloseRequested()
	{
		IsOpen = false;
	}

	protected void SetActionBar(int shownActions, float barTop)
	{
		_shownActions = shownActions;
		_fold.BarTop = barTop;
	}

	internal static void ResetSnackbarHost()
	{
		_snackbarHost = null;
		_snackbarDrawnFrame = -1;
	}
}
