using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace RebornMaterial;

public abstract class M3ShellWindow(string name, string idPrefix, string title, string brandLabel, Vector2 initialSize,
	WindowSizeConstraints? constraints = null) : M3FoldWindow(name, brandLabel, initialSize, constraints)
{
	private readonly List<M3Page> _pages = [];
	private readonly List<M3Page> _visible = [];
	private readonly List<string?> _badges = [];
	private readonly List<M3Page> _navigable = [];
	private readonly List<string?> _navBadges = [];
	private readonly List<M3NavItem> _navItems = [];
	private readonly string _title = title;
	private readonly string _idPrefix = idPrefix;
	private readonly string _navId = $"##{idPrefix}_nav";
	private readonly string _navItemsId = $"{idPrefix}_nav";
	private readonly string _navListId = $"##{idPrefix}_nav_list";
	private readonly string _brandId = $"##{idPrefix}_brand";
	private readonly string _searchId = $"##{idPrefix}_search";
	private readonly string _searchToggleId = $"##{idPrefix}_search_toggle";
	private readonly string _clearSearchId = $"##{idPrefix}_clear_search";
	private readonly string _bodyId = $"##{idPrefix}_body";
	private readonly string _searchContentId = $"##{idPrefix}_page_search";
	private M3Page? _page;
	private bool _pageShown;
	private int _visibleFrame = -1;
	private int _drawerSignature;
	private float _drawerWidest;
	private M3Page? _contentIdPage;
	private string _contentId = string.Empty;
	private string _loggedPageError = string.Empty;
	private string _version = string.Empty;
	private string _versionSource = string.Empty;
	private double _brandPressStart = -1;
	private bool _brandHeld;

	private string _searchText = string.Empty;
	private bool _railSearch;
	private bool _focusSearch;

	private static float Scale => M3.Scale;

	public string CurrentPageId => CurrentPage?.Id ?? string.Empty;

	protected M3Page? CurrentPage
	{
		get
		{
			if (_page != null && IsShown(_page))
			{
				return _page;
			}

			_page = null;
			foreach (var page in _pages)
			{
				if (IsShown(page) && (page.InNavigation || _page == null))
				{
					_page = page;
					if (page.InNavigation)
					{
						break;
					}
				}
			}

			if (_page != null)
			{
				var changed = _pageShown;
				_pageShown = true;
				if (changed)
				{
					OnPageChanged(_page);
				}
			}

			return _page;
		}
	}

	protected IReadOnlyList<M3Page> VisiblePages => _visibleFrame == ImGui.GetFrameCount() ? _visible : RefreshVisiblePages();

	private bool IsShown(M3Page page)
	{
		return _visibleFrame == ImGui.GetFrameCount() ? _visible.Contains(page) : page.IsVisible;
	}

	protected int CurrentPageIndex
	{
		get
		{
			var current = CurrentPage;
			if (current == null)
			{
				return -1;
			}

			var index = 0;
			foreach (var page in _pages)
			{
				if (page == current)
				{
					return index;
				}

				if (IsShown(page))
				{
					index++;
				}
			}

			return -1;
		}
	}

	protected virtual bool GamepadPageStepping => true;

	protected virtual string? BrandPageId => null;

	protected virtual float BrandHoldSeconds => 0f;

	protected virtual void OnBrandHeld()
	{
	}

	protected void AddPage(M3Page page)
	{
		_pages.Add(page);
		_visibleFrame = -1;
	}

	protected void SetPages(IEnumerable<M3Page> pages)
	{
		var currentId = _page?.Id;
		_pages.Clear();
		_pages.AddRange(pages);
		_visibleFrame = -1;
		_page = null;
		if (currentId != null)
		{
			foreach (var page in _pages)
			{
				if (page.Id == currentId)
				{
					_page = page;
					break;
				}
			}
		}
	}

	protected bool RemovePage(string id)
	{
		for (var i = 0; i < _pages.Count; i++)
		{
			if (_pages[i].Id != id)
			{
				continue;
			}

			if (_page == _pages[i])
			{
				_page = null;
			}

			_pages.RemoveAt(i);
			_visibleFrame = -1;
			return true;
		}

		return false;
	}

	public bool ShowPage(string id)
	{
		foreach (var page in _pages)
		{
			if (page.Id != id || !IsShown(page))
			{
				continue;
			}

			_pageShown = true;
			if (_page != page)
			{
				_page = page;
				OnPageChanged(page);
			}

			ClearSearch();
			return true;
		}

		return false;
	}

	protected virtual void OnPageChanged(M3Page page)
	{
	}

	protected bool Searching => _searchText.Length > 0;

	protected string SearchText => _searchText;

	private bool RailSearchOpen => _railSearch || Searching;

	protected virtual bool SupportsSearch => false;

	protected virtual string SearchHint => M3Localization.T("Search");

	protected virtual void OnSearchChanged(string text)
	{
	}

	protected virtual string SearchSubtitle(string text)
	{
		return string.Empty;
	}

	protected virtual void DrawSearchResults(string text)
	{
	}

	protected void ClearSearch()
	{
		if (_searchText.Length > 0)
		{
			_searchText = string.Empty;
			OnSearchChanged(_searchText);
		}

		_railSearch = false;
	}

	protected virtual void BeforeDrawShell()
	{
	}

	protected virtual float TopAppBarTrailingWidth => 0f;

	protected virtual float MinimumDrawerWidth => 190f;

	protected virtual float MaximumDrawerFraction => 0.4f;

	protected virtual void DrawTopAppBarTrailing(in M3TopAppBar.Scope bar)
	{
	}

	protected virtual void DrawPageHeader()
	{
	}

	protected virtual void DrawNavigationHeader(float width, bool expanded)
	{
	}

	protected virtual float NavigationFooterHeight(bool expanded)
	{
		return 0f;
	}

	protected virtual void DrawNavigationFooter(float width, bool expanded)
	{
	}

	protected override void DrawOpen()
	{
		BeforeDrawShell();
		RefreshVisiblePages();
		StepPageFromGamepad();

		var available = MathF.Max(1f, ImGui.GetContentRegionAvail().X);
		var leftGap = M3Style.Spacing(8f, 6f);
		var rightGap = M3Style.Spacing(16f, 12f);
		var spacing = leftGap + rightGap;
		var iconsOnly = M3.Settings.UiIconSidebar;
		var expanded = !iconsOnly && available >= 600f * Scale;
		var sidebarWidth = iconsOnly ? MathF.Min(M3Navigation.IconStripWidth, available * 0.3f)
			: expanded ? MathF.Min(DrawerWidth(), available * Math.Clamp(MaximumDrawerFraction, 0.1f, 0.6f))
			: MathF.Min(84f * Scale, available * 0.3f);

		var origin = ImGui.GetCursorScreenPos();
		var paneHeight = MathF.Max(1f, ImGui.GetContentRegionAvail().Y);
		var dividerX = origin.X + sidebarWidth + leftGap;
		ImGui.GetWindowDrawList().AddLine(new Vector2(dividerX, origin.Y), new Vector2(dividerX, origin.Y + paneHeight),
			M3.U32(M3.Scheme.OutlineVariant, 0.45f), 1f * Scale);

		DrawNavigation(sidebarWidth, expanded, iconsOnly);
		ImGui.SameLine(0f, spacing);
		DrawBody(expanded);

		DrawSnackbar(new Vector2(origin.X + sidebarWidth + spacing, origin.Y), new Vector2(origin.X + available, origin.Y + paneHeight));
	}

	private List<M3Page> RefreshVisiblePages()
	{
		_visibleFrame = -1;
		_visible.Clear();
		_badges.Clear();
		_navigable.Clear();
		_navBadges.Clear();
		foreach (var page in _pages)
		{
			if (page.IsVisible)
			{
				var badge = page.Badge;
				_visible.Add(page);
				_badges.Add(badge);
				if (page.InNavigation)
				{
					_navigable.Add(page);
					_navBadges.Add(badge);
				}
			}
		}

		_visibleFrame = ImGui.GetFrameCount();
		return _visible;
	}

	private void StepPageFromGamepad()
	{
		if (!GamepadPageStepping || Searching || _navigable.Count < 2)
		{
			return;
		}

		var step = M3Gamepad.PageStep();
		if (step == 0)
		{
			return;
		}

		var current = CurrentPage;
		var next = M3Navigation.Step(current == null ? -1 : _navigable.IndexOf(current), _navigable.Count, step);
		ShowPage(_navigable[next].Id);
	}

	private string ContentId(M3Page page)
	{
		if (_contentIdPage != page)
		{
			_contentIdPage = page;
			_contentId = $"##{_idPrefix}_page_{page.Id}";
		}

		return _contentId;
	}

	private string Version
	{
		get
		{
			var source = M3Brand.Version;
			if (source != _versionSource)
			{
				_versionSource = source;
				_version = source.Length == 0 || char.IsLetter(source[0]) ? source : $"v{source}";
			}

			return _version;
		}
	}

	private float DrawerWidth()
	{
		var signature = new HashCode();
		signature.Add(Scale);
		signature.Add(ImGui.GetFontSize());
		for (var i = 0; i < _navigable.Count; i++)
		{
			signature.Add(_navigable[i].Label);
			signature.Add(_navBadges[i]);
		}

		var hash = signature.ToHashCode();
		if (hash != _drawerSignature || _drawerWidest <= 0f)
		{
			var widest = ImGui.CalcTextSize(_title).X * 0.6f;
			for (var i = 0; i < _navigable.Count; i++)
			{
				widest = MathF.Max(widest, ImGui.CalcTextSize(_navigable[i].Label).X + (_navBadges[i] is { Length: > 0 } badge ? ImGui.CalcTextSize(badge).X + (20f * Scale) : 0f));
			}

			_drawerSignature = hash;
			_drawerWidest = widest;
		}

		return MathF.Max(MathF.Max(0f, MinimumDrawerWidth) * Scale, _drawerWidest + (24f * Scale) + M3Style.Spacing(16f, 12f) + M3Style.Spacing(14f, 10f) + (20f * Scale));
	}

	private void DrawNavigation(float width, bool expanded, bool iconsOnly)
	{
		using var child = ImRaii.Child(_navId, new Vector2(width, -1f), false,
			ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ClickthroughFlags);
		if (!child)
		{
			return;
		}

		var inner = ImGui.GetContentRegionAvail().X;
		DrawBrand(inner, expanded);
		ImGui.Dummy(new Vector2(0f, M3.Space1));
		var headerStart = ImGui.GetCursorPosY();
		DrawNavigationHeader(inner, expanded);
		if (ImGui.GetCursorPosY() > headerStart)
		{
			ImGui.Dummy(new Vector2(0f, M3.Space1));
		}


		if (SupportsSearch)
		{
			if (expanded)
			{
				DrawSearchField(inner);
			}
			else
			{
				var button = M3Widgets.IconButtonSize;
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, (inner - button) * 0.5f));
				var open = RailSearchOpen;
				if (M3Widgets.IconToggle(_searchToggleId, FontAwesomeIcon.Search, ref open, open ? M3Localization.T("Close search") : SearchHint))
				{
					if (open)
					{
						_railSearch = _focusSearch = true;
					}
					else
					{
						ClearSearch();
					}
				}
			}

			ImGui.Dummy(new Vector2(0f, M3.Space1));
		}

		var footer = NavigationFooterHeight(expanded);
		var footerRoom = footer > 0f ? footer + ImGui.GetStyle().ItemSpacing.Y : 0f;
		using (var list = ImRaii.Child(_navListId, new Vector2(-1f, MathF.Max(1f, ImGui.GetContentRegionAvail().Y - footerRoom)), false,
			(iconsOnly ? ImGuiWindowFlags.NoScrollbar : ImGuiWindowFlags.None) | ClickthroughFlags))
		{
			if (list)
			{
				DrawNavigationItems(expanded, iconsOnly);
			}
		}

		if (footer > 0f)
		{
			DrawNavigationFooter(ImGui.GetContentRegionAvail().X, expanded);
		}
	}

	private void DrawNavigationItems(bool expanded, bool iconsOnly)
	{
		var current = CurrentPage;
		var tools = M3.Scheme.Tertiary;
		var searching = Searching;
		_navItems.Clear();
		for (var i = 0; i < _navigable.Count; i++)
		{
			var page = _navigable[i];
			_navItems.Add(new M3NavItem(page.Id, page.Label, page.Icon, !searching && page == current, page.Tooltip ?? page.Description,
				page.Tool ? tools : null, _navBadges[i], page.SeparatorAfter, page.Section.Length > 0 ? page.Section : null));
		}

		if (M3Navigation.Draw(_navItemsId, _navItems, expanded, iconsOnly) is { } clicked)
		{
			ShowPage(clicked);
		}
	}

	private void DrawBrand(float width, bool expanded)
	{
		var s = M3.Scheme;
		width = MathF.Max(1f, width);
		var size = MathF.Max(1f, MathF.Min(40f * Scale, width));
		var origin = ImGui.GetCursorScreenPos();
		var height = size + (2f * M3.Space1);
		var home = BrandPage();

		var pressed = ImGui.InvisibleButton(_brandId, new Vector2(width, height));
		var hovered = ImGui.IsItemHovered();
		if (TrackBrandHold(ImGui.IsItemActive()))
		{
			pressed = false;
		}
		var drawList = ImGui.GetWindowDrawList();
		if (hovered)
		{
			if (home != null)
			{
				drawList.AddRectFilled(origin, origin + new Vector2(width, height), M3.U32(s.OnSurface, M3.StateHover), M3.ShapeMedium);
				ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
			}

			M3Tooltip.Show(home?.Label ?? _title);
		}

		M3Draw.FocusRing(origin, origin + new Vector2(width, height), M3.ShapeMedium);
		var tileMin = new Vector2(expanded ? origin.X + M3.Space2 : origin.X + ((width - size) * 0.5f), origin.Y + M3.Space1);
		M3Brand.DrawLogo(drawList, tileMin, size);

		if (expanded)
		{
			var textX = tileMin.X + size + M3.Space2;
			var textWidth = MathF.Max(1f, origin.X + width - textX - M3.Space1);
			var titleFont = M3.TitleMedium;
			float titleSize, titleHeight, versionHeight;
			string version;
			using (ImRaii.PushFont(titleFont))
			{
				var measured = ImGui.CalcTextSize(_title);
				var fit = measured.X > textWidth ? textWidth / measured.X : 1f;
				titleSize = ImGui.GetFontSize() * fit;
				titleHeight = measured.Y * fit;
			}

			using (ImRaii.PushFont(M3.LabelSmall))
			{
				version = M3Navigation.Truncate(Version, textWidth);
				versionHeight = version.Length > 0 ? ImGui.CalcTextSize(version).Y : 0f;
			}

			var gap = version.Length > 0 ? 2f * Scale : 0f;
			var top = tileMin.Y + ((size - titleHeight - versionHeight - gap) * 0.5f);
			drawList.AddText(titleFont, titleSize, new Vector2(textX, top), M3.TextU32(s.OnSurface), _title);

			if (version.Length > 0)
			{
				using var font = ImRaii.PushFont(M3.LabelSmall);
				drawList.AddText(new Vector2(textX, top + titleHeight + (2f * Scale)), M3.TextU32(s.OnSurfaceVariant, 0.9f), version);
			}
		}

		if (pressed && home != null)
		{
			ShowPage(home.Id);
		}
	}

	private M3Page? BrandPage()
	{
		if (BrandPageId is { } id)
		{
			foreach (var page in _visible)
			{
				if (page.Id == id)
				{
					return page;
				}
			}
		}

		return _navigable.Count > 0 ? _navigable[0] : null;
	}

	private bool TrackBrandHold(bool active)
	{
		var hold = BrandHoldSeconds;
		if (hold <= 0f)
		{
			return false;
		}

		if (!active)
		{
			var held = _brandHeld;
			_brandPressStart = -1;
			_brandHeld = false;
			return held;
		}

		var now = ImGui.GetTime();
		if (_brandPressStart < 0)
		{
			_brandPressStart = now;
		}
		else if (!_brandHeld && now - _brandPressStart >= hold)
		{
			_brandHeld = true;
			OnBrandHeld();
		}

		return _brandHeld;
	}

	private void DrawSearchField(float width)
	{
		if (M3Widgets.SearchField(_searchId, SearchHint, ref _searchText, width, busy: Searching))
		{
			OnSearchChanged(_searchText);
		}
	}

	private void DrawBody(bool expanded)
	{
		using var child = ImRaii.Child(_bodyId, -Vector2.One, false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ClickthroughFlags);
		if (!child)
		{
			return;
		}

		var page = CurrentPage;
		DrawTopAppBar(page);
		if (SupportsSearch && !expanded && RailSearchOpen)
		{
			_railSearch = true;
			if (_focusSearch)
			{
				_focusSearch = false;
				ImGui.SetKeyboardFocusHere();
			}

			DrawSearchField(ImGui.GetContentRegionAvail().X);
			ImGui.Dummy(new Vector2(0f, M3.Space1));
		}

		DrawPageHeader();

		var searching = Searching;
		if (!searching && page == null)
		{
			return;
		}

		var scrolls = searching || page!.Scrolls;
		using var content = ImRaii.Child(searching ? _searchContentId : ContentId(page!), -Vector2.One, false,
			(scrolls ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse) | ClickthroughFlags);
		if (!content)
		{
			return;
		}

		var cardDepth = M3Card.Depth;
		try
		{
			if (searching)
			{
				DrawSearchResults(_searchText);
			}
			else
			{
				page!.Draw();
			}
		}
		catch (Exception ex)
		{
			M3Card.RestoreDepth(cardDepth);
			var pageName = searching ? "search results" : page!.Id;
			var error = $"{pageName}: {ex.Message}";
			if (error != _loggedPageError)
			{
				_loggedPageError = error;
				M3Services.Log?.Error(ex, $"[RebornMaterial] Exception while drawing page {pageName}");
			}

			M3Widgets.Banner($"##{_idPrefix}_page_error", string.Format(M3Localization.T("Something went wrong while drawing this page: {0}"), ex.Message), M3Severity.Error, FontAwesomeIcon.Bug);
		}
	}

	private void DrawTopAppBar(M3Page? page)
	{
		var pageTitle = Searching ? M3Localization.T("Search results") : page?.Label ?? _title;
		var subtitle = Searching ? SearchSubtitle(_searchText) : page?.Description;

		var clearSize = M3Widgets.IconButtonSize;
		var trailing = Searching ? clearSize + (4f * Scale) : TopAppBarTrailingWidth;
		using var bar = M3TopAppBar.Begin(pageTitle, subtitle, TotalWindowActionCount, Brand, trailing, minimumActions: MinimumActions, showClose: ShowCloseButton, showPinned: IsPinned, showClickthrough: IsClickthrough, showMenu: ShowWindowOptionsMenu);
		SetActionBar(bar.ShownActions, bar.BarTop);
		HandleHeaderInteraction(bar.Min, bar.Max);

		if (Searching)
		{
			ImGui.SetCursorScreenPos(bar.TrailingPosition(clearSize));
			if (M3Widgets.IconButton(_clearSearchId, FontAwesomeIcon.Times, M3Localization.T("Clear search")))
			{
				ClearSearch();
			}
		}
		else if (trailing > 0f)
		{
			DrawTopAppBarTrailing(bar);
		}
	}
}
