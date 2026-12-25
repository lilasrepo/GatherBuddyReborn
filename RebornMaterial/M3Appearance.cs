using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public static class M3Appearance
{
	private static string? _subtitlePlugin;
	private static string _subtitleText = string.Empty;
	public const string PageId = "appearance";
	public const string PageLabel = "Appearance";
	public const string PageSection = "Settings";
	public const string PageDescription = "Accent color, sizes, spacing, animations and layout";
	public const FontAwesomeIcon PageIcon = FontAwesomeIcon.Palette;

	public const float ScaleStep = 0.05f;
	public const float MotionStepPercent = 5f;
	public const float ContrastStepPercent = 5f;
	public const float WindowStepPercent = 5f;

	public const float MinTextScale = 0.75f;
	public const float MaxTextScale = 2f;
	public const float MinElementScale = 0.75f;
	public const float MaxElementScale = 2f;
	public const float MinPaddingScale = 0.5f;
	public const float MaxPaddingScale = 2f;
	public const float MinMotionScale = 0f;
	public const float MaxMotionScale = 2f;
	public const float MinWindowOpacity = 0.1f;

	public const float StandardElementBaseline = 0.75f;

	public static readonly M3ColorChoice[] StandardPresets =
	[
		new("Ocean", M3ColorMath.FromRgb(0x2F6DB5)),
		new("Teal", M3ColorMath.FromRgb(0x00897B)),
		new("Forest", M3ColorMath.FromRgb(0x3E8E41)),
		new("Amber", M3ColorMath.FromRgb(0xC98A00)),
		new("Violet", M3ColorMath.FromRgb(0x7E57C2)),
		new("Crimson", M3.DefaultSeed),
		new("Graphite", M3ColorMath.FromRgb(0x474A51)),
	];

	public static M3Density Density => M3.Settings.UiCompactLayout ? M3Density.Tight : M3Density.Compact;

	public static void ApplyDensity()
	{
		M3Window.DefaultDensity = Density;
	}

	public static M3ColorChoice[] AccentPresets(string defaultColorName, Vector4 defaultColor)
	{
		var presets = new List<M3ColorChoice>(StandardPresets.Length + 1)
		{
			new($"{defaultColorName} (default)", defaultColor with { W = 1f }),
		};

		foreach (var preset in StandardPresets)
		{
			if (!string.Equals(preset.Name, defaultColorName, StringComparison.OrdinalIgnoreCase))
			{
				presets.Add(preset);
			}
		}

		return [.. presets];
	}

	public static void Normalize(IM3Settings settings)
	{
		settings.UiTextScale = Clamp(settings.UiTextScale, MinTextScale, MaxTextScale);
		settings.UiElementScale = Clamp(settings.UiElementScale, MinElementScale, MaxElementScale);
		settings.UiPaddingScale = Clamp(settings.UiPaddingScale, MinPaddingScale, MaxPaddingScale);
		settings.UiMotionScale = Clamp(settings.UiMotionScale, MinMotionScale, MaxMotionScale);
		settings.UiTextContrast = float.IsFinite(settings.UiTextContrast) ? Math.Clamp(settings.UiTextContrast, M3.MinTextContrast, M3.MaxTextContrast) : 0f;
		var accent = settings.UiAccentColor;
		settings.UiAccentColor = float.IsFinite(accent.X) && float.IsFinite(accent.Y) && float.IsFinite(accent.Z)
			? new Vector4(Math.Clamp(accent.X, 0f, 1f), Math.Clamp(accent.Y, 0f, 1f), Math.Clamp(accent.Z, 0f, 1f), 1f)
			: M3.DefaultSeed;
	}

	public static float? NormalizeOpacity(float? opacity)
	{
		if (opacity is not { } value || !float.IsFinite(value))
		{
			return null;
		}

		value = Math.Clamp(value, MinWindowOpacity, 1f);
		return value >= 0.995f ? null : value;
	}

	public static float? NormalizeBlur(float? blur)
	{
		if (blur is not { } value || !float.IsFinite(value))
		{
			return null;
		}

		value = Math.Clamp(value, 0f, 1f);
		return value <= 0.005f ? null : value;
	}

	public static bool ThemeCard(string pluginName, ReadOnlySpan<M3ColorChoice> presets)
	{
		if (_subtitlePlugin != pluginName)
		{
			_subtitlePlugin = pluginName;
			_subtitleText = $"Applies to every {pluginName} window.";
		}

		var settings = M3.Settings;
		var changed = false;
		using (M3Card.Begin("appearance_theme", "Theme", FontAwesomeIcon.Palette, subtitle: _subtitleText))
		{
			var accent = settings.UiAccentColor;
			if (M3Widgets.RowColorChoices("Accent color", ref accent, presets,
				"The whole color scheme is built from this one color. Pick a preset, or the last swatch for your own color."))
			{
				settings.UiAccentColor = accent with { W = 1f };
				changed = true;
			}

			var text = settings.UiTextScale;
			if (M3Widgets.RowDragFloat("Text size", ref text, MinTextScale, MaxTextScale, "%.2fx",
				"Scales the text, on top of Dalamud's own font size.", step: ScaleStep))
			{
				settings.UiTextScale = MathF.Round(text, 2);
				changed = true;
			}

			var contrast = settings.UiTextContrast * 100f;
			if (M3Widgets.RowDragFloat("Text contrast", ref contrast, M3.MinTextContrast * 100f, M3.MaxTextContrast * 100f, "%.0f%%",
				"Brightens text and descriptions against the background. 0% is the standard look.", step: ContrastStepPercent))
			{
				settings.UiTextContrast = MathF.Round(contrast) / 100f;
				changed = true;
			}

			var element = settings.UiElementScale;
			if (M3Widgets.RowDragFloat("Control size", ref element, MinElementScale, MaxElementScale, "%.2fx",
				"Scales buttons, switches, fields and the other controls.", step: ScaleStep))
			{
				settings.UiElementScale = MathF.Round(element, 2);
				changed = true;
			}

			var padding = settings.UiPaddingScale;
			if (M3Widgets.RowDragFloat("Spacing", ref padding, MinPaddingScale, MaxPaddingScale, "%.2fx",
				"Scales the space around and between things, without resizing them.", step: ScaleStep))
			{
				settings.UiPaddingScale = MathF.Round(padding, 2);
				changed = true;
			}

			var reducedMotion = M3.IsInitialized && M3.PluginInterface.UiBuilder.ShouldUseReducedMotion;
			var motion = settings.UiMotionScale * 100f;
			if (M3Widgets.RowDragFloat("Animation length", ref motion, MinMotionScale * 100f, MaxMotionScale * 100f, "%.0f%%",
				reducedMotion
					? "Dalamud's Reduced Motion setting is active, so animations are currently off."
					: "How long animations take, such as folding a window or opening a card. 0% turns them off.",
				step: MotionStepPercent, enabled: !reducedMotion))
			{
				settings.UiMotionScale = MathF.Round(motion) / 100f;
				changed = true;
			}

			var compact = settings.UiCompactLayout;
			if (M3Widgets.RowSwitch("Compact layout", ref compact, "Tighter padding and shorter rows, so more fits on screen."))
			{
				settings.UiCompactLayout = compact;
				changed = true;
			}

			var inline = settings.UiInlineDescriptions;
			if (M3Widgets.RowSwitch("Inline descriptions", ref inline,
				"Show each setting's description under its name. Turn it off to show descriptions on hover instead."))
			{
				settings.UiInlineDescriptions = inline;
				changed = true;
			}

			var iconSidebar = settings.UiIconSidebar;
			if (M3Widgets.RowSwitch("Icons-only sidebar", ref iconSidebar,
				"Turn the sidebar into a narrow strip of icons. Hover an icon to see its name."))
			{
				settings.UiIconSidebar = iconSidebar;
				changed = true;
			}

			var isDefault = settings.UiTextScale == 1f && settings.UiElementScale == 1f && settings.UiPaddingScale == 1f && settings.UiMotionScale == 1f;
			if (M3Widgets.Button("##appearance_reset_sizes", "Reset sizes", M3ButtonStyle.Text, FontAwesomeIcon.Undo, enabled: !isDefault))
			{
				settings.UiTextScale = 1f;
				settings.UiElementScale = 1f;
				settings.UiPaddingScale = 1f;
				settings.UiMotionScale = 1f;
				changed = true;
			}
		}

		return changed;
	}

	public static bool WindowCard(M3FoldWindow window)
	{
		var changed = false;
		using (M3Card.Begin("appearance_window", "Window", FontAwesomeIcon.WindowMaximize, M3.Scheme.Secondary,
			subtitle: "Also available from the window options menu in the top-right bar."))
		{
			changed |= PinAndClickthrough(window, "Locks the window in place and keeps Escape from closing it.",
				"Lets clicks pass through the window. Use the top-right toggle to turn it back off.");
			changed |= OpacityRow(window, "##appearance_window");

			var blur = (window.BackgroundBlur ?? 0f) * 100f;
			if (window.AllowBackgroundBlur && M3Widgets.RowDragFloat("Background blur", ref blur, 0f, 100f, "%.0f%%",
				"Blurs the game world behind the window.", step: WindowStepPercent))
			{
				window.BackgroundBlur = NormalizeBlur(MathF.Round(blur) / 100f);
				changed = true;
			}

			var overrides = (window.AllowPinning && window.IsPinned)
				|| (window.AllowClickthrough && window.IsClickthrough)
				|| window.IsTopMost
				|| window.BgAlpha.HasValue
				|| window.WindowOpacity.HasValue
				|| (window.AllowBackgroundBlur && window.BackgroundBlur.HasValue);
			if (M3Widgets.Button("##appearance_reset_window", "Reset window", M3ButtonStyle.Text, FontAwesomeIcon.Undo, enabled: overrides))
			{
				if (window.AllowPinning)
				{
					window.SetPinned(false);
				}

				if (window.AllowClickthrough)
				{
					window.SetClickthrough(false);
				}

				window.IsTopMost = false;
				window.BgAlpha = null;
				window.WindowOpacity = null;
				if (window.AllowBackgroundBlur)
				{
					window.BackgroundBlur = null;
				}

				changed = true;
			}
		}

		return changed;
	}

	public static bool WindowGroup(string id, string title, M3Window window, FontAwesomeIcon icon = FontAwesomeIcon.WindowRestore)
	{
		var changed = false;
		using (M3Card.Begin(id, title, icon, M3.Scheme.Tertiary))
		{
			changed |= PinAndClickthrough(window, "Locks the window in place.", "Lets clicks pass through the window. Turn this off here to use the window again.");
			changed |= OpacityRow(window, id);

			var overrides = (window.AllowPinning && window.IsPinned)
				|| (window.AllowClickthrough && window.IsClickthrough)
				|| window.WindowOpacity.HasValue;
			using (ImRaii.PushId(id))
			{
				if (M3Widgets.Button("##reset", "Reset window", M3ButtonStyle.Text, FontAwesomeIcon.Undo, enabled: overrides))
				{
					if (window.AllowPinning)
					{
						window.SetPinned(false);
					}

					if (window.AllowClickthrough)
					{
						window.SetClickthrough(false);
					}

					window.WindowOpacity = null;
					changed = true;
				}
			}
		}

		return changed;
	}

	private static bool PinAndClickthrough(M3Window window, string pinSupporting, string clickthroughSupporting)
	{
		var changed = false;
		using (ImRaii.PushId(window.WindowName))
		{
			var pinned = window.IsPinned;
			if (window.AllowPinning && M3Widgets.RowSwitch("Pin window##pin", ref pinned, pinSupporting))
			{
				window.SetPinned(pinned);
				changed = true;
			}

			var clickthrough = window.IsClickthrough;
			if (window.AllowClickthrough && M3Widgets.RowSwitch("Clickthrough##clickthrough", ref clickthrough, clickthroughSupporting))
			{
				window.SetClickthrough(clickthrough);
				changed = true;
			}
		}

		return changed;
	}

	private static bool OpacityRow(M3Window window, string id)
	{
		var opacity = (window.WindowOpacity ?? 1f) * 100f;
		using (ImRaii.PushId(id))
		{
			if (!M3Widgets.RowDragFloat("Window opacity##opacity", ref opacity, MinWindowOpacity * 100f, 100f, "%.0f%%",
				"Fades the window and its controls. Text stays solid so it remains readable.", step: WindowStepPercent))
			{
				return false;
			}
		}

		window.WindowOpacity = NormalizeOpacity(MathF.Round(opacity) / 100f);
		return true;
	}

	private static float Clamp(float value, float min, float max)
	{
		return float.IsFinite(value) ? Math.Clamp(value, min, max) : 1f;
	}
}
