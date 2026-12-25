namespace RebornMaterial;

public sealed class M3Page(
	string id,
	string label,
	FontAwesomeIcon icon,
	string section,
	string? description,
	Action draw,
	bool scrolls = true,
	Func<bool>? visible = null,
	Func<string?>? badge = null,
	bool tool = false,
	string? tooltip = null,
	bool inNavigation = true,
	bool separatorAfter = false)
{
	private readonly Func<bool>? _visible = visible;
	private readonly Func<string?>? _badge = badge;

	public string Id { get; } = id;

	public bool InNavigation { get; } = inNavigation;

	public bool SeparatorAfter { get; } = separatorAfter;

	public string Label => M3Localization.T(label);

	public FontAwesomeIcon Icon { get; } = icon;

	public string Section => M3Localization.T(section);

	public string? Description => M3Localization.TOrNull(description);

	public Action Draw { get; } = draw;

	public bool Scrolls { get; } = scrolls;

	public bool Tool { get; } = tool;

	public string? Tooltip => M3Localization.TOrNull(tooltip);

	public bool IsVisible => _visible?.Invoke() ?? true;

	public string? Badge => _badge?.Invoke();
}
