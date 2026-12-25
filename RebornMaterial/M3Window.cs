using Dalamud.Interface.Windowing;

namespace RebornMaterial;

public abstract class M3Window(string name, ImGuiWindowFlags flags = ImGuiWindowFlags.None, bool forceMainWindow = false) : Window(name, flags, forceMainWindow)
{
	private M3Style.Scope _theme;
	private bool _closeHotkeyHeld;
	private bool _closeHotkeyWanted;
	private bool _pushedOpacity;
	private float _previousTextOpacity = 1f;
	private protected float? _windowOpacity;

	public static M3Density DefaultDensity { get; set; } = M3Density.Compact;

	protected virtual M3Density Density => DefaultDensity;

	public bool BlocksGameInput { get; set; } = true;

	public float? WindowOpacity
	{
		get => _windowOpacity;
		set => _windowOpacity = value;
	}

	public sealed override void PreDraw()
	{
		HoldCloseHotkey(M3.EscapeCaptured);
		var hasOpacity = WindowOpacity is { } raw && float.IsFinite(raw);
		var opacity = hasOpacity ? Math.Clamp(WindowOpacity!.Value, 0.1f, 1f) : 1f;
		_previousTextOpacity = M3.SwapWindowOpacity(opacity);
		try
		{
			_theme = M3.IsInitialized ? M3Style.Push(Density) : default;
			if (hasOpacity)
			{
				ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * opacity);
				_pushedOpacity = true;
			}

			PreDrawThemed();
		}
		catch
		{
			PopOpacity();
			_theme.Dispose();
			_theme = default;
			throw;
		}
	}

	private void HoldCloseHotkey(bool hold)
	{
		if (hold == _closeHotkeyHeld)
		{
			return;
		}

		if (hold)
		{
			_closeHotkeyWanted = RespectCloseHotkey;
			RespectCloseHotkey = false;
		}
		else
		{
			RespectCloseHotkey = _closeHotkeyWanted;
		}

		_closeHotkeyHeld = hold;
	}

	public sealed override void PostDraw()
	{
		try
		{
			PostDrawThemed();
		}
		finally
		{
			PopOpacity();
			_theme.Dispose();
			_theme = default;
		}
	}

	private void PopOpacity()
	{
		if (_pushedOpacity)
		{
			ImGui.PopStyleVar();
			_pushedOpacity = false;
		}

		_ = M3.SwapWindowOpacity(_previousTextOpacity);
		_previousTextOpacity = 1f;
	}

	public override void OnClose()
	{
		HoldCloseHotkey(false);
		base.OnClose();
	}

	protected virtual void PreDrawThemed()
	{
	}

	protected virtual void PostDrawThemed()
	{
	}

	protected void ReportFocus()
	{
		M3Gamepad.ReportFocus(BlocksGameInput);
	}
}
