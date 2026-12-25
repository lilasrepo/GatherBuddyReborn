using Dalamud.Utility;

namespace RebornMaterial;

public static class M3Support
{
	public const string DiscordInvite = "https://discord.gg/p54TZMPnC9";

	public const string DiscordActionId = "m3_discord";

	public const string KofiUrl = "https://ko-fi.com/ltscombatreborn";

	public const string KofiActionId = "m3_kofi";

	public const string KofiLabel = "Support the developer on Ko-fi";

	public static readonly Vector4 KofiColor = M3ColorMath.FromRgb(0xFF5B5E);

	public static M3WindowAction DiscordAction { get; } = new(DiscordActionId, FontAwesomeIcon.Comments, "Join the Discord");

	public static M3WindowAction KofiAction { get; } = new(KofiActionId, FontAwesomeIcon.MugHot, KofiLabel);

	public static void OpenDiscord()
	{
		Util.OpenLink(DiscordInvite);
	}

	public static void OpenKofi()
	{
		Util.OpenLink(KofiUrl);
	}

	public static bool HandleWindowAction(in M3WindowAction action)
	{
		switch (action.Id)
		{
			case DiscordActionId:
				OpenDiscord();
				return true;
			case KofiActionId:
				OpenKofi();
				return true;
			default:
				return false;
		}
	}

	public static bool DiscordButton(string id = "##m3_discord_button", float? width = null)
	{
		if (!M3Widgets.Button(id, "Discord", M3ButtonStyle.Outlined, FontAwesomeIcon.Comments, width, tooltip: "Join the Discord"))
		{
			return false;
		}

		OpenDiscord();
		return true;
	}

	public static float KofiButtonWidth => M3Widgets.ButtonWidth(FontAwesomeIcon.MugHot, KofiLabel);

	public static bool KofiButton(string id = "##m3_kofi_button", float? width = null)
	{
		if (!M3Widgets.Button(id, KofiLabel, M3ButtonStyle.Filled, FontAwesomeIcon.MugHot, width, accent: KofiColor))
		{
			return false;
		}

		OpenKofi();
		return true;
	}
}
