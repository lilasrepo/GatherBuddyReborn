using Dalamud.Game.ClientState.Keys;
using Dalamud.Interface.Utility;
using Dalamud.Plugin;

namespace RebornMaterial;

public static class M3
{
	public static readonly Vector4 DefaultSeed = M3ColorMath.FromRgb(0xB0201F);

	private static IDalamudPluginInterface? _pluginInterface;

	private static Vector4 _configuredSeed = DefaultSeed;
	private static bool _configuredLight;
	private static int _configuredContrast;
	private static M3Scheme _scheme = M3Scheme.FromSeed(DefaultSeed);
	private static readonly Dictionary<int, M3Scheme> _contrastSchemes = [];

	private static float _windowOpacity = 1f;

	private static float _windowScale = 1f;

	private static float _textScale = 1f;

	private static float _elementScale = 1f;

	private static float _paddingScale = 1f;

	private static float _motionScale = 1f;

	private static int _pushedBodyDepth;

	private static int _escapeFrame = -2;
	private static int _beginFrame = -1;

	private const int MaxCustomColors = 128;
	private static readonly Dictionary<(Vector4 Color, bool Harmonize), M3ColorRoles> _customColors = [];
	private static (Vector4 Primary, bool Light)? _customColorKey;

	public static IM3Settings Settings { get; set; } = new M3Settings();

	public static float ElementBaseline { get; set; } = 1f;

	public static bool IsInitialized => _pluginInterface != null;

	internal static IDalamudPluginInterface PluginInterface => _pluginInterface
		?? throw new InvalidOperationException("Call M3.Initialize from the plugin's constructor before drawing any RebornMaterial component.");

	public static void Initialize(IDalamudPluginInterface pluginInterface, IM3Settings? settings = null)
	{
		if (_pluginInterface != null)
		{
			_pluginInterface.ActivePluginsChanged -= OnActivePluginsChanged;
			_pluginInterface.UiBuilder.DefaultFontChanged -= OnDefaultFontChanged;
		}

		_pluginInterface = pluginInterface;
		_ = pluginInterface.Create<M3Services>();
		pluginInterface.ActivePluginsChanged += OnActivePluginsChanged;
		pluginInterface.UiBuilder.DefaultFontChanged += OnDefaultFontChanged;
		if (settings != null)
		{
			Settings = settings;
		}

		ReadSizes();
	}

	public static void Dispose()
	{
		M3Gamepad.Reset();
		M3Brand.Reset();
		M3Plugins.Invalidate();
		M3FoldWindow.ResetSnackbarHost();
		M3Fonts.DisposeAll();
		M3Fonts.ResetExtraGlyphs();
		M3Snackbar.Clear();
		M3Motion.Reset();
		M3CardHost.Reset();
		M3Widgets.Reset();
		M3Menu.Reset();
		M3Tree.Reset();
		M3Splitter.Reset();
		M3Navigation.Reset();
		M3Draw.Reset();
		M3Style.Reset();
		M3Chart.Reset();
		M3Tooltip.Reset();
		M3Services.Reset();
		M3Window.DefaultDensity = M3Density.Compact;
		_customColors.Clear();
		_customColorKey = null;
		_configuredSeed = DefaultSeed;
		_configuredLight = false;
		_configuredContrast = 0;
		_contrastSchemes.Clear();
		_scheme = M3Scheme.FromSeed(DefaultSeed);
		_windowOpacity = 1f;
		_windowScale = 1f;
		_textScale = 1f;
		_elementScale = 1f;
		_paddingScale = 1f;
		_motionScale = 1f;
		_pushedBodyDepth = 0;
		_escapeFrame = -2;
		_beginFrame = -1;
		ElementBaseline = 1f;
		Settings = new M3Settings();
		if (_pluginInterface != null)
		{
			_pluginInterface.ActivePluginsChanged -= OnActivePluginsChanged;
			_pluginInterface.UiBuilder.DefaultFontChanged -= OnDefaultFontChanged;
		}

		_pluginInterface = null;
	}

	private static void OnActivePluginsChanged(IActivePluginsChangedEventArgs args)
	{
		M3Plugins.Invalidate();
	}

	private static void OnDefaultFontChanged()
	{
		M3Fonts.InvalidateDefaultFonts();
	}

	public static float Scale => ImGuiHelpers.GlobalScale * _elementScale * _windowScale;

	public static float PaddingScale => Scale * _paddingScale;

	public static void BeginFrame()
	{
		var frame = ImGui.GetFrameCount();
		if (frame == _beginFrame)
		{
			return;
		}

		_beginFrame = frame;
		if (!ImGui.IsAnyItemActive())
		{
			ReadSizes();
		}

		M3Gamepad.BeginFrame();
	}

	private static void ReadSizes()
	{
		_textScale = Setting(Settings.UiTextScale, 0.5f, 3f);
		var baseline = float.IsFinite(ElementBaseline) && ElementBaseline > 0f ? Math.Clamp(ElementBaseline, 0.1f, 4f) : 1f;
		_elementScale = baseline * Setting(Settings.UiElementScale, 0.5f, 2.5f);
		_paddingScale = Setting(Settings.UiPaddingScale, 0f, 3f);
		_motionScale = Setting(Settings.UiMotionScale, 0f, 3f);
	}

	private static float Setting(float value, float min, float max)
	{
		return float.IsFinite(value) ? Math.Clamp(value, min, max) : 1f;
	}

	public static bool EscapeCaptured
	{
		get
		{
			var frame = ImGui.GetFrameCount();
			if (_escapeFrame >= frame)
			{
				return true;
			}

			if (_escapeFrame < frame - 1)
			{
				return false;
			}

			if (ImGui.IsKeyDown(ImGuiKey.Escape) || (M3Services.KeyState != null && M3Services.KeyState[VirtualKey.ESCAPE]))
			{
				_escapeFrame = frame;
			}

			return true;
		}
	}

	internal static void CaptureEscape()
	{
		_escapeFrame = ImGui.GetFrameCount();
	}

	public static float TextScale => _textScale * _windowScale;

	public static float MotionScale => ReducedMotion ? 0f : _motionScale;

	public static bool ReducedMotion => _motionScale <= 0f || (_pluginInterface?.UiBuilder.ShouldUseReducedMotion ?? false);

	public static WindowScaleScope PushWindowScale(float scale)
	{
		var previous = _windowScale;
		var clamped = float.IsFinite(scale) ? Math.Clamp(scale, 0.1f, 10f) : 1f;
		_windowScale = Math.Clamp(previous * clamped, 0.1f, 10f);
		return new WindowScaleScope(previous);
	}

	public static M3Scheme Scheme
	{
		get
		{
			var seed = Settings.UiAccentColor;
			if (!float.IsFinite(seed.X) || !float.IsFinite(seed.Y) || !float.IsFinite(seed.Z))
			{
				seed = DefaultSeed;
			}

			var light = Settings.UiLightTheme;
			var contrast = (int)MathF.Round(EffectiveTextContrast * ContrastSteps);
			if (seed.X != _configuredSeed.X || seed.Y != _configuredSeed.Y || seed.Z != _configuredSeed.Z || light != _configuredLight)
			{
				_configuredSeed = seed;
				_configuredLight = light;
				_contrastSchemes.Clear();
				_configuredContrast = -1;
			}

			if (contrast != _configuredContrast)
			{
				_configuredContrast = contrast;
				if (!_contrastSchemes.TryGetValue(contrast, out var scheme))
				{
					scheme = M3Scheme.FromSeed(seed, light, contrast / (float)ContrastSteps);
					_contrastSchemes[contrast] = scheme;
				}

				_scheme = scheme;
			}

			return _scheme;
		}
	}

	private const int ContrastSteps = 20;

	public const float MinTextContrast = 0f;
	public const float MaxTextContrast = 1f;

	public static float TextContrast
	{
		get
		{
			var value = Settings.UiTextContrast;
			return float.IsFinite(value) ? Math.Clamp(value, MinTextContrast, MaxTextContrast) : 0f;
		}
	}

	public static float WindowOpacity => _windowOpacity;

	public static float EffectiveTextContrast => MathF.Max(TextContrast, 1f - _windowOpacity);

	internal static float SwapWindowOpacity(float opacity)
	{
		var previous = _windowOpacity;
		_windowOpacity = float.IsFinite(opacity) ? Math.Clamp(opacity, 0.1f, 1f) : 1f;
		return previous;
	}

	public static float TextAlpha(float alpha)
	{
		if (!float.IsFinite(alpha))
		{
			return 0f;
		}

		alpha = Math.Clamp(alpha, 0f, 1f);
		return alpha < DisabledContent + 0.1f ? alpha : float.Lerp(alpha, 1f, EffectiveTextContrast);
	}

	public static Vector4 TextColor(Vector4 color)
	{
		return color with { W = TextAlpha(color.W) / _windowOpacity };
	}

	public static Vector4 TextColor(Vector4 color, float alpha)
	{
		return TextColor(color with { W = alpha });
	}

	public static uint TextU32(Vector4 color)
	{
		return ImGui.GetColorU32(TextColor(color));
	}

	public static uint TextU32(Vector4 color, float alpha)
	{
		return ImGui.GetColorU32(TextColor(color, alpha));
	}

	public static float ShapeNone => 0f;
	public static float ShapeExtraSmall => 4f * Scale;
	public static float ShapeSmall => 8f * Scale;
	public static float ShapeMedium => 12f * Scale;
	public static float ShapeLarge => 16f * Scale;
	public static float ShapeLargeIncreased => 20f * Scale;
	public static float ShapeExtraLarge => 28f * Scale;
	public static float ShapeExtraLargeIncreased => 32f * Scale;
	public static float ShapeExtraExtraLarge => 48f * Scale;
	public static float ShapeFull => 999f;

	public static float Space1 => 4f * PaddingScale;
	public static float Space2 => 8f * PaddingScale;
	public static float Space3 => 12f * PaddingScale;
	public static float Space4 => 16f * PaddingScale;
	public static float Space5 => 24f * PaddingScale;
	public static float Space6 => 32f * PaddingScale;

	public const float StateHover = 0.08f;
	public const float StateFocus = 0.10f;
	public const float StatePressed = 0.10f;
	public const float StateDragged = 0.16f;
	public const float DisabledContent = 0.38f;
	public const float DisabledContainer = 0.12f;

	public static ImFontPtr Body => M3Fonts.GetDefaultFont(TextScale);
	public static ImFontPtr Mono => M3Fonts.GetMonoFont(TextScale);
	public static ImFontPtr DisplayLarge => SizedFont(40f);
	public static ImFontPtr DisplayMedium => SizedFont(34f);
	public static ImFontPtr DisplaySmall => SizedFont(28f);
	public static ImFontPtr HeadlineLarge => SizedFont(26f);
	public static ImFontPtr HeadlineMedium => SizedFont(24f);
	public static ImFontPtr HeadlineSmall => SizedFont(22f);
	public static ImFontPtr TitleLarge => SizedFont(19f);
	public static ImFontPtr TitleMedium => SizedFont(16f);
	public static ImFontPtr TitleSmall => SizedFont(14f);
	public static ImFontPtr BodyLarge => SizedFont(16f);
	public static ImFontPtr BodyMedium => Body;
	public static ImFontPtr BodySmall => SizedFont(12f);
	public static ImFontPtr LabelLarge => SizedFont(14f);
	public static ImFontPtr LabelMedium => SizedFont(12f);
	public static ImFontPtr LabelSmall => SizedFont(11f);
	public static ImFontPtr SupportingFont => BodySmall;

	private static ImFontPtr SizedFont(float size)
	{
		return M3Fonts.GetFont(size * TextScale * ImGuiHelpers.GlobalScale);
	}

	public static ImFontPtr Font(M3TypeRole role)
	{
		return role switch
		{
			M3TypeRole.DisplayLarge => DisplayLarge,
			M3TypeRole.DisplayMedium => DisplayMedium,
			M3TypeRole.DisplaySmall => DisplaySmall,
			M3TypeRole.HeadlineLarge => HeadlineLarge,
			M3TypeRole.HeadlineMedium => HeadlineMedium,
			M3TypeRole.HeadlineSmall => HeadlineSmall,
			M3TypeRole.TitleLarge => TitleLarge,
			M3TypeRole.TitleMedium => TitleMedium,
			M3TypeRole.TitleSmall => TitleSmall,
			M3TypeRole.BodyLarge => BodyLarge,
			M3TypeRole.BodySmall => BodySmall,
			M3TypeRole.LabelLarge => LabelLarge,
			M3TypeRole.LabelMedium => LabelMedium,
			M3TypeRole.LabelSmall => LabelSmall,
			_ => Body,
		};
	}

	public static FontScope PushBody()
	{
		if (_pushedBodyDepth == 0 && MathF.Abs(TextScale - 1f) < 0.005f && !M3Fonts.HasExtraGlyphs)
		{
			return default;
		}

		ImGui.PushFont(Body);
		_pushedBodyDepth++;
		return new FontScope(true, true);
	}

	public static float FitText(float height, float padding)
	{
		return MathF.Max(height * Scale, ImGui.GetTextLineHeight() + (padding * 2f * Scale));
	}

	public static Vector4 Alpha(Vector4 color, float alpha)
	{
		return color with { W = alpha };
	}

	public static Vector4 StateLayer(Vector4 container, Vector4 content, bool hovered, bool active)
	{
		if (!hovered && !active)
		{
			return container;
		}

		var opacity = active ? StatePressed : StateHover;
		return Vector4.Lerp(container, content, opacity) with { W = container.W };
	}

	public static Vector4 ContentOn(Vector4 fill)
	{
		var scheme = Scheme;
		return ContentOn(fill, scheme.Surface);
	}

	public static Vector4 ContentOn(Vector4 fill, Vector4 background)
	{
		var scheme = Scheme;
		var solid = M3ColorMath.Over(fill, background);
		return M3ColorMath.ContrastRatio(solid, scheme.OnSurface) >= M3ColorMath.ContrastRatio(solid, scheme.Surface)
			? scheme.OnSurface
			: scheme.Surface;
	}

	public static bool MeetsContrast(Vector4 foreground, Vector4 background, bool largeOrGraphic = false)
	{
		var solidBackground = M3ColorMath.Over(background, Scheme.Surface);
		var solidForeground = M3ColorMath.Over(foreground, solidBackground);
		return M3ColorMath.ContrastRatio(solidForeground, solidBackground) >= (largeOrGraphic ? 3f : 4.5f);
	}

	public static uint U32(Vector4 color)
	{
		return ImGui.GetColorU32(color);
	}

	public static uint U32(Vector4 color, float alpha)
	{
		return ImGui.GetColorU32(color with { W = alpha });
	}

	public static Vector4 Harmonize(Vector4 color)
	{
		var scheme = Scheme;
		if (scheme.IsNeutral)
		{
			return color;
		}

		M3ColorMath.ToLch(color, out var lightness, out var chroma, out var hue);
		if (!float.IsFinite(chroma) || chroma < CorePalette.NeutralChromaThreshold)
		{
			return color;
		}

		var target = scheme.PrimaryHue;

		var difference = M3ColorMath.WrapHue(target - hue + 180f) - 180f;
		var turn = MathF.Min(MathF.Abs(difference) * 0.5f, 15f) * MathF.Sign(difference);
		return M3ColorMath.FromLch(lightness, chroma, M3ColorMath.WrapHue(hue + turn)) with { W = color.W };
	}

	public static M3ColorRoles CustomColor(Vector4 color, bool harmonize = true)
	{
		var scheme = Scheme;
		var key = (scheme.Primary, scheme.IsLight);
		if (_customColorKey != key)
		{
			_customColors.Clear();
			_customColorKey = key;
		}

		var rgb = color with { W = 1f };
		if (_customColors.TryGetValue((rgb, harmonize), out var cached))
		{
			return cached;
		}

		if (_customColors.Count >= MaxCustomColors)
		{
			_customColors.Clear();
		}

		var source = harmonize ? Harmonize(rgb) : rgb;
		M3ColorMath.ToLch(source, out _, out var chroma, out var hue);
		var palette = !float.IsFinite(chroma) || chroma < CorePalette.NeutralChromaThreshold ? new TonalPalette(0f, 0f) : new TonalPalette(hue, MathF.Max(chroma, 16f));
		var roles = scheme.IsLight
			? new M3ColorRoles(palette[40], palette[100], palette[90], palette[10])
			: new M3ColorRoles(palette[80], palette[20], palette[30], palette[90]);
		_customColors[(rgb, harmonize)] = roles;
		return roles;
	}

	public static Vector4 AccentFor(int index)
	{
		var scheme = Scheme;
		return (((index % 3) + 3) % 3) switch
		{
			0 => scheme.Primary,
			1 => scheme.Tertiary,
			_ => scheme.Secondary,
		};
	}

	public static Vector4 Severity(M3Severity severity)
	{
		var scheme = Scheme;
		return severity switch
		{
			M3Severity.Error => scheme.Error,
			M3Severity.Warning => scheme.Warning,
			M3Severity.Success => scheme.Success,
			M3Severity.Info => scheme.Info,
			_ => scheme.Primary,
		};
	}

	public static FontAwesomeIcon SeverityIcon(M3Severity severity)
	{
		return severity switch
		{
			M3Severity.Error => FontAwesomeIcon.ExclamationCircle,
			M3Severity.Warning => FontAwesomeIcon.ExclamationTriangle,
			M3Severity.Success => FontAwesomeIcon.CheckCircle,
			M3Severity.Info => FontAwesomeIcon.InfoCircle,
			_ => FontAwesomeIcon.None,
		};
	}

	public static Vector4 SeverityContainer(M3Severity severity)
	{
		var scheme = Scheme;
		return severity switch
		{
			M3Severity.Error => scheme.ErrorContainer,
			M3Severity.Warning => scheme.WarningContainer,
			M3Severity.Success => scheme.SuccessContainer,
			M3Severity.Info => scheme.InfoContainer,
			_ => scheme.PrimaryContainer,
		};
	}

	public static Vector4 OnSeverity(M3Severity severity)
	{
		var scheme = Scheme;
		return severity switch
		{
			M3Severity.Error => scheme.OnError,
			M3Severity.Warning => scheme.OnWarning,
			M3Severity.Success => scheme.OnSuccess,
			M3Severity.Info => scheme.OnInfo,
			_ => scheme.OnPrimary,
		};
	}

	public static Vector4 OnSeverityContainer(M3Severity severity)
	{
		var scheme = Scheme;
		return severity switch
		{
			M3Severity.Error => scheme.OnErrorContainer,
			M3Severity.Warning => scheme.OnWarningContainer,
			M3Severity.Success => scheme.OnSuccessContainer,
			M3Severity.Info => scheme.OnInfoContainer,
			_ => scheme.OnPrimaryContainer,
		};
	}

	public readonly struct WindowScaleScope(float previous) : IDisposable
	{
		public void Dispose()
		{
			if (previous > 0f)
			{
				_windowScale = previous;
			}
		}
	}

	public readonly struct FontScope(bool pushed, bool body = false) : IDisposable
	{
		public void Dispose()
		{
			if (pushed)
			{
				if (body && _pushedBodyDepth > 0)
				{
					_pushedBodyDepth--;
				}

				ImGui.PopFont();
			}
		}
	}
}

public readonly record struct M3ColorRoles(Vector4 Color, Vector4 OnColor, Vector4 Container, Vector4 OnContainer);

public enum M3TypeRole
{
	DisplayLarge,
	DisplayMedium,
	DisplaySmall,
	HeadlineLarge,
	HeadlineMedium,
	HeadlineSmall,
	TitleLarge,
	TitleMedium,
	TitleSmall,
	BodyLarge,
	BodyMedium,
	BodySmall,
	LabelLarge,
	LabelMedium,
	LabelSmall,
}

public static class M3Elevation
{
	public const int Level0 = 0;
	public const int Level1 = 1;
	public const int Level2 = 2;
	public const int Level3 = 3;
	public const int Level4 = 4;
	public const int Level5 = 5;
}

public enum M3Severity
{
	Neutral,
	Info,
	Success,
	Warning,
	Error,
}
