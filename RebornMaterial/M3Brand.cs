using System.Reflection;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;

namespace RebornMaterial;

public static class M3Brand
{
	private static Assembly? _logoAssembly;
	private static string? _logoResource;
	private static ISharedImmediateTexture? _logoTexture;
	private static int _logoFrame = -1;
	private static IDalamudTextureWrap? _logo;
	private static Func<IDalamudTextureWrap?>? _logoProvider;

	public static string Name { get; set; } = string.Empty;

	public static string Version { get; set; } = string.Empty;

	public static FontAwesomeIcon FallbackIcon { get; set; } = FontAwesomeIcon.Fire;

	public static float? LogoCornerFraction { get; set; }

	public static Func<IDalamudTextureWrap?>? LogoProvider
	{
		get => _logoProvider;
		set
		{
			_logoProvider = value;
			_logoFrame = -1;
		}
	}

	public static void SetLogoResource(Assembly assembly, string resourceName)
	{
		_logoAssembly = assembly;
		_logoResource = resourceName;
		_logoTexture = null;
		_logoFrame = -1;
	}

	public static IDalamudTextureWrap? Logo
	{
		get
		{
			var frame = ImGui.GetFrameCount();
			if (frame == _logoFrame)
			{
				return _logo;
			}

			_logoFrame = frame;
			try
			{
				if (_logoProvider != null)
				{
					_logo = _logoProvider();
				}
				else if (_logoAssembly != null && _logoResource != null && M3Services.TextureProvider != null)
				{
					_logoTexture ??= M3Services.TextureProvider.GetFromManifestResource(_logoAssembly, _logoResource);
					_logo = _logoTexture.TryGetWrap(out var logo, out _) ? logo : null;
				}
				else
				{
					_logo = null;
				}
			}
			catch
			{
				_logo = null;
			}

			return _logo;
		}
	}

	public static M3WindowBrand For(string label)
	{
		return new M3WindowBrand(Logo, label, FallbackIcon);
	}

	public static float LogoRounding(float size)
	{
		return LogoCornerFraction is { } fraction ? MathF.Max(1f, size * fraction) : M3.ShapeSmall;
	}

	public static void DrawLogo(ImDrawListPtr drawList, Vector2 min, float size)
	{
		var max = min + new Vector2(size);
		var rounding = LogoRounding(size);
		if (M3ActionIcon.Image(drawList, Logo, min, max, rounding))
		{
			return;
		}

		var s = M3.Scheme;
		drawList.AddRectFilled(min, max, M3.U32(s.PrimaryContainer), rounding);
		drawList.AddRect(min, max, M3.U32(s.OutlineVariant, 0.8f), rounding, ImDrawFlags.None, MathF.Max(1f, size * 0.02f));
		M3Draw.IconCentered(drawList, FallbackIcon, min, max, s.OnPrimaryContainer);
	}

	internal static void Reset()
	{
		_logoAssembly = null;
		_logoResource = null;
		_logoTexture = null;
		_logo = null;
		_logoFrame = -1;
		Name = string.Empty;
		Version = string.Empty;
		FallbackIcon = FontAwesomeIcon.Fire;
		LogoCornerFraction = null;
		_logoProvider = null;
	}
}
