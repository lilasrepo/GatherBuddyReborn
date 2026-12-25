using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public static partial class M3Gallery
{
	private const int DefaultScaleIndex = 1;

	private static readonly M3Tab[] _pages =
	[
		new("Foundations", FontAwesomeIcon.Palette),
		new("Buttons", FontAwesomeIcon.HandPointer),
		new("Selection", FontAwesomeIcon.CheckSquare),
		new("Inputs", FontAwesomeIcon.Keyboard),
		new("Feedback", FontAwesomeIcon.Bell),
		new("Layout", FontAwesomeIcon.ThLarge),
		new("Navigation", FontAwesomeIcon.Compass),
		new("Charts", FontAwesomeIcon.ChartBar),
	];

	private static readonly M3Segment[] _scaleSegments = [new("75%"), new("100%"), new("125%"), new("150%")];
	private static readonly float[] _scales = [0.75f, 1f, 1.25f, 1.5f];

	private static readonly M3Segment[] _densitySegments =
	[
		new("Comfortable", Tooltip: "Material's own spacing, for settings windows."),
		new("Compact", Tooltip: "Tighter spacing, for small overlays."),
		new("Tight", Tooltip: "Compact spacing, thin window edges, and tighter card, row and drawer padding."),
	];

	private static readonly M3Density[] _densities = [M3Density.Comfortable, M3Density.Compact, M3Density.Tight];

	private static readonly M3ButtonStyle[] _buttonStyles =
		[M3ButtonStyle.Filled, M3ButtonStyle.Tonal, M3ButtonStyle.Outlined, M3ButtonStyle.Text, M3ButtonStyle.Danger, M3ButtonStyle.Elevated];

	private static readonly FontAwesomeIcon[] _buttonIcons =
		[FontAwesomeIcon.Check, FontAwesomeIcon.Pen, FontAwesomeIcon.Copy, FontAwesomeIcon.Undo, FontAwesomeIcon.TrashAlt, FontAwesomeIcon.Star];

	private static readonly (string Name, Func<M3Scheme, Vector4> Pick)[] _roles =
	[
		("Primary", s => s.Primary),
		("On primary", s => s.OnPrimary),
		("Primary container", s => s.PrimaryContainer),
		("On primary container", s => s.OnPrimaryContainer),
		("Primary fixed", s => s.PrimaryFixed),
		("Primary fixed dim", s => s.PrimaryFixedDim),
		("On primary fixed", s => s.OnPrimaryFixed),
		("On primary fixed variant", s => s.OnPrimaryFixedVariant),
		("Secondary fixed", s => s.SecondaryFixed),
		("Secondary fixed dim", s => s.SecondaryFixedDim),
		("Tertiary fixed", s => s.TertiaryFixed),
		("Tertiary fixed dim", s => s.TertiaryFixedDim),
		("Inverse primary", s => s.InversePrimary),
		("Secondary", s => s.Secondary),
		("On secondary", s => s.OnSecondary),
		("Secondary container", s => s.SecondaryContainer),
		("On secondary container", s => s.OnSecondaryContainer),
		("Tertiary", s => s.Tertiary),
		("On tertiary", s => s.OnTertiary),
		("Tertiary container", s => s.TertiaryContainer),
		("On tertiary container", s => s.OnTertiaryContainer),
		("Error", s => s.Error),
		("On error", s => s.OnError),
		("Error container", s => s.ErrorContainer),
		("On error container", s => s.OnErrorContainer),
		("Surface", s => s.Surface),
		("Surface dim", s => s.SurfaceDim),
		("Surface bright", s => s.SurfaceBright),
		("Container lowest", s => s.SurfaceContainerLowest),
		("Container low", s => s.SurfaceContainerLow),
		("Container", s => s.SurfaceContainer),
		("Container high", s => s.SurfaceContainerHigh),
		("Container highest", s => s.SurfaceContainerHighest),
		("On surface", s => s.OnSurface),
		("On surface variant", s => s.OnSurfaceVariant),
		("Inverse surface", s => s.InverseSurface),
		("Inverse on surface", s => s.InverseOnSurface),
		("Outline", s => s.Outline),
		("Outline variant", s => s.OutlineVariant),
		("Scrim", s => s.Scrim),
		("Warning", s => s.Warning),
		("On warning", s => s.OnWarning),
		("Warning container", s => s.WarningContainer),
		("On warning container", s => s.OnWarningContainer),
		("Success", s => s.Success),
		("On success", s => s.OnSuccess),
		("Success container", s => s.SuccessContainer),
		("On success container", s => s.OnSuccessContainer),
		("Info", s => s.Info),
		("On info", s => s.OnInfo),
		("Info container", s => s.InfoContainer),
		("On info container", s => s.OnInfoContainer),
	];

	private static readonly M3Segment[] _textSegments = [new("Day"), new("Week"), new("Month")];
	private static readonly M3Segment[] _iconSegments =
	[
		new("Fire", FontAwesomeIcon.Fire, "Fire aspect"),
		new("Ice", FontAwesomeIcon.Snowflake, "Ice aspect"),
		new("Wind", FontAwesomeIcon.Wind, "Wind aspect"),
	];

	private static readonly M3WindowAction[] _windowActions =
	[
		new("##gallery_share", FontAwesomeIcon.ShareAlt, "Share"),
		new("##gallery_help", FontAwesomeIcon.QuestionCircle, "Help"),
	];

	private static readonly M3WindowAction[] _foldedPlay = [new("##gallery_folded", FontAwesomeIcon.Play, "Start")];
	private static readonly M3WindowAction[] _foldedPause = [new("##gallery_folded", FontAwesomeIcon.Pause, "Stop")];
	private static bool _foldedRunning;

	private static readonly string[] _radioOptions = ["Lowest HP", "Highest HP", "Nearest"];
	private static readonly string[] _sizeOptions = ["Small", "Medium", "Large"];
	private static readonly string[] _filterNames = ["Tanks", "Healers", "Melee", "Ranged"];
	private static readonly string[] _menuOptions = ["Any target", "Hostile only", "Party only"];
	private static readonly string[] _comboItems = ["Big", "Small", "Moving", "Stationary", "A much longer option that gets truncated"];

	private static readonly M3Tab[] _demoIconTabs =
	[
		new("Rotation", FontAwesomeIcon.Sync),
		new("Actions", FontAwesomeIcon.Bolt),
		new("Targets", FontAwesomeIcon.Crosshairs),
	];

	private static readonly M3Tab[] _demoTextTabs =
	[
		new("Overview"),
		new("Alerts", Badge: "4", Tooltip: "Tabs can carry a badge"),
		new("History"),
	];

	private static readonly M3Tab[] _demoSecondaryTabs =
	[
		new("PvE", FontAwesomeIcon.Dragon),
		new("PvP", FontAwesomeIcon.FistRaised),
	];

	private static readonly float[] _actionIconSizes = [24f, 32f, 48f, 64f];

	private static readonly uint[] _demoIcons = [62119, 62121, 62124, 62125, 62130, 62131, 62133, 62134, 62135, 62137, 62138, 62140];

	private static int _page;
	private static int _scaleIndex = DefaultScaleIndex;
	private static int _densityIndex;

	private static bool _motionOn;
	private static readonly bool[] _toggles = [false, true, false, true, false];
	private static bool _windowFolded;
	private static int _segmentText;
	private static int _segmentIcon;
	private static int _segmentWide = 1;
	private static int _segmentSmall;

	private static bool _switchOn = true;
	private static bool _switchOff;
	private static bool _rowSwitch = true;
	private static bool _checkA = true;
	private static bool _checkB;
	private static int _radioIndex;
	private static int _radioHorizontal = 1;
	private static bool _standaloneRadio;
	private static readonly bool[] _filters = [true, false, true, false];
	private static int _menuIndex;
	private static readonly List<string> _tags = ["Bleeding", "Doom", "Vulnerability Up"];
	private static int _nextTag = 1;
	private static float _slider = 0.4f;
	private static int _sliderInt = 3;
	private static float _rowFloat = 1.5f;
	private static int _rowInt = 12;
	private static Vector4 _swatch = new(0.2f, 0.6f, 0.9f, 1f);

	private static string _search = string.Empty;
	private static string _name = string.Empty;
	private static string _target = "Striking Dummy";
	private static string _statusId = "abc";
	private static int _comboIndex = 1;
	private static int _comboEmpty = -1;

	private static float _progress = 0.35f;
	private static bool _dialogSwitch;

	private static bool _expanded = true;
	private static bool _parentSetting = true;
	private static bool _childSetting;
	private static int _childValue = 40;
	private static bool _rowWithIcon = true;

	private static string _navSelected = "home";
	private static int _tabIcons;
	private static int _tabText;
	private static int _tabSecondary;

	private static readonly bool[] _labeledChecks = [true, false, true, false, true, false, false, true];
	private static readonly string[] _labeledCheckNames =
		["Forbid actions", "Forbid movement", "Idle while mounted", "Follow in combat", "Follow target", "Manual targeting", "Skip obstacle maps", "Follow out of combat"];
	private static readonly bool[] _mixedChildren = [true, false, true];
	private static readonly string[] _mixedNames = ["Miner", "Botanist", "Fisher"];
	private static float _logSlider = 2f;
	private static float _steppedSlider = 0.75f;
	private static float _rangeLow = 20f;
	private static float _rangeHigh = 75f;
	private static float _rowRangeLow = 3f;
	private static float _rowRangeHigh = 12f;
	private static int _rangeIntLow = 2;
	private static int _rangeIntHigh = 6;
	private static int _snackSeverity;
	private static readonly Vector4 _rowColorDefault = new(0.85f, 0.45f, 0.2f, 1f);
	private static Vector4 _rowColor = new(0.85f, 0.45f, 0.2f, 1f);
	private static readonly M3ColorChoice[] _accentChoices =
	[
		new("Crimson", M3.DefaultSeed), new("Sapphire", M3ColorMath.FromRgb(0x2F6DB5)), new("Teal", M3ColorMath.FromRgb(0x00897B)),
		new("Forest", M3ColorMath.FromRgb(0x3E8E41)), new("Amber", M3ColorMath.FromRgb(0xC98A00)), new("Violet", M3ColorMath.FromRgb(0x7E57C2)),
		new("Rose", M3ColorMath.FromRgb(0xC2185B)),
	];
	private static Vector4 _choice = M3.DefaultSeed;
	private static Vector4 _rowChoice = M3.DefaultSeed;
	private static float _distance = 2.6f;
	private static int _delay = 500;
	private static string[]? _bigComboItems;
	private static int _bigComboIndex = 41;
	private static M3Severity _enumChoice = M3Severity.Warning;
	private static M3Density _rowEnum = M3Density.Compact;
	private static int _ruleIndex;
	private static int _rowComboIndex = 1;
	private static int _rowCountIndex = 3;
	private static int _rowSegment;
	private static int _rowSegmentIcons = 1;
	private static M3Hotkey _hotkey = new(Dalamud.Game.ClientState.Keys.VirtualKey.G, Ctrl: true);
	private static M3Hotkey _holdKey = M3Hotkey.None;
	private static M3Hotkey _modifierKey = new(Dalamud.Game.ClientState.Keys.VirtualKey.MENU);
	private static int _levelLow = 50;
	private static int _levelHigh = 90;
	private static int _pickerChoice = -1;
	private static int _gameIconChoice;
	private static readonly string[] _pickerChoices = ["Fire", "Ice", "Wind", "Earth", "Lightning", "Water"];
	private static readonly uint[] _gameIcons = [65002, 65025, 65049];
	private static readonly M3PluginRequirement[] _demoPlugins = [new("vnavmesh", "vnavmesh")];
	private static readonly (string Name, int Have, int Need)[] _tableRows = [("Iron Ore", 12, 20), ("Fire Shard", 340, 300), ("Maple Log", 0, 6)];
	private static readonly M3Severity[] _dotSeverities = [M3Severity.Success, M3Severity.Warning, M3Severity.Error, M3Severity.Info];
	private static string _rowText = "auto";
	private static string _secret = string.Empty;
	private static string _hexText = "#2F6DB5";
	private static float _stepDemo;
	private static readonly List<string> _order = ["Opener", "Burst window", "Filler", "Defensives", "Movement"];
	private static int _orderSelected;
	private static string _treeSelected = string.Empty;
	private static int _manyTabs;
	private static float _splitRatio = 0.35f;
	private static float _splitInner = 0.5f;
	private static readonly M3Timeline _timeline = new() { MinSpan = 2 };
	private static double _timelineNow = 42;
	private static bool _timelinePlaying;
	private static int _timelineSelected = -1;
	private static readonly (double Start, double Duration, string Name)[] _timelineCasts =
	[
		(4, 5, "Raidwide"), (14, 3, "Cleave"), (15, 6, "Line AOE"), (26, 4, "Stack"), (27, 2.5, "Spread"), (40, 7, "Adds"),
		(52, 3, "Tankbuster"), (61, 5, "Knockback"), (62, 4, "Donut"), (75, 6, "Enrage"),
	];
	private static readonly M3Tab[] _manyTabItems =
	[
		new("Items"), new("Fish"), new("Weather"), new("Alarms"), new("Gather groups"), new("Gather window"),
		new("Auto-gather"), new("Config"), new("Presets"), new("Locations"), new("Records"), new("Stats"), new("Debug"),
	];

	private static readonly string[] _sizeBuckets = ["10-20", "20-30", "30-40", "40-50", "50-60", "60-70", "70-80", "80-90"];
	private static readonly M3ChartSeries[] _sizeSeries =
	[
		new("Average", [4f, 9f, 15f, 21f, 14f, 8f, 3f, 1f]),
		new("Large", [0f, 1f, 3f, 6f, 9f, 7f, 4f, 2f]),
		new("Big game", [0f, 0f, 0f, 1f, 2f, 3f, 2f, 1f]),
	];

	private static readonly string[] _hours = HourLabels();
	private static readonly M3ChartSeries[] _hourSeries =
	[
		new("Catches", Hourly(hour => 12f + (9f * MathF.Sin(hour / 3.5f)))),
		new("Misses", Hourly(hour => 6f + (4f * MathF.Cos(hour / 2.5f)))),
	];

	public static void Draw()
	{
		DrawControls();

		using var scale = M3.PushWindowScale(_scales[_scaleIndex]);
		using var theme = M3Style.Push(_densities[_densityIndex]);

		var picked = M3Navigation.Tabs("##gallery_pages", _pages, _page, width: RowWidth);
		if (picked >= 0)
		{
			_page = picked;
		}

		ImGui.Dummy(new Vector2(0f, M3.Space2));

		switch (_page)
		{
			case 0:
				DrawFoundations();
				break;
			case 1:
				DrawButtons();
				break;
			case 2:
				DrawSelection();
				break;
			case 3:
				DrawInputs();
				break;
			case 4:
				DrawFeedback();
				break;
			case 5:
				DrawLayout();
				break;
			case 6:
				DrawNavigation();
				break;
			default:
				DrawCharts();
				break;
		}
	}

	private static void DrawControls()
	{
		var scale = M3.Scale;

		using var card = M3Card.Begin("gallery_controls", "Gallery controls", FontAwesomeIcon.SlidersH, style: M3CardStyle.Outlined,
			subtitle: "Headings in this colour mark components added ahead of any caller in the plugin.");

		var segmentsWidth = M3Widgets.SegmentedWidth(_scaleSegments);
		var scaleRow = M3SettingRow.Begin("Preview scale", "Scales every metric and font below, without touching the text size setting.",
			new Vector2(segmentsWidth, M3Widgets.SegmentedHeight));
		var chosen = M3Widgets.SegmentedButtons("##gallery_scale", _scaleSegments, _scaleIndex, segmentsWidth);
		if (chosen >= 0)
		{
			_scaleIndex = chosen;
		}

		M3SettingRow.End(scaleRow);

		var densityWidth = M3Widgets.SegmentedWidth(_densitySegments);
		var densityRow = M3SettingRow.Begin("Preview density", "Restyles the pages below as M3Style.Push does for a window of that density.",
			new Vector2(densityWidth, M3Widgets.SegmentedHeight));
		var density = M3Widgets.SegmentedButtons("##gallery_density", _densitySegments, _densityIndex, densityWidth);
		if (density >= 0)
		{
			_densityIndex = density;
		}

		M3SettingRow.End(densityRow);

		var padding = M3.Settings.UiPaddingScale * 100f;
		if (M3Widgets.RowDragFloat("Padding###gallery_padding", ref padding, 25f, 200f, "%.0f%%",
			"The saved padding setting. Scales the space around and between things; controls and text keep their size."))
		{
			M3.Settings.UiPaddingScale = MathF.Round(padding) / 100f;
		}

		var motion = M3.Settings.UiMotionScale * 100f;
		if (M3Widgets.RowDragFloat("Animation length###gallery_motion_scale", ref motion, 0f, 300f, "%.0f%%",
			"The saved animation setting. Lengthens or shortens every animation; 0% turns them off.", step: 25f))
		{
			M3.Settings.UiMotionScale = motion / 100f;
		}

		var lightTheme = M3.Settings.UiLightTheme;
		if (M3Widgets.RowSwitch("Light theme###gallery_light_theme", ref lightTheme, "Switches the derived colour scheme between dark and light tokens."))
		{
			M3.Settings.UiLightTheme = lightTheme;
		}

		var swatch = 28f * scale;
		var resetWidth = M3Widgets.ButtonWidth(FontAwesomeIcon.None, "Reset");
		var seedRow = M3SettingRow.Begin("Accent seed", "The saved interface accent colour. The whole scheme is derived from it.",
			new Vector2(swatch + M3.Space2 + resetWidth, M3Widgets.ButtonHeight));
		ImGui.SetCursorScreenPos(seedRow.ControlPosition + new Vector2(0f, (M3Widgets.ButtonHeight - swatch) * 0.5f));
		var seed = M3.Settings.UiAccentColor;
		if (M3Widgets.ColorSwatch("##gallery_seed", ref seed))
		{
			M3.Settings.UiAccentColor = seed;
		}

		ImGui.SetCursorScreenPos(seedRow.ControlPosition + new Vector2(swatch + M3.Space2, 0f));
		if (M3Widgets.Button("##gallery_seed_reset", "Reset", M3ButtonStyle.Text))
		{
			M3.Settings.UiAccentColor = M3.DefaultSeed;
		}

		M3SettingRow.End(seedRow);

		if (M3Widgets.Button("##gallery_reset_motion", "Reset animation state", M3ButtonStyle.Tonal, FontAwesomeIcon.Undo,
			tooltip: "Clears every eased value and cached card height, as closing the window does."))
		{
			M3Motion.Reset();
			M3CardHost.Reset();
		}

		ImGui.SameLine(0f, M3.Space2);
		ImGui.SetCursorPosY(ImGui.GetCursorPosY() + ((M3Widgets.ButtonHeight - M3Widgets.PillSize("New component", FontAwesomeIcon.Star).Y) * 0.5f));
		_ = M3Widgets.Pill("##gallery_new_legend", "New component", M3.Scheme.Tertiary, FontAwesomeIcon.Star);
	}

	#region Foundations

	private static void DrawFoundations()
	{
		Heading("Colour roles");
		Caption("Click a swatch to copy its hex value.");
		DrawColorRoles();

		Heading("Custom colours", isNew: true);
		Caption("A fixed colour, its hue turned towards the accent, and the four roles CustomColor builds from it.");
		DrawCustomColors();

		Heading("Typography");
		DrawTypography();

		Heading("Text styles", isNew: true);
		Caption("M3Text draws in the scheme's roles instead of hand-picked colours. Push applies one to any ImGui text.");
		foreach (var style in Enum.GetValues<M3TextStyle>())
		{
			M3Text.Draw($"{style} - Next window in 12:40", style);
		}

		Heading("Bullets", isNew: true);
		M3Text.Bullet("A bullet in body text.");
		M3Text.Bullet("A muted bullet that is long enough to wrap in most windows. The wrapped lines hang under the text, not the dot.", M3TextStyle.Muted);
		M3Text.Bullet("The dot takes any colour.", dot: M3.Scheme.Tertiary);

		Heading("Shape");
		DrawShapes();

		Heading("Elevation");
		DrawElevation();

		Heading("State layers");
		DrawStateLayers();

		Heading("Severity");
		DrawSeverities();

		Heading("Motion");
		DrawMotion();

		Heading("Drawing primitives");
		DrawPrimitives();
	}

	private static void DrawColorRoles()
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var size = new Vector2(150f, 48f) * scale;
		var flow = new M3Flow(M3.Space1, RowWidth);

		foreach (var (name, pick) in _roles)
		{
			var color = pick(s);
			var hex = M3ColorMath.ToHex(color);

			flow.Next(size.X);
			if (ImGui.InvisibleButton($"##role_{name}", size))
			{
				ImGui.SetClipboardText(hex);
				M3Snackbar.Show($"Copied {name} ({hex})");
			}

			var hovered = ImGui.IsItemHovered();
			var min = ImGui.GetItemRectMin();
			var max = ImGui.GetItemRectMax();
			var drawList = ImGui.GetWindowDrawList();
			var content = M3.ContentOn(color);

			drawList.AddRectFilled(min, max, M3.U32(color), M3.ShapeSmall);
			drawList.AddRect(min, max, M3.U32(s.OutlineVariant, hovered ? 1f : 0.5f), M3.ShapeSmall, ImDrawFlags.None, 1f * scale);

			using (ImRaii.PushFont(M3.LabelSmall))
			{
				var line = ImGui.GetTextLineHeight();
				drawList.AddText(min + (new Vector2(8f, 6f) * scale), M3.U32(content), name);
				drawList.AddText(new Vector2(min.X + (8f * scale), max.Y - line - (6f * scale)), M3.U32(content, 0.75f), hex);
			}

			if (hovered)
			{
				ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
			}
		}
	}

	private static void DrawCustomColors()
	{
		var scale = M3.Scale;
		var box = new Vector2(64f, 32f) * scale;
		(string Name, Vector4 Color)[] colors =
		[
			("Available", new Vector4(0.30f, 0.85f, 0.35f, 1f)),
			("Upcoming", new Vector4(0.95f, 0.65f, 0.15f, 1f)),
			("Vulcan", new Vector4(0.45f, 0.35f, 0.75f, 1f)),
		];

		foreach (var (name, color) in colors)
		{
			var roles = M3.CustomColor(color);
			(string Label, Vector4 Fill)[] swatches =
			[
				("Raw", color),
				("Harmonized", M3.Harmonize(color)),
				("Color", roles.Color),
				("On", roles.OnColor),
				("Container", roles.Container),
				("On container", roles.OnContainer),
			];

			Caption(name);
			var flow = new M3Flow(M3.Space1, RowWidth);
			foreach (var (label, fill) in swatches)
			{
				flow.Next(box.X);
				ImGui.Dummy(box);
				var min = ImGui.GetItemRectMin();
				ImGui.GetWindowDrawList().AddRectFilled(min, min + box, M3.U32(fill), M3.ShapeSmall);
				M3Tooltip.Hovered($"{label} {M3ColorMath.ToHex(fill)}");
			}
		}
	}

	private static void DrawTypography()
	{
		foreach (var role in Enum.GetValues<M3TypeRole>())
		{
			float size;
			using (ImRaii.PushFont(M3.Font(role)))
			{
				ImGui.TextUnformatted($"{M3Widgets.EnumLabel(role)} — The quick brown fox");
				size = ImGui.GetFontSize();
			}

			ImGui.SameLine(0f, M3.Space2);
			Caption($"{size:0}px");
		}
	}

	private static void DrawShapes()
	{
		(string Name, float Radius)[] shapes =
		[
			("Extra small", M3.ShapeExtraSmall),
			("Small", M3.ShapeSmall),
			("Medium", M3.ShapeMedium),
			("Large", M3.ShapeLarge),
			("Extra large", M3.ShapeExtraLarge),
			("Full", M3.ShapeFull),
		];

		var s = M3.Scheme;
		var box = new Vector2(96f, 56f) * M3.Scale;
		var flow = new M3Flow(M3.Space3, RowWidth);
		foreach (var (name, radius) in shapes)
		{
			flow.Next(box.X);
			using (ImRaii.Group())
			{
				ImGui.Dummy(box);
				ImGui.GetWindowDrawList().AddRectFilled(ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), M3.U32(s.PrimaryContainer), radius);
				Caption(name);
			}
		}
	}

	private static void DrawElevation()
	{
		var s = M3.Scheme;
		var box = new Vector2(96f, 56f) * M3.Scale;
		var flow = new M3Flow(M3.Space3 * 2f, RowWidth);
		for (var level = 0; level <= 3; level++)
		{
			flow.Next(box.X);
			using (ImRaii.Group())
			{
				ImGui.Dummy(box);
				var min = ImGui.GetItemRectMin();
				var max = ImGui.GetItemRectMax();
				var drawList = ImGui.GetWindowDrawList();
				M3Draw.Elevation(drawList, min, max, M3.ShapeMedium, level);
				drawList.AddRectFilled(min, max, M3.U32(s.SurfaceContainerLow), M3.ShapeMedium);
				Caption($"Level {level}");
			}
		}
	}

	private static void DrawStateLayers()
	{
		var s = M3.Scheme;
		var box = new Vector2(110f, 44f) * M3.Scale;
		(string Name, Vector4 Container, Vector4 Content)[] states =
		[
			("Enabled", s.SecondaryContainer, s.OnSecondaryContainer),
			("Hovered", M3.StateLayer(s.SecondaryContainer, s.OnSecondaryContainer, true, false), s.OnSecondaryContainer),
			("Pressed", M3.StateLayer(s.SecondaryContainer, s.OnSecondaryContainer, true, true), s.OnSecondaryContainer),
			("Disabled", M3.Alpha(s.OnSurface, M3.DisabledContainer), M3.Alpha(s.OnSurface, M3.DisabledContent)),
		];

		var flow = new M3Flow(M3.Space2, RowWidth);
		foreach (var (name, container, content) in states)
		{
			flow.Next(box.X);
			ImGui.Dummy(box);
			var min = ImGui.GetItemRectMin();
			var max = ImGui.GetItemRectMax();
			var drawList = ImGui.GetWindowDrawList();
			drawList.AddRectFilled(min, max, M3.U32(container), box.Y * 0.5f);
			var textSize = ImGui.CalcTextSize(name);
			drawList.AddText(min + ((box - textSize) * 0.5f), M3.U32(content), name);
		}
	}

	private static void DrawSeverities()
	{
		var box = new Vector2(120f, 44f) * M3.Scale;
		var flow = new M3Flow(M3.Space2, RowWidth);
		foreach (var severity in Enum.GetValues<M3Severity>())
		{
			flow.Next(box.X);
			ImGui.Dummy(box);
			var min = ImGui.GetItemRectMin();
			var max = ImGui.GetItemRectMax();
			var drawList = ImGui.GetWindowDrawList();
			var accent = M3.Severity(severity);
			drawList.AddRectFilled(min, max, M3.U32(M3.SeverityContainer(severity), 0.8f), M3.ShapeSmall);

			var name = severity.ToString();
			var textSize = ImGui.CalcTextSize(name);
			var radius = 4f * M3.Scale;
			var left = min.X + ((box.X - textSize.X - (radius * 2f) - M3.Space2) * 0.5f);
			drawList.AddCircleFilled(new Vector2(left + radius, min.Y + (box.Y * 0.5f)), radius, M3.U32(accent), 12);
			drawList.AddText(new Vector2(left + (radius * 2f) + M3.Space2, min.Y + ((box.Y - textSize.Y) * 0.5f)), M3.U32(accent), name);
		}

		Caption("On a solid severity fill, M3.OnSeverity gives the matching text colour.");
		flow = new M3Flow(M3.Space2, RowWidth);
		foreach (var severity in Enum.GetValues<M3Severity>())
		{
			flow.Next(box.X);
			ImGui.Dummy(box);
			var min = ImGui.GetItemRectMin();
			var max = ImGui.GetItemRectMax();
			var drawList = ImGui.GetWindowDrawList();
			drawList.AddRectFilled(min, max, M3.U32(M3.Severity(severity)), M3.ShapeSmall);

			var name = severity.ToString();
			var textSize = ImGui.CalcTextSize(name);
			drawList.AddText(min + ((box - textSize) * 0.5f), M3.U32(M3.OnSeverity(severity)), name);
		}
	}

	private static void DrawMotion()
	{
		var s = M3.Scheme;
		var scale = M3.Scale;

		_ = M3Widgets.Switch("##gallery_motion", ref _motionOn);
		Beside("Flip to send the dots across. They follow the animation length setting.");

		var width = MathF.Min(ImGui.GetContentRegionAvail().X, 320f * scale);

		void Track(string name, float t)
		{
			Caption(name);
			ImGui.Dummy(new Vector2(width, 20f * scale));
			var min = ImGui.GetItemRectMin();
			var max = ImGui.GetItemRectMax();
			var drawList = ImGui.GetWindowDrawList();
			var radius = 8f * scale;
			var y = (min.Y + max.Y) * 0.5f;
			drawList.AddLine(new Vector2(min.X + radius, y), new Vector2(max.X - radius, y), M3.U32(s.SurfaceContainerHighest), 4f * scale);
			drawList.AddCircleFilled(new Vector2(float.Lerp(min.X + radius, max.X - radius, t), y), radius, M3.U32(s.Primary), 24);
		}

		var target = _motionOn ? 1f : 0f;
		Track($"Fast - {M3Motion.Scaled(M3Motion.FastDuration) * 1000f:0}ms", M3Motion.Approach("gallery_motion_fast", target, M3Motion.FastDuration));
		Track($"Emphasised - {M3Motion.Scaled(M3Motion.EmphasisedDuration) * 1000f:0}ms", M3Motion.Approach("gallery_motion_emphasised", target, M3Motion.EmphasisedDuration));

		_stepDemo = M3Motion.Step(_stepDemo, target, M3Motion.EmphasisedDuration);
		Track("M3Motion.Step - eases a value you keep yourself, on the same curve", _stepDemo);
	}

	private static void DrawPrimitives()
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var box = new Vector2(110f, 72f) * scale;
		var flow = new M3Flow(M3.Space3, RowWidth);

		flow.Next(box.X);
		using (ImRaii.Group())
		{
			ImGui.Dummy(box);
			M3Draw.Container(ImGui.GetWindowDrawList(), ImGui.GetItemRectMin(), ImGui.GetItemRectMax(),
				s.SurfaceContainerHigh, M3.ShapeMedium, s.Outline, 1f);
			Caption("Container");
		}

		flow.Next(box.X);
		using (ImRaii.Group())
		{
			ImGui.Dummy(box);
			M3Draw.VerticalGradient(ImGui.GetWindowDrawList(), ImGui.GetItemRectMin(), ImGui.GetItemRectMax(),
				s.PrimaryContainer, M3.Alpha(s.Surface, 0f));
			Caption("Vertical gradient");
		}

		flow.Next(box.X);
		using (ImRaii.Group())
		{
			ImGui.Dummy(box);
			var min = ImGui.GetItemRectMin();
			var max = ImGui.GetItemRectMax();
			var drawList = ImGui.GetWindowDrawList();
			drawList.AddRectFilled(min, max, M3.U32(s.SurfaceContainerLow), M3.ShapeMedium);
			M3Draw.AccentRail(drawList, min.X + (2f * scale), 3f * scale, min.Y + (2f * scale), max.Y - (2f * scale),
				s.Primary, M3Draw.ResolveFade(80f, 0.35f, box.Y));
			Caption("Accent rail");
		}

		flow.Next(box.X);
		using (ImRaii.Group())
		{
			ImGui.Dummy(box);
			var center = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) * 0.5f;
			var drawList = ImGui.GetWindowDrawList();
			M3Draw.Arc(drawList, center, 26f * scale, 0f, 1f, s.SurfaceContainerHighest, 4f * scale);
			M3Draw.Arc(drawList, center, 26f * scale, 0f, 0.7f, s.Primary, 4f * scale);
			M3Draw.Arc(drawList, center, 16f * scale, 0.25f, 0.6f, s.Tertiary, 3f * scale);
			Caption("Arc");
		}

		flow.Next(box.X);
		using (ImRaii.Group())
		{
			ImGui.Dummy(box);
			M3Draw.IconCentered(ImGui.GetWindowDrawList(), FontAwesomeIcon.Magic, ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), s.Primary);
			Caption("Icon centred");
		}

		flow.Next(box.X);
		using (ImRaii.Group())
		{
			using (var child = ImRaii.Child("##gallery_backdrop", box, false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
			{
				if (child)
				{
					M3Draw.WindowBackdrop(M3.ShapeMedium, box.Y / scale);
				}
			}

			Caption("Window backdrop");
		}
	}

	#endregion

	#region Buttons

	private static void DrawButtons()
	{
		DrawButtonSizes();
		Heading("Common buttons");
		var flow = new M3Flow(M3.Space2, RowWidth);
		foreach (var style in _buttonStyles)
		{
			var label = style.ToString();
			flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.None, label));
			if (M3Widgets.Button($"##button_{style}", label, style))
			{
				Pressed(label);
			}
		}

		flow = new M3Flow(M3.Space2, RowWidth);
		for (var i = 0; i < _buttonStyles.Length; i++)
		{
			var label = $"{_buttonStyles[i]} + icon";
			flow.Next(M3Widgets.ButtonWidth(_buttonIcons[i], label));
			if (M3Widgets.Button($"##button_icon_{i}", label, _buttonStyles[i], _buttonIcons[i], tooltip: "Buttons take a tooltip"))
			{
				Pressed(label);
			}
		}

		flow = new M3Flow(M3.Space2, RowWidth);
		foreach (var style in _buttonStyles)
		{
			var label = $"{style} (disabled)";
			flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.None, label));
			_ = M3Widgets.Button($"##button_disabled_{style}", label, style, enabled: false,
				tooltip: "A disabled button still shows its tooltip, so it can say why.");
		}

		if (M3Widgets.Button("##button_wide", "Fixed width: fills the row", M3ButtonStyle.Filled, FontAwesomeIcon.ArrowsAltH,
			width: RowWidth))
		{
			Pressed("Full width");
		}

		Heading("Accent colours and game icons", isNew: true);
		Caption("An accent recolours a button with the same roles the scheme uses. A texture takes the icon's place.");
		var purple = new Vector4(0.45f, 0.35f, 0.75f, 1f);
		var blue = new Vector4(0.25f, 0.45f, 0.70f, 1f);
		flow = new M3Flow(M3.Space2, RowWidth);
		foreach (var style in (ReadOnlySpan<M3ButtonStyle>)[M3ButtonStyle.Filled, M3ButtonStyle.Tonal, M3ButtonStyle.Outlined])
		{
			var label = $"Vulcan ({style})";
			flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.Hammer, label));
			_ = M3Widgets.Button($"##button_accent_{style}", label, style, FontAwesomeIcon.Hammer, accent: purple);
		}

		flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.None, "Collectables"));
		_ = M3Widgets.Button("##button_accent_blue", "Collectables", M3ButtonStyle.Tonal, accent: blue);

		var jobIcon = M3ActionIcon.GameIcon(_demoIcons[2]);
		flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.None, "With a game icon", jobIcon));
		_ = M3Widgets.Button("##button_texture", "With a game icon", M3ButtonStyle.Outlined, texture: jobIcon);

		Heading("Hold to confirm", isNew: true);
		Caption("Fills while held and only fires when full, for actions a stray click shouldn't trigger.");
		flow = new M3Flow(M3.Space2, RowWidth);
		flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.TrashAlt, "Delete preset"));
		if (M3Widgets.HoldButton("##hold_delete", "Delete preset", icon: FontAwesomeIcon.TrashAlt))
		{
			Pressed("Delete preset");
		}

		flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.Undo, "Reset all (2s)"));
		if (M3Widgets.HoldButton("##hold_reset", "Reset all (2s)", 2f, M3ButtonStyle.Tonal, FontAwesomeIcon.Undo))
		{
			Pressed("Reset all");
		}

		Heading("Copy buttons", isNew: true);
		_ = M3Widgets.CopyButton("##gallery_copy", "/rotation Auto");
		Beside("Copies, then says so for a moment without changing width.");
		_ = M3Widgets.CopyIconButton("##gallery_copy_icon", "/bmr ai on", snackbar: "Copied /bmr ai on");
		Beside("The icon form can also post a snackbar.");
		_ = M3Widgets.RowCopy("/rsr settings###gallery_row_copy", "/rsr settings", "Opens the settings window.", iconOnly: true);

		Heading("Button rows", isNew: true);
		if (M3Widgets.RowButton("Log folder###gallery_row_button", "Open", "A button in a setting row.", icon: FontAwesomeIcon.FolderOpen))
		{
			Pressed("Row button");
		}

		if (M3Widgets.RowHoldButton("Forget every player###gallery_row_hold", "Clear", "Hold to confirm, in a row.", icon: FontAwesomeIcon.TrashAlt))
		{
			Pressed("Row hold button");
		}

		if (M3Widgets.RowIconButton("Refresh the cache###gallery_row_icon", FontAwesomeIcon.SyncAlt, tooltip: "Refresh"))
		{
			Pressed("Row icon button");
		}

		M3Widgets.RowValue("Plugin version###gallery_row_value", "1.0.0.0", "Read-only text where a control would go.");

		Heading("Icon buttons");
		flow = new M3Flow(M3.Space1, RowWidth);
		for (var i = 0; i < _buttonStyles.Length; i++)
		{
			flow.Next(M3Widgets.IconButtonSize);
			if (M3Widgets.IconButton($"##icon_{i}", _buttonIcons[i], $"{_buttonStyles[i]} icon button", _buttonStyles[i]))
			{
				Pressed($"{_buttonStyles[i]} icon button");
			}
		}

		flow.Next(M3Widgets.IconButtonSize);
		_ = M3Widgets.IconButton("##icon_tint", FontAwesomeIcon.Heart, "Text style, tinted", tint: M3.Scheme.Tertiary);
		flow.Next(28f * M3.Scale);
		_ = M3Widgets.IconButton("##icon_small", FontAwesomeIcon.Cog, "28dp", M3ButtonStyle.Tonal, diameter: 28f * M3.Scale);
		flow.Next(48f * M3.Scale);
		_ = M3Widgets.IconButton("##icon_large", FontAwesomeIcon.Cog, "48dp", M3ButtonStyle.Tonal, diameter: 48f * M3.Scale);
		flow.Next(M3Widgets.IconButtonSize);
		_ = M3Widgets.IconButton("##icon_disabled", FontAwesomeIcon.Cog, "Disabled, with a tooltip", M3ButtonStyle.Tonal, enabled: false);

		Heading("Toggle icon buttons", isNew: true);
		Caption("Standard, filled, tonal, outlined and danger styles; the first two swap glyphs as well.");
		(FontAwesomeIcon Icon, FontAwesomeIcon Selected, M3ButtonStyle Style, string Tip)[] toggles =
		[
			(FontAwesomeIcon.Eye, FontAwesomeIcon.EyeSlash, M3ButtonStyle.Text, "Hide"),
			(FontAwesomeIcon.Bell, FontAwesomeIcon.BellSlash, M3ButtonStyle.Filled, "Mute"),
			(FontAwesomeIcon.Star, FontAwesomeIcon.None, M3ButtonStyle.Tonal, "Favourite"),
			(FontAwesomeIcon.Thumbtack, FontAwesomeIcon.None, M3ButtonStyle.Outlined, "Pin"),
			(FontAwesomeIcon.Lock, FontAwesomeIcon.LockOpen, M3ButtonStyle.Danger, "Unlock"),
		];

		flow = new M3Flow(M3.Space1, RowWidth);
		for (var i = 0; i < toggles.Length; i++)
		{
			var (icon, selected, style, tip) = toggles[i];
			flow.Next(M3Widgets.IconButtonSize);
			_ = M3Widgets.IconToggle($"##toggle_{i}", icon, ref _toggles[i], $"{tip}: {(_toggles[i] ? "on" : "off")}", style, selected);
		}

		Heading("Window actions", isNew: true);
		Caption("The controls of a window without a title bar. Over a plain surface, pass a container fill.");
		var barSize = M3Widgets.WindowActionsSize(_windowActions.Length);
		var barOrigin = ImGui.GetCursorScreenPos();
		var action = M3Widgets.WindowActions("##gallery_window_actions", barOrigin + new Vector2(barSize.X, 0f), _windowActions,
			out var closed, M3.Scheme.SurfaceContainerHigh);
		if (action >= 0)
		{
			Pressed(_windowActions[action].Tooltip);
		}

		if (closed)
		{
			Pressed("Close");
		}

		ImGui.SetCursorScreenPos(barOrigin);
		ImGui.Dummy(barSize);

		Caption("With a minimize button, the bar folds into a brand, as the settings window does. Folded actions stay usable while it is folded.");
		var brand = new M3WindowBrand(null, "M3");
		var folded = M3Motion.Approach("##gallery_window_fold_motion", _windowFolded ? 1f : 0f, M3Motion.EmphasisedDuration);
		var foldedActions = _foldedRunning ? _foldedPause : _foldedPlay;
		var openBarSize = M3Widgets.WindowActionsSize(_windowActions.Length, brand, 0f);
		var foldedBarSize = M3Widgets.WindowActionsSize(_windowActions.Length, foldedActions.Length, brand, 1f, true);
		var reserved = Vector2.Max(openBarSize, foldedBarSize);
		barOrigin = ImGui.GetCursorScreenPos();
		_ = M3Widgets.WindowActions("##gallery_window_fold", barOrigin + new Vector2(reserved.X, 0f), _windowActions, default, foldedActions, brand, folded,
			true, false, false, false, out var toggled, out _, out _, out _, out _, out var foldedPressed, M3.Scheme.SurfaceContainerHigh);
		if (toggled)
		{
			_windowFolded = !_windowFolded;
		}

		if (foldedPressed >= 0)
		{
			_foldedRunning = !_foldedRunning;
			Pressed(foldedActions[foldedPressed].Tooltip);
		}

		ImGui.SetCursorScreenPos(barOrigin);
		ImGui.Dummy(reserved);

		Heading("Top app bar", isNew: true);
		Caption("A page title for a window without a title bar. Narrow the window and the pill drops actions to keep the title readable.");
		var trailing = M3Widgets.IconButtonSize + (4f * M3.Scale);
		using (var bar = M3TopAppBar.Begin("Rotation settings", "A subtitle sits under the title", _windowActions.Length, brand, trailing))
		{
			// A real window's fold draws this pill from ShownActions and BarTop.
			var shown = _windowActions.AsSpan(_windowActions.Length - bar.ShownActions);
			var pressed = M3Widgets.WindowActions("##gallery_appbar_actions", new Vector2(bar.Max.X, bar.Min.Y + bar.BarTop), shown, brand, 0f,
				out _, out _, M3.Scheme.SurfaceContainerHigh);
			if (pressed >= 0)
			{
				Pressed(shown[pressed].Tooltip);
			}

			ImGui.SetCursorScreenPos(bar.TrailingPosition(M3Widgets.IconButtonSize));
			if (M3Widgets.IconButton("##gallery_appbar_clear", FontAwesomeIcon.Times, "The trailing slot, such as a clear search button"))
			{
				Pressed("Trailing button");
			}
		}

		Heading("Segmented buttons");
		var picked = M3Widgets.SegmentedButtons("##segmented_text", _textSegments, _segmentText);
		if (picked >= 0)
		{
			_segmentText = picked;
		}

		picked = M3Widgets.SegmentedButtons("##segmented_icon", _iconSegments, _segmentIcon);
		if (picked >= 0)
		{
			_segmentIcon = picked;
		}

		picked = M3Widgets.SegmentedButtons("##segmented_wide", _textSegments, _segmentWide, RowWidth);
		if (picked >= 0)
		{
			_segmentWide = picked;
		}

		Caption("A smaller label font, for a narrow window. The height and icons stay the same:");
		picked = M3Widgets.SegmentedButtons("##segmented_small", _iconSegments, _segmentSmall, labelFont: M3.LabelSmall);
		if (picked >= 0)
		{
			_segmentSmall = picked;
		}
	}

	#endregion

	#region Selection

	private static void DrawSelection()
	{
		var scale = M3.Scale;

		DrawSelectionAdditions();
		Heading("Switches");
		_ = M3Widgets.Switch("##switch_on", ref _switchOn);
		ImGui.SameLine(0f, M3.Space2);
		_ = M3Widgets.Switch("##switch_off", ref _switchOff);
		ImGui.SameLine(0f, M3.Space2);
		var disabledOn = true;
		_ = M3Widgets.Switch("##switch_disabled_on", ref disabledOn, enabled: false);
		ImGui.SameLine(0f, M3.Space2);
		var disabledOff = false;
		_ = M3Widgets.Switch("##switch_disabled_off", ref disabledOff, enabled: false);
		_ = M3Widgets.RowSwitch("Row switch###gallery_row_switch", ref _rowSwitch, "Supporting text says what the setting does.");

		Heading("Checkboxes");
		_ = M3Widgets.Checkbox("##check_a", ref _checkA);
		Beside(_checkA ? "Checked" : "Unchecked", muted: false);
		ImGui.SameLine(0f, M3.Space3);
		_ = M3Widgets.Checkbox("##check_b", ref _checkB);
		Beside(_checkB ? "Checked" : "Unchecked", muted: false);
		ImGui.SameLine(0f, M3.Space3);
		var disabledCheck = true;
		_ = M3Widgets.Checkbox("##check_disabled", ref disabledCheck, enabled: false);
		Beside("Disabled");

		Heading("Labelled checkboxes", isNew: true);
		Caption("The label is part of the click target. These wrap with M3Flow, like a row of toggles in a small overlay.");
		var flow = new M3Flow(M3.Space3, RowWidth);
		for (var i = 0; i < _labeledChecks.Length; i++)
		{
			var label = $"{_labeledCheckNames[i]}##gallery_labeled_{i}";
			flow.Next(M3Widgets.LabeledCheckboxWidth(label));
			_ = M3Widgets.LabeledCheckbox(label, ref _labeledChecks[i], tooltip: i == 3 ? "Labelled checkboxes take a tooltip" : null);
		}

		Caption("A mixed box stands for children that don't agree. Clicking it turns them all on.");
		var all = Array.TrueForAll(_mixedChildren, on => on);
		var any = Array.Exists(_mixedChildren, on => on);
		var parent = all;
		if (M3Widgets.LabeledCheckbox("All gathering jobs##gallery_mixed", ref parent, mixed: any && !all))
		{
			Array.Fill(_mixedChildren, parent);
		}

		using (M3SubGroup.Begin())
		{
			for (var i = 0; i < _mixedChildren.Length; i++)
			{
				_ = M3Widgets.LabeledCheckbox($"{_mixedNames[i]}##gallery_mixed_{i}", ref _mixedChildren[i]);
			}
		}

		Heading("Radio buttons", isNew: true);
		var picked = M3Widgets.RadioGroup("##radio_vertical", _radioOptions, _radioIndex);
		if (picked >= 0)
		{
			_radioIndex = picked;
		}

		picked = M3Widgets.RadioGroup("##radio_horizontal", _sizeOptions, _radioHorizontal, horizontal: true);
		if (picked >= 0)
		{
			_radioHorizontal = picked;
		}

		_ = M3Widgets.RadioGroup("##radio_disabled", _sizeOptions, 0, horizontal: true, enabled: false);

		if (M3Widgets.RadioButton("##radio_single", _standaloneRadio))
		{
			_standaloneRadio = !_standaloneRadio;
		}

		Beside("A bare radio button; the caller owns its state.");

		Heading("Filter and menu chips");
		flow = new M3Flow(M3.Space1, RowWidth);
		for (var i = 0; i < _filterNames.Length; i++)
		{
			var icon = _filters[i] ? FontAwesomeIcon.Check : FontAwesomeIcon.None;
			flow.Next(M3Widgets.ChipWidth(_filterNames[i], icon));
			if (M3Widgets.Chip($"##filter_{i}", _filterNames[i], _filters[i], icon))
			{
				_filters[i] = !_filters[i];
			}
		}

		flow.Next(M3Widgets.ChipWidth("Tertiary", FontAwesomeIcon.Leaf));
		_ = M3Widgets.Chip("##chip_accent", "Tertiary", true, FontAwesomeIcon.Leaf, "Chips take an accent", M3.Scheme.Tertiary);

		var chipIcon = M3ActionIcon.GameIcon(_demoIcons[5]);
		flow.Next(M3Widgets.ChipWidth("Game icon", texture: chipIcon));
		if (M3Widgets.Chip("##chip_texture", "Game icon", _filters[0], tooltip: "Chips take a texture, such as a game icon", texture: chipIcon))
		{
			_filters[0] = !_filters[0];
		}

		flow.Next(M3Widgets.ChipWidth("Disabled"));
		_ = M3Widgets.Chip("##chip_disabled", "Disabled", false, tooltip: "Disabled chips keep their tooltip", enabled: false);

		var menuLabel = _menuOptions[_menuIndex];
		flow.Next(M3Widgets.ChipWidth(menuLabel, FontAwesomeIcon.Filter, FontAwesomeIcon.CaretDown));
		if (M3Widgets.Chip("##chip_menu", menuLabel, false, FontAwesomeIcon.Filter, "Opens a menu", trailingIcon: FontAwesomeIcon.CaretDown))
		{
			ImGui.OpenPopup("##gallery_chip_menu");
		}

		using (var popup = ImRaii.Popup("##gallery_chip_menu"))
		{
			if (popup)
			{
				for (var i = 0; i < _menuOptions.Length; i++)
				{
					if (M3Widgets.MenuItem($"##chip_menu_{i}", _menuOptions[i], i == _menuIndex, FontAwesomeIcon.Crosshairs))
					{
						_menuIndex = i;
						ImGui.CloseCurrentPopup();
					}
				}
			}
		}

		Heading("Input chips", isNew: true);
		flow = new M3Flow(M3.Space1, RowWidth);
		var removeTagIndex = -1;
		for (var i = 0; i < _tags.Count; i++)
		{
			flow.Next(M3Widgets.InputChipWidth(_tags[i], FontAwesomeIcon.Tag));
			if (M3Widgets.InputChip($"##tag_{_tags[i]}", _tags[i], out var removed, FontAwesomeIcon.Tag, "Click the body, or the cross to remove"))
			{
				M3Snackbar.Show($"Opened {_tags[i]}");
			}

			if (removed)
			{
				removeTagIndex = i;
			}
		}

		if (removeTagIndex >= 0)
		{
			var tag = _tags[removeTagIndex];
			_tags.RemoveAt(removeTagIndex);
			M3Snackbar.Show($"Removed {tag}", "Undo", () => _tags.Add(tag));
		}

		flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.Plus, "Add"));
		if (M3Widgets.Button("##tag_add", "Add", M3ButtonStyle.Text, FontAwesomeIcon.Plus))
		{
			_tags.Add($"Status {_nextTag++}");
		}

		Heading("Pills");
		flow = new M3Flow(M3.Space1, RowWidth);
		foreach (var severity in Enum.GetValues<M3Severity>())
		{
			var label = severity.ToString();
			flow.Next(M3Widgets.PillSize(label).X);
			_ = M3Widgets.Pill($"##pill_{severity}", label, M3.Severity(severity));
		}

		flow.Next(M3Widgets.PillSize("With icon", FontAwesomeIcon.Bolt).X);
		_ = M3Widgets.Pill("##pill_icon", "With icon", M3.Scheme.Tertiary, FontAwesomeIcon.Bolt);
		flow.Next(M3Widgets.PillSize("Interactive", FontAwesomeIcon.MousePointer).X);
		if (M3Widgets.Pill("##pill_interactive", "Interactive", M3.Scheme.Primary, FontAwesomeIcon.MousePointer, "Pills can be pressable", interactive: true))
		{
			Pressed("Interactive pill");
		}

		var gil = M3ActionIcon.GameIcon(65002);
		flow.Next(M3Widgets.PillSize("12,500", gil).X);
		_ = M3Widgets.Pill("##pill_texture", "12,500", M3.Scheme.Secondary, gil, "Pills can lead with a texture, such as a currency's icon");
		flow.Next(M3Widgets.PluginPillSize(_demoPlugins).X);
		M3Widgets.PluginPill("##pill_plugins", _demoPlugins);
		Caption("The last pill says whether a plugin a feature needs is installed and enabled. Hover it for details.");

		Heading("Game icons and status dots", isNew: true);
		flow = new M3Flow(M3.Space2, RowWidth);
		var iconSize = 32f * scale;
		for (var i = 0; i < _gameIcons.Length; i++)
		{
			flow.Next(iconSize);
			if (M3Widgets.GameIconButton($"##gallery_game_icon_{i}", _gameIcons[i], iconSize, i == _gameIconChoice ? 1f : 0.45f,
				"Game icons can be buttons; the chosen one is bright and ringed", selected: i == _gameIconChoice))
			{
				_gameIconChoice = i;
			}
		}

		var dots = ImGui.GetCursorScreenPos();
		ImGui.Dummy(new Vector2(RowWidth, ImGui.GetTextLineHeight()));
		var dotList = ImGui.GetWindowDrawList();
		for (var i = 0; i < _dotSeverities.Length; i++)
		{
			var center = dots + new Vector2((6f + (i * 18f)) * scale, ImGui.GetTextLineHeight() * 0.5f);
			if (M3Draw.StatusDot(dotList, center, M3.Severity(_dotSeverities[i])))
			{
				M3Tooltip.Show($"{_dotSeverities[i]} dot");
			}
		}

		Caption("Status dots mark a row's state, and report hovering so they can explain it.");

		Heading("Sliders");
		var track = 200f * scale;
		_ = M3Widgets.Slider("##slider_float", ref _slider, 0f, 1f, $"{_slider:P0}", track);
		_ = M3Widgets.SliderInt("##slider_int", ref _sliderInt, 0, 10, _sliderInt.ToString(), track);
		_ = M3Widgets.RowDragFloat("Row slider (float)###gallery_row_float", ref _rowFloat, 0f, 5f, "%.1f s");
		_ = M3Widgets.RowDragInt("Row slider (int)###gallery_row_int", ref _rowInt, 0, 30);
		_ = M3Widgets.RowDragFloat("Stepped slider###gallery_row_step", ref _steppedSlider, 0f, 2f, "%.2f",
			"A step snaps the value, here to quarters.", step: 0.25f);
		_ = M3Widgets.RowDragFloat("Logarithmic slider###gallery_row_log", ref _logSlider, 0.1f, 100f, "%.2f",
			"Logarithmic sliders give the low end of a wide range more of the track.", logarithmic: true);
		var disabledSlider = 0.6f;
		_ = M3Widgets.RowDragFloat("Disabled slider###gallery_row_disabled", ref disabledSlider, 0f, 1f, "%.1f",
			"Rows dim their label along with the control.", enabled: false);

		Heading("Range sliders", isNew: true);
		_ = M3Widgets.RangeSlider("##gallery_range", ref _rangeLow, ref _rangeHigh, 0f, 100f, track, "%.0f%%", step: 1f);
		Beside("Two thumbs that can't cross. Grab the nearest end.");
		_ = M3Widgets.RowRange("Engage distance###gallery_row_range", ref _rowRangeLow, ref _rowRangeHigh, 0f, 30f, "%.1f y",
			"Keeps at least 1 y between the ends.", minSpan: 1f);
		_ = M3Widgets.RowRangeInt("Party size###gallery_row_range_int", ref _rangeIntLow, ref _rangeIntHigh, 1, 8, "Whole numbers.");
		var disabledLow = 0.2f;
		var disabledHigh = 0.7f;
		_ = M3Widgets.RowRange("Disabled range###gallery_row_range_disabled", ref disabledLow, ref disabledHigh, 0f, 1f, "%.1f",
			"Both thumbs dim with the row.", enabled: false);

		Heading("Colour swatch");
		_ = M3Widgets.ColorSwatch("##gallery_swatch", ref _swatch);
		Beside($"Opens a picker with a hex field. Now {M3ColorMath.ToHex(_swatch)}.");
		_ = M3Widgets.RowColor("Colour row###gallery_row_color", ref _rowColor, _rowColorDefault,
			"Change it and a reset button appears. The picker has one too.");

		Heading("Colour choices", isNew: true);
		_ = M3Widgets.ColorChoices("##gallery_choices", ref _choice, _accentChoices);
		Caption("Presets with names on hover. The selected one gets a ring and a check.");
		_ = M3Widgets.RowColorChoices("Accent preset###gallery_row_choices", ref _rowChoice, _accentChoices,
			"The last swatch picks any colour; it gets the ring when no preset matches.");
	}

	#endregion

	#region Inputs

	private static void DrawInputs()
	{
		var width = MathF.Min(RowWidth, 380f * M3.Scale);

		Heading("Search field");
		_ = M3Widgets.SearchField("##gallery_search", "Search settings", ref _search, width, busy: !string.IsNullOrEmpty(_search));
		Caption("The icon turns into a spinner while results are showing, here while anything is typed.");

		Heading("Text fields", isNew: true);
		_ = M3Widgets.TextField("##gallery_name", "Name", ref _name, width);
		ImGui.Dummy(new Vector2(0f, M3.Space2));

		_ = M3Widgets.TextField("##gallery_target", "Target name", ref _target, width,
			supporting: "Matches any enemy whose name contains this text.", leadingIcon: FontAwesomeIcon.Crosshairs);
		ImGui.Dummy(new Vector2(0f, M3.Space2));

		var valid = uint.TryParse(_statusId, out _);
		_ = M3Widgets.TextField("##gallery_status", "Status ID", ref _statusId, width,
			supporting: valid ? "Validates as you type." : "Status IDs are whole numbers.", error: !valid, leadingIcon: FontAwesomeIcon.Hashtag);

		Heading("Combo and menu items");
		_ = M3Widgets.Combo("##gallery_combo", ref _comboIndex, _comboItems, width);
		ImGui.Dummy(new Vector2(0f, M3.Space1));
		_ = M3Widgets.Combo("##gallery_combo_empty", ref _comboEmpty, _comboItems, width, "Nothing picked yet");

		Heading("Search, enums and item tooltips", isNew: true);
		_bigComboItems ??= BigComboItems();
		_ = M3Widgets.Combo("##gallery_combo_big", ref _bigComboIndex, _bigComboItems, width, search: true);
		Caption("5,000 items with a search box. Enter picks the first match, and only the rows in view are drawn.");
		ImGui.Dummy(new Vector2(0f, M3.Space1));
		_ = M3Widgets.Combo("##gallery_combo_enum", ref _enumChoice, width, itemTooltip: value => $"Picks {value}");
		Caption("An enum combo. Labels come from the value names, or pass your own.");
		ImGui.Dummy(new Vector2(0f, M3.Space1));
		_ = M3Widgets.Combo("##gallery_combo_rules", ref _ruleIndex, _comboItems.Length, i => _comboItems[i], width,
			itemEnabled: i => i != 2, itemTooltip: i => i == 2 ? "Items can be disabled, and say why" : null);
		ImGui.Dummy(new Vector2(0f, M3.Space1));
		_ = M3Widgets.Combo("##gallery_combo_off", ref _comboIndex, _comboItems, width, enabled: false, tooltip: "A disabled combo");
		_ = M3Widgets.RowCombo("Row combo###gallery_row_combo", ref _rowComboIndex, _sizeOptions, "A combo in a setting row.");
		_ = M3Widgets.RowCombo("Row enum combo###gallery_row_enum", ref _rowEnum, "Sized to its longest label.");
		_ = M3Widgets.RowCombo("Row combo from a count###gallery_row_count", ref _rowCountIndex, _comboItems.Length, i => _comboItems[i],
			"Labels each item on demand instead of taking a list.");
		DrawInputAdditions(width);

		Heading("Segmented rows", isNew: true);
		_ = M3Widgets.RowSegmented("Report window###gallery_row_segmented", ref _rowSegment, _textSegments, "A few choices that should all stay in view.");
		_ = M3Widgets.RowSegmented("Aspect###gallery_row_segmented_icons", ref _rowSegmentIcons, _iconSegments, "Icons work too, and the buttons shrink in a narrow row.");

		Heading("Number fields", isNew: true);
		_ = M3Widgets.RowNumber("Max distance###gallery_distance", ref _distance, 0.1f, 0f, 30f, "%.1f", "y",
			"Typed values are clamped to 0 - 30. The buttons repeat while held.");
		_ = M3Widgets.RowNumber("Execution delay###gallery_delay", ref _delay, 50, 0, 1500, "ms", "Whole numbers, in steps of 50.");
		var fieldWidth = M3Widgets.NumberFieldWidth();
		_ = M3Widgets.NumberField("##gallery_number_bare", ref _distance, fieldWidth, format: "%.2f");
		Beside("A bare field, with no steps or unit.");

		Heading("Number ranges", isNew: true);
		_ = M3Widgets.RowIntRange("Item level###gallery_int_range", ref _levelLow, ref _levelHigh, 1, 999, null,
			"Two fields, for ranges too wide for a slider. Raising one past the other carries it along.");

		Heading("Picker fields", isNew: true);
		const string PickerMenu = "##gallery_picker_menu";
		var pickerLabel = _pickerChoice >= 0 ? _pickerChoices[_pickerChoice] : "Pick an element";
		if (M3Widgets.PickerField("##gallery_picker", pickerLabel, width, ImGui.IsPopupOpen(PickerMenu), _pickerChoice < 0))
		{
			M3Menu.Open(PickerMenu);
		}

		using (var picker = M3Menu.Begin(PickerMenu))
		{
			if (picker.IsOpen)
			{
				for (var i = 0; i < _pickerChoices.Length; i++)
				{
					if (M3Menu.Item($"##gallery_picker_{i}", _pickerChoices[i], selected: i == _pickerChoice))
					{
						_pickerChoice = i;
					}
				}
			}
		}

		Caption("Looks like a combo, but opens a popup of your own, such as a searchable list with icons.");

		Heading("Hotkeys", isNew: true);
		_ = M3Widgets.RowHotkey("Open the main window###gallery_hotkey", ref _hotkey, "Click, then press a key. Escape cancels.");
		_ = M3Widgets.RowHotkey("Hold to show###gallery_hold_key", ref _holdKey, "Only the key; Ctrl, Shift and Alt are ignored.", modifiers: false);
		_ = M3Widgets.RowHotkey("Hold to inspect###gallery_modifier_key", ref _modifierKey, "Ctrl, Shift or Alt on their own count too: press and let go.",
			modifiers: false, modifierKeys: true);

		Heading("Text rows and help markers", isNew: true);
		_ = M3Widgets.RowText("Lifestream command###gallery_row_text", ref _rowText, "auto", "A text field in a setting row.");
		_ = M3Widgets.RowText("API key###gallery_row_secret", ref _secret, "Paste your key", "Masked as you type.", password: true);
		ImGui.AlignTextToFramePadding();
		ImGui.TextUnformatted("Follow distance");
		ImGui.SameLine(0f, M3.Space1);
		M3Widgets.HelpMarker("A help marker explains a control on hover. It's as tall as a frame, so it lines up with controls.");
		ImGui.SameLine(0f, M3.Space3);
		M3Widgets.HelpMarker("Help markers take any icon and colour.", FontAwesomeIcon.ExclamationTriangle, M3.Scheme.Warning);

		Heading("Hex colours", isNew: true);
		var hexOrigin = ImGui.GetCursorScreenPos();
		var hexWidth = MathF.Min(220f * M3.Scale, RowWidth);
		var hexOk = M3ColorMath.TryParseHex(_hexText, out var hexColor);
		_ = M3Widgets.TextField("##gallery_hex", "Hex colour", ref _hexText, hexWidth, 16,
			hexOk ? $"Reads as {M3ColorMath.ToHex(hexColor, hexColor.W < 1f)}" : "Use #RGB, #RGBA, #RRGGBB or #RRGGBBAA.",
			!hexOk, FontAwesomeIcon.Hashtag);

		if (hexOk)
		{
			var after = ImGui.GetCursorScreenPos();
			float labelSize;
			using (ImRaii.PushFont(M3.LabelSmall))
			{
				labelSize = ImGui.GetFontSize();
			}

			var fieldMiddle = hexOrigin.Y + (labelSize * 0.5f) + (M3Widgets.TextFieldHeight * 0.5f);
			ImGui.SetCursorScreenPos(new Vector2(hexOrigin.X + hexWidth + M3.Space3, fieldMiddle - (M3Widgets.ColorSwatchSize * 0.5f)));
			if (M3Widgets.ColorSwatch("##gallery_hex_swatch", ref hexColor, tooltip: "Pick, and the field follows"))
			{
				_hexText = M3ColorMath.ToHex(hexColor, hexColor.W < 1f);
			}

			ImGui.SetCursorScreenPos(after);
		}
	}

	#endregion

	#region Feedback

	private static void DrawFeedback()
	{
		var scale = M3.Scale;
		var width = RowWidth;

		Heading("Banners");
		(M3Severity Severity, FontAwesomeIcon Icon, string Message, string? Action)[] banners =
		[
			(M3Severity.Neutral, FontAwesomeIcon.InfoCircle, "A neutral banner, in the accent colour.", null),
			(M3Severity.Info, FontAwesomeIcon.Lightbulb, "An info banner, like the rotating usage tip.", "Copy"),
			(M3Severity.Success, FontAwesomeIcon.CheckCircle, "A success banner.", null),
			(M3Severity.Warning, FontAwesomeIcon.ExclamationTriangle, "A warning banner with an action. Long messages wrap onto further lines instead of running under the action button.", "Details"),
			(M3Severity.Error, FontAwesomeIcon.TimesCircle, "An error banner.", "Fix"),
		];

		foreach (var (severity, icon, message, action) in banners)
		{
			if (M3Widgets.Banner($"##banner_{severity}", message, severity, icon, action, "Banners take a tooltip"))
			{
				Pressed($"{severity} banner action");
			}

			ImGui.Dummy(new Vector2(0f, M3.Space1));
		}

		Heading("Linear progress");
		M3Widgets.LinearProgress(new Vector2(width, 6f * scale), _progress, 0.75f);
		ImGui.Dummy(new Vector2(0f, M3.Space1));
		_ = M3Widgets.Slider("##gallery_progress", ref _progress, 0f, 1f, $"{_progress:P0}", 200f * scale);
		Caption("The tick marks a threshold, here 75%.");

		Heading("Indeterminate linear progress", isNew: true);
		M3Widgets.LinearProgressIndeterminate(new Vector2(width, 4f * scale));

		Heading("Circular progress", isNew: true);
		var flow = new M3Flow(M3.Space3, RowWidth);
		flow.Next(48f * scale);
		M3Widgets.CircularProgress(48f * scale, _progress);
		flow.Next(64f * scale);
		M3Widgets.CircularProgress(64f * scale, _progress, 6f);
		flow.Next(48f * scale);
		M3Widgets.CircularProgress(48f * scale);
		flow.Next(24f * scale);
		M3Widgets.CircularProgress(24f * scale, null, 3f);
		flow.Next(24f * scale);
		ImGui.Dummy(new Vector2(24f * scale));
		M3Widgets.Spinner(ImGui.GetWindowDrawList(), ImGui.GetItemRectMin() + new Vector2(12f * scale), 10.5f * scale, M3.Scheme.Tertiary, 3f * scale);
		Caption("Determinate ones follow the slider above. The last is a bare Spinner, which draws anywhere in any colour.");

		Heading("Badges", isNew: true);
		flow = new M3Flow(M3.Space2, RowWidth);
		(FontAwesomeIcon Icon, string? Text, string Tip)[] badges =
		[
			(FontAwesomeIcon.Bell, null, "A dot"),
			(FontAwesomeIcon.Envelope, "3", "A count"),
			(FontAwesomeIcon.Inbox, M3Widgets.BadgeCount(1200), "Counts cap at 999+"),
		];

		for (var i = 0; i < badges.Length; i++)
		{
			var (icon, text, tip) = badges[i];
			flow.Next(M3Widgets.IconButtonSize);
			_ = M3Widgets.IconButton($"##badge_{i}", icon, tip, M3ButtonStyle.Tonal);
			M3Widgets.Badge(text);
		}

		flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.None, "Updates"));
		_ = M3Widgets.Button("##badge_button", "Updates", M3ButtonStyle.Outlined);
		M3Widgets.Badge("New", M3.Scheme.Tertiary);

		Heading("Tags", isNew: true);
		ImGui.AlignTextToFramePadding();
		ImGui.TextUnformatted("Savage module");
		ImGui.SameLine(0f, M3.Space2);
		M3Badge.Draw("Beta", M3.Scheme.Tertiary, "Tags take a tooltip");

		var rowHeight = 32f * scale;
		ImGui.Dummy(new Vector2(width, rowHeight));
		var rowMin = ImGui.GetItemRectMin();
		var drawList = ImGui.GetWindowDrawList();
		const string drawn = "A custom-drawn row";
		var textSize = ImGui.CalcTextSize(drawn);
		drawList.AddText(new Vector2(rowMin.X, rowMin.Y + ((rowHeight - textSize.Y) * 0.5f)), M3.U32(M3.Scheme.OnSurface), drawn);
		var tagSize = M3Badge.Size("Untested");
		_ = M3Badge.Paint(drawList, new Vector2(rowMin.X + textSize.X + M3.Space2, rowMin.Y + ((rowHeight - tagSize.Y) * 0.5f)), "Untested", M3.Scheme.Warning);
		Caption("M3Badge.Paint draws a tag anywhere, without taking up layout space.");

		Heading("Snackbars", isNew: true);
		Caption("Shown along the bottom of this window, one at a time. Hovering one holds it on screen.");
		flow = new M3Flow(M3.Space2, RowWidth);
		flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.None, "Message"));
		if (M3Widgets.Button("##snack_plain", "Message", M3ButtonStyle.Tonal))
		{
			M3Snackbar.Show("Copied to clipboard");
		}

		flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.None, "With action"));
		if (M3Widgets.Button("##snack_action", "With action", M3ButtonStyle.Tonal))
		{
			M3Snackbar.Show("Rotation settings reset", "Undo", () => M3Snackbar.Show("Undone"));
		}

		flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.None, "Long text"));
		if (M3Widgets.Button("##snack_long", "Long text", M3ButtonStyle.Tonal))
		{
			M3Snackbar.Show("A longer snackbar wraps onto a second line when it will not fit on one, and stays up for the long duration.",
				"Got it", duration: M3Snackbar.LongDuration);
		}

		flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.None, "With severity"));
		if (M3Widgets.Button("##snack_severity", "With severity", M3ButtonStyle.Tonal))
		{
			M3Severity[] severities = [M3Severity.Success, M3Severity.Info, M3Severity.Warning, M3Severity.Error];
			var severity = severities[_snackSeverity++ % severities.Length];
			M3Snackbar.Show($"A {severity.ToString().ToLowerInvariant()} message carries its icon", severity: severity);
		}

		flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.None, "Queue three"));
		if (M3Widgets.Button("##snack_queue", "Queue three", M3ButtonStyle.Tonal))
		{
			M3Snackbar.Show("First of three", duration: 2f);
			M3Snackbar.Show("Second of three", duration: 2f);
			M3Snackbar.Show("Third of three", duration: 2f);
		}

		Heading("Dialogs", isNew: true);
		flow = new M3Flow(M3.Space2, RowWidth);
		flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.Undo, "With hero icon"));
		if (M3Widgets.Button("##dialog_icon_open", "With hero icon", M3ButtonStyle.Tonal, FontAwesomeIcon.Undo))
		{
			M3Dialog.Open("##gallery_dialog_icon");
		}

		flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.None, "Plain"));
		if (M3Widgets.Button("##dialog_plain_open", "Plain", M3ButtonStyle.Tonal))
		{
			M3Dialog.Open("##gallery_dialog_plain");
		}

		DrawDialogs();

		Heading("Empty state", isNew: true);
		using (var card = M3Card.Begin("gallery_empty_state", null, style: M3CardStyle.Outlined))
		{
			if (M3Widgets.EmptyState("##gallery_empty", "No rotations loaded",
				"Download the rotations for your job, or point the plugin at a local folder.", FontAwesomeIcon.Inbox, "Download"))
			{
				Pressed("Empty state action");
			}
		}

		Heading("Tooltips");
		_ = M3Widgets.Button("##tooltip_button", "Hover for a tooltip", M3ButtonStyle.Outlined, FontAwesomeIcon.InfoCircle);
		M3Tooltip.Hovered("Tooltips go through M3Tooltip, which a plugin can route to its own handler.");
	}

	private static void DrawDialogs()
	{
		using (var dialog = M3Dialog.Begin("##gallery_dialog_icon", "Reset rotation settings?",
			"Every option of the current rotation goes back to its default. This cannot be undone.", FontAwesomeIcon.Undo))
		{
			if (dialog.IsOpen)
			{
				_ = M3Widgets.RowSwitch("Also reset action settings###gallery_dialog_switch", ref _dialogSwitch);
				if (M3Dialog.Actions([new("Cancel"), new("Reset", M3ButtonStyle.Danger, FontAwesomeIcon.Undo)]) == 1)
				{
					M3Snackbar.Show(_dialogSwitch ? "Pretended to reset everything" : "Pretended to reset the rotation");
				}
			}
		}

		using (var dialog = M3Dialog.Begin("##gallery_dialog_plain", "Discard changes?",
			"A dialog without a hero icon keeps its headline leading-aligned. Escape dismisses it."))
		{
			if (dialog.IsOpen && M3Dialog.Actions([new("Keep editing"), new("Discard", M3ButtonStyle.Filled)]) == 1)
			{
				Pressed("Discard");
			}
		}
	}

	#endregion

	#region Layout

	private static void DrawLayout()
	{
		var s = M3.Scheme;

		DrawListItems();
		Heading("Cards");
		Caption("Card padding and the gap under each card follow the padding setting, and pull in at Tight density.");
		foreach (var style in Enum.GetValues<M3CardStyle>())
		{
			using var card = M3Card.Begin($"gallery_card_{style}", $"{style} card", FontAwesomeIcon.Square, style: style,
				subtitle: "A subtitle wraps under the title.");
			ImGui.TextWrapped("Card content is inset from the accent rail, and wrapped text stops at the card's padding.");
		}

		using (var card = M3Card.Begin("gallery_card_accent", "Accented card", FontAwesomeIcon.Leaf, s.Tertiary))
		{
			_ = M3Widgets.RowSwitch("A setting inside a card###gallery_card_switch", ref _rowSwitch);
		}

		Heading("Accent cycle", isNew: true);
		Caption("M3.AccentFor cycles primary, tertiary and secondary by index, so neighbouring cards can be told apart.");
		for (var i = 0; i < 3; i++)
		{
			using var card = M3Card.Begin($"gallery_accent_cycle_{i}", $"AccentFor({i})", FontAwesomeIcon.Square, M3.AccentFor(i));
		}

		Heading("Expandable card");
		using (var card = M3ExpandableCard.Begin("gallery_expandable", "Expandable card", ref _expanded, FontAwesomeIcon.LayerGroup,
			badge: "2 settings", badgeAccent: s.Tertiary))
		{
			if (card.Expanded)
			{
				_ = M3Widgets.RowSwitch("First setting###gallery_expand_a", ref _parentSetting);
				_ = M3Widgets.RowDragInt("Second setting###gallery_expand_b", ref _childValue, 0, 100);
			}
		}

		Heading("Setting rows");
		var plain = M3SettingRow.Begin("A row with no control", null, Vector2.Zero);
		M3SettingRow.End(plain);

		var withIcon = M3SettingRow.Begin("Leading icon and supporting text", "Supporting text wraps beneath the headline.",
			M3Widgets.SwitchSize(), leadingIcon: FontAwesomeIcon.Bolt);
		_ = M3Widgets.Switch("##row_icon_switch", ref _rowWithIcon);
		M3SettingRow.End(withIcon);

		var disabledValue = true;
		var disabled = M3SettingRow.Begin("Disabled row", "Label, icon and control all dim.", M3Widgets.SwitchSize(),
			leadingIcon: FontAwesomeIcon.Ban, disabled: true);
		_ = M3Widgets.Switch("##row_disabled_switch", ref disabledValue, enabled: false);
		M3SettingRow.End(disabled);

		var struck = M3SettingRow.Begin("Struck-through row: hidden by a job filter, kept in place so the list does not reflow",
			null, Vector2.Zero, strikeThrough: true);
		M3SettingRow.End(struck);

		var tinted = M3SettingRow.Begin("Custom label colour", null, Vector2.Zero, s.Tertiary);
		M3SettingRow.End(tinted);

		if (M3SettingRow.NavigationRow("##gallery_nav_row", "Navigation row", "The whole row is one target.",
			FontAwesomeIcon.ExternalLinkAlt, FontAwesomeIcon.ChevronRight, s.Tertiary))
		{
			Pressed("Navigation row");
		}

		Heading("Sub-groups");
		_ = M3Widgets.RowSwitch("Parent setting###gallery_parent", ref _parentSetting, "Dependent settings indent under it while it is on.");
		if (_parentSetting)
		{
			using var group = M3SubGroup.Begin();
			_ = M3Widgets.RowSwitch("Dependent switch###gallery_child", ref _childSetting);
			_ = M3Widgets.RowDragInt("Dependent value###gallery_child_value", ref _childValue, 0, 100);
		}

		Heading("Structure");
		Caption("A divider:");
		M3Widgets.Divider();
		M3Widgets.SectionLabel("A section label with an accent", s.Tertiary);

		Heading("Action icons");
		DrawActionIcons();

		Heading("Tree", isNew: true);
		Caption("Click a branch to open it, or use the arrow keys. Right-click a fish for its menu.");
		DrawTree();

		Heading("Reorder list", isNew: true);
		Caption("Drag a row, or hold Ctrl and press up or down while a row has keyboard focus.");
		if (M3Widgets.ReorderList("##gallery_order", _order, step => step, ref _orderSelected, step => $"{step}: drag to move"))
		{
			M3Snackbar.Show($"New order: {string.Join(", ", _order)}", duration: 2f);
		}

		Heading("Splitter", isNew: true);
		Caption("Drag a handle to resize the panes, or double-click it to reset. Splitters nest.");
		DrawSplitter();
	}

	private static void DrawSplitter()
	{
		var scale = M3.Scale;
		using var outer = M3Splitter.Begin("##gallery_split", ref _splitRatio, M3SplitLayout.Columns, 120f * scale, 160f * scale,
			new Vector2(RowWidth, 220f * scale), framed: true, resetRatio: 0.35f);
		if (outer)
		{
			M3Text.Draw("First pane", M3TextStyle.Label);
			Caption($"{_splitRatio:P0} of the width");
		}

		if (!M3Splitter.Next())
		{
			return;
		}

		using var inner = M3Splitter.Begin("##gallery_split_inner", ref _splitInner, M3SplitLayout.Rows, 48f * scale, 48f * scale, resetRatio: 0.5f);
		if (inner)
		{
			ImGui.SetCursorPos(new Vector2(M3.Space2, M3.Space2));
			M3Text.Draw("Top pane", M3TextStyle.Label);
		}

		if (M3Splitter.Next())
		{
			ImGui.SetCursorPos(new Vector2(M3.Space2, M3.Space2));
			M3Text.Draw("Bottom pane", M3TextStyle.Label);
		}
	}

	private static void DrawTree()
	{
		(string Zone, string[] Fish)[] zones =
		[
			("La Noscea", ["Malm Kelp", "Ogre Barracuda", "Navigator's Dagger"]),
			("The Black Shroud", ["Dark Bass", "Shadow Catfish"]),
			("Thanalan", ["Dustfish", "Sandfish", "Storm Core"]),
		];

		using var expansion = M3Tree.Node("gallery_tree_arr", "A Realm Reborn", icon: FontAwesomeIcon.Globe, defaultOpen: true, trailing: "8 fish");
		if (!expansion.Open)
		{
			return;
		}

		foreach (var (zone, fish) in zones)
		{
			using var zoneNode = M3Tree.Node($"gallery_tree_{zone}", zone, icon: FontAwesomeIcon.MapMarkerAlt, trailing: fish.Length.ToString());
			if (!zoneNode.Open)
			{
				continue;
			}

			foreach (var name in fish)
			{
				using var leaf = M3Tree.Node($"gallery_tree_{name}", name, _treeSelected == name, leaf: true, icon: FontAwesomeIcon.Fish);
				if (leaf.Clicked)
				{
					_treeSelected = name;
				}

				using var menu = M3Menu.BeginContext($"gallery_tree_menu_{name}");
				if (menu.IsOpen)
				{
					DrawFishMenu(name);
				}
			}
		}
	}

	private static void DrawFishMenu(string name)
	{
		M3Menu.Heading(name);
		if (M3Menu.Item("##fish_alarm", "Add alarm", FontAwesomeIcon.Bell, shortcut: "Ctrl+A"))
		{
			Pressed($"Alarm for {name}");
		}

		if (M3Menu.Item("##fish_copy", "Copy name", FontAwesomeIcon.Copy))
		{
			ImGui.SetClipboardText(name);
		}

		using (var sub = M3Menu.BeginSub("##fish_list", "Add to list", FontAwesomeIcon.ListUl))
		{
			if (sub.IsOpen)
			{
				foreach (var list in (ReadOnlySpan<string>)["Daily", "Weekly", "Big fish"])
				{
					if (M3Menu.Item($"##fish_list_{list}", list))
					{
						Pressed($"{name} added to {list}");
					}
				}
			}
		}

		M3Menu.Divider();
		_ = M3Menu.Item("##fish_remove", "Remove", FontAwesomeIcon.TrashAlt, enabled: false, tooltip: "Disabled items can say why");
	}

	private static void DrawActionIcons()
	{
		var scale = M3.Scale;
		var flow = new M3Flow(M3.Space2, RowWidth);
		foreach (var size in _actionIconSizes)
		{
			flow.Next(size * scale);
			_ = M3ActionIcon.Draw($"##gallery_action_{size}", _demoIcons[0], size * scale, tooltip: $"{size}px");
		}

		flow.Next(48f * scale);
		_ = M3ActionIcon.Draw("##gallery_action_empty", null, 48f * scale, tooltip: "Empty slot");

		flow.Next(48f * scale);
		_ = M3ActionIcon.Draw("##gallery_action_disabled", _demoIcons[1], 48f * scale, enabled: false, tooltip: "Disabled");

		Caption("With cooldowns and charges:");
		var time = (float)ImGui.GetTime();
		flow = new M3Flow(M3.Space1, RowWidth);
		for (var i = 0; i < _demoIcons.Length; i++)
		{
			var recast = 2.5f + (i * 5f);
			var charges = i % 3 == 2 ? 3 : 0;
			var elapsed = (time + (i * 1.7f)) % (recast * MathF.Max(1, charges));
			var cooldown = new M3Cooldown(i % 4 != 0, recast, elapsed, charges > 0 ? (int)(elapsed / recast) : 0, charges);

			flow.Next(44f * scale);
			_ = M3ActionIcon.Draw($"##gallery_cooldown_{i}", _demoIcons[i], 44f * scale, cooldown);
		}

		Heading("Panels and tables", isNew: true);
		using (var panel = M3Panel.Begin("##gallery_panel", new Vector2(RowWidth, 130f * scale)))
		{
			if (panel)
			{
				using var tableStyle = M3Table.PushStyle();
				if (ImGui.BeginTable("##gallery_table", 3, ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.PadOuterX))
				{
					ImGui.TableSetupColumn("Item", ImGuiTableColumnFlags.WidthStretch, 2f);
					ImGui.TableSetupColumn("Have", ImGuiTableColumnFlags.WidthStretch, 1f);
					ImGui.TableSetupColumn("Done", ImGuiTableColumnFlags.WidthStretch, 1f);
					ImGui.TableNextRow(ImGuiTableRowFlags.Headers);
					ImGui.TableNextColumn();
					M3Table.Header("Item", center: false);
					ImGui.TableNextColumn();
					M3Table.Header("Have", "Held out of needed");
					ImGui.TableNextColumn();
					M3Table.Header("Done");
					foreach (var (name, have, need) in _tableRows)
					{
						ImGui.TableNextRow();
						ImGui.TableNextColumn();
						ImGui.TextUnformatted(name);
						ImGui.TableNextColumn();
						M3Table.CenteredText($"{have}/{need}");
						ImGui.TableNextColumn();
						var done = need > 0 ? (float)have / need : 1f;
						M3Table.Progress(done, $"{MathF.Min(done, 1f) * 100f:0}%", done >= 1f ? M3.Scheme.Success : M3.Scheme.Error);
					}

					ImGui.EndTable();
				}
			}
		}

		Caption("A bordered pane on a surface, with a table that has a plain header row and progress cells.");
	}

	#endregion

	#region Navigation

	private static void DrawNavigation()
	{
		var s = M3.Scheme;
		var scale = M3.Scale;

		Heading("Drawer and rail");
		M3NavItem[] items =
		[
			new("home", "Home", FontAwesomeIcon.Home, _navSelected == "home"),
			new("rotations", "Rotations", FontAwesomeIcon.Sync, _navSelected == "rotations", "Items take a tooltip", Badge: "2", Section: "Combat"),
			new("actions", "Actions", FontAwesomeIcon.Bolt, _navSelected == "actions", Section: "Combat"),
			new("jobs", "Jobs", FontAwesomeIcon.User, _navSelected == "jobs", "A texture can stand in for the icon", Section: "Combat",
				Texture: M3ActionIcon.GameIcon(_demoIcons[0])),
			new("settings", "Settings", FontAwesomeIcon.Cog, _navSelected == "settings", Section: "Plugin"),
			new("debug", "Debug", FontAwesomeIcon.Bug, _navSelected == "debug", Accent: s.Tertiary, Section: "Plugin"),
		];

		var height = 300f * scale;
		using (var drawer = ImRaii.Child("##gallery_drawer", new Vector2(220f * scale, height), false))
		{
			if (drawer)
			{
				_navSelected = M3Navigation.Draw("gallery_drawer", items, expanded: true) ?? _navSelected;
			}
		}

		ImGui.SameLine(0f, M3.Space3);

		using (var rail = ImRaii.Child("##gallery_rail", new Vector2(88f * scale, height), false))
		{
			if (rail)
			{
				_navSelected = M3Navigation.Draw("gallery_rail", items, expanded: false) ?? _navSelected;
			}
		}

		ImGui.SameLine(0f, M3.Space3);

		using (var strip = ImRaii.Child("##gallery_icon_strip", new Vector2(M3Navigation.IconStripWidth, height), false))
		{
			if (strip)
			{
				_navSelected = M3Navigation.Draw("gallery_icon_strip", items, expanded: false, iconsOnly: true) ?? _navSelected;
			}
		}

		Caption($"The drawer collapses to the rail below {M3Navigation.DrawerBreakpoint:0}dp. Both share one selection.");
		Caption("Sections put a heading over each group in the drawer, and a divider in the rail.");
		Caption("The icon strip keeps the sidebar out of the way. Names show on hover.");

		Heading("Tabs", isNew: true);
		Caption("The page switcher at the top of this gallery is a primary tab row too.");
		var picked = M3Navigation.Tabs("##gallery_tabs_icons", _demoIconTabs, _tabIcons, width: RowWidth);
		if (picked >= 0)
		{
			_tabIcons = picked;
		}

		ImGui.Dummy(new Vector2(0f, M3.Space2));
		picked = M3Navigation.Tabs("##gallery_tabs_text", _demoTextTabs, _tabText, width: RowWidth);
		if (picked >= 0)
		{
			_tabText = picked;
		}

		ImGui.Dummy(new Vector2(0f, M3.Space2));
		picked = M3Navigation.Tabs("##gallery_tabs_secondary", _demoSecondaryTabs, _tabSecondary, secondary: true, width: RowWidth);
		if (picked >= 0)
		{
			_tabSecondary = picked;
		}

		Caption("Secondary tabs, for a second level under primary ones.");

		Heading("Scrolling tabs", isNew: true);
		Caption("When the labels won't fit, the row scrolls instead of shortening them. The arrows and the mouse wheel move it.");
		picked = M3Navigation.Tabs("##gallery_tabs_many", _manyTabItems, _manyTabs, width: MathF.Min(RowWidth, 520f * scale));
		if (picked >= 0)
		{
			_manyTabs = picked;
		}

		Heading("Controller", isNew: true);
		var dot = ImGui.GetCursorScreenPos() + new Vector2(6f * scale, ImGui.GetTextLineHeight() * 0.5f);
		ImGui.Dummy(new Vector2(14f * scale, ImGui.GetTextLineHeight()));
		M3Draw.StatusDot(ImGui.GetWindowDrawList(), dot, M3Gamepad.NavActive ? s.Success : s.OnSurfaceVariant);
		Beside(M3Gamepad.NavActive ? "A controller is driving the interface." : "Turn on Dalamud's gamepad navigation to try these.", false);
		Caption("Square or X opens a right-click menu on the focused control, such as the button below.");
		Caption("L1 and R1 step through the pages of a shell window, and a shell or tab row can do the same with M3Gamepad.PageStep.");
		Caption(M3Gamepad.InputBlockingEnabled
			? "Input blocking is on: the game ignores the controller while a window like this has controller focus."
			: "With M3Gamepad.EnableInputBlocking, the game ignores the controller while one of your windows has controller focus.");

		Heading("Menus", isNew: true);
		Caption("A menu from a button, with a submenu. Picking an item closes every open menu. Right-click the button for the same menu.");
		if (M3Widgets.Button("##gallery_menu_open", "Open menu", M3ButtonStyle.Tonal, FontAwesomeIcon.EllipsisH))
		{
			M3Menu.Open("##gallery_menu");
		}

		using (var context = M3Menu.BeginContext("##gallery_menu_context"))
		{
			if (context.IsOpen)
			{
				DrawFishMenu("Striking Dummy");
			}
		}

		using var menu = M3Menu.Begin("##gallery_menu");
		if (menu.IsOpen)
		{
			DrawFishMenu("Striking Dummy");
		}
	}

	#endregion

	#region Charts

	private static void DrawCharts()
	{
		var scale = M3.Scale;
		var width = RowWidth;

		Heading("Stacked bars", isNew: true);
		Caption("Catches by size. Hover a column for every value in it.");
		M3Chart.Bars("##gallery_chart_stacked", _sizeBuckets, _sizeSeries, new Vector2(width, 220f * scale), yTitle: "Catches", xTitle: "Size (ilms)");

		Heading("Grouped bars", isNew: true);
		M3Chart.Bars("##gallery_chart_grouped", _sizeBuckets, _sizeSeries, new Vector2(width, 220f * scale), stacked: false, yTitle: "Catches");

		Heading("Lines", isNew: true);
		Caption("The crosshair snaps to the nearest hour and lists both series.");
		M3Chart.Lines("##gallery_chart_lines", _hours, _hourSeries, new Vector2(width, 200f * scale), value => value.ToString("0.0"));

		Heading("Single series", isNew: true);
		Caption("One series needs no legend; the heading says what it is.");
		M3Chart.Bars("##gallery_chart_single", _sizeBuckets, [_sizeSeries[0]], new Vector2(width, 160f * scale));

		Heading("Table view", isNew: true);
		Caption("The same numbers as a table, so nothing depends on hovering.");
		M3Chart.Table("##gallery_chart_table", _sizeBuckets, _sizeSeries, categoryTitle: "Size");

		Heading("Timeline", isNew: true);
		Caption("Click or drag to seek, scroll to zoom, Shift+scroll or right-drag to pan, double-click to fit. Drag the bar underneath to move the view.");
		DrawTimeline(width);
	}

	private static void DrawTimeline(float width)
	{
		var s = M3.Scheme;
		const double length = 90;
		if (_timelinePlaying)
		{
			_timelineNow += ImGui.GetIO().DeltaTime;
			if (_timelineNow >= length)
			{
				_timelineNow = length;
				_timelinePlaying = false;
			}
		}

		if (M3Widgets.IconButton("##gallery_timeline_play", _timelinePlaying ? FontAwesomeIcon.Pause : FontAwesomeIcon.Play, _timelinePlaying ? "Pause" : "Play"))
		{
			_timelinePlaying = !_timelinePlaying;
			if (_timelinePlaying && _timelineNow >= length)
			{
				_timelineNow = 0;
			}
		}

		ImGui.SameLine(0f, M3.Space2);
		var follow = _timeline.Follow;
		if (M3Widgets.LabeledCheckbox("Follow the playhead", ref follow))
		{
			_timeline.Follow = follow;
		}

		Beside(M3Timeline.FormatTime(_timelineNow, 0.01));

		_timeline.Begin("##gallery_timeline", 0, length, _timelineNow, width);
		_timeline.Band(0, 33, s.Primary, "Phase 1");
		_timeline.Band(33, 58, s.Tertiary, "Adds");
		_timeline.Band(58, length, s.Secondary, "Phase 2");

		_timeline.Lane("Casts", FontAwesomeIcon.Bolt, stack: true);
		for (var i = 0; i < _timelineCasts.Length; i++)
		{
			var (start, duration, name) = _timelineCasts[i];
			_timeline.Range(start, start + duration, M3Chart.SeriesColor(i), name, $"{name}: {M3Timeline.FormatTime(start, 0.1)} for {duration:0.0}s", i, _timelineSelected == i);
		}

		_timeline.Lane("Deaths", FontAwesomeIcon.SkullCrossbones, s.Error);
		_timeline.Marker(29.4, s.Error, M3TimelineMarker.Icon, "Player died to Stack", 100, selected: _timelineSelected == 100, icon: FontAwesomeIcon.SkullCrossbones);
		_timeline.Marker(64.1, s.Error, M3TimelineMarker.Icon, "Player died to Knockback", 101, selected: _timelineSelected == 101, icon: FontAwesomeIcon.SkullCrossbones);

		_timeline.Lane("Warnings", FontAwesomeIcon.ExclamationTriangle, s.Warning);
		_timeline.Marker(17.8, s.Warning, M3TimelineMarker.Triangle, "Unpredicted hit: Line AOE", 200, selected: _timelineSelected == 200);
		_timeline.Marker(45.2, s.Warning, M3TimelineMarker.Diamond, "Component error", 201, selected: _timelineSelected == 201);
		_timeline.Marker(70, s.Info, M3TimelineMarker.Tick, "User marker", 202, selected: _timelineSelected == 202);

		var result = _timeline.End();
		if (result.Seek is { } seek)
		{
			_timelineNow = seek;
		}

		if (result.Clicked is { } clicked)
		{
			_timelineSelected = clicked;
			if (clicked >= 0 && clicked < _timelineCasts.Length)
			{
				_timelineNow = _timelineCasts[clicked].Start;
			}
		}

		if (result.RightClicked is { } right)
		{
			Pressed($"Right-clicked item {right}");
		}
	}

	#endregion

	#region Helpers

	private static void Heading(string title, bool isNew = false)
	{
		M3Widgets.SectionLabel(isNew ? $"{title} - new" : title, isNew ? M3.Scheme.Tertiary : null);
	}

	private static float RowWidth => ImGui.GetContentRegionAvail().X - M3Card.RightInset;

	private static void Caption(string text)
	{
		using var color = ImRaii.PushColor(ImGuiCol.Text, M3.TextColor(M3.Scheme.OnSurfaceVariant, 0.9f));
		ImGui.TextUnformatted(text);
	}

	private static void Beside(string text, bool muted = true)
	{
		var height = ImGui.GetItemRectSize().Y;
		ImGui.SameLine(0f, M3.Space2);
		ImGui.SetCursorPosY(ImGui.GetCursorPosY() + ((height - ImGui.GetTextLineHeight()) * 0.5f));

		if (muted)
		{
			Caption(text);
		}
		else
		{
			ImGui.TextUnformatted(text);
		}
	}

	private static void Pressed(string what)
	{
		M3Snackbar.Show($"{what} pressed", duration: 2f);
	}

	private static string[] HourLabels()
	{
		var labels = new string[24];
		for (var hour = 0; hour < labels.Length; hour++)
		{
			labels[hour] = $"{hour:00}:00";
		}

		return labels;
	}

	private static float[] Hourly(Func<int, float> value)
	{
		var values = new float[24];
		for (var hour = 0; hour < values.Length; hour++)
		{
			values[hour] = value(hour);
		}

		return values;
	}

	private static string[] BigComboItems()
	{
		var items = new string[5000];
		for (var i = 0; i < items.Length; i++)
		{
			items[i] = $"Item {i + 1:0000}";
		}

		return items;
	}

	#endregion
}
