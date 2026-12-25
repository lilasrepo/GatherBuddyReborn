namespace RebornMaterial;

public interface IM3Settings
{
	Vector4 UiAccentColor { get; set; }

	float UiTextScale { get; set; }

	float UiElementScale { get; set; }

	float UiTextContrast
	{
		get => 0f;
		set { }
	}

	float UiPaddingScale
	{
		get => 1f;
		set { }
	}

	float UiMotionScale
	{
		get => 1f;
		set { }
	}

	bool UiIconSidebar
	{
		get => false;
		set { }
	}

	bool UiDescriptionTooltips => false;

	bool UiCompactLayout
	{
		get => false;
		set { }
	}

	bool UiInlineDescriptions
	{
		get => !UiDescriptionTooltips;
		set { }
	}

	bool UiLightTheme
	{
		get => false;
		set { }
	}
}

public sealed class M3Settings : IM3Settings
{
	public Vector4 UiAccentColor { get; set; } = M3.DefaultSeed;

	public float UiTextScale { get; set; } = 1f;

	public float UiElementScale { get; set; } = 1f;

	public float UiTextContrast { get; set; }

	public float UiPaddingScale { get; set; } = 1f;

	public float UiMotionScale { get; set; } = 1f;

	public bool UiIconSidebar { get; set; }

	public bool UiDescriptionTooltips { get; set; }

	public bool UiCompactLayout { get; set; }

	public bool UiInlineDescriptions
	{
		get => !UiDescriptionTooltips;
		set => UiDescriptionTooltips = !value;
	}

	public bool UiLightTheme { get; set; }
}
