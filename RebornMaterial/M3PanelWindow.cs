using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace RebornMaterial;

public abstract class M3PanelWindow(string name, string title, Vector2 initialSize, WindowSizeConstraints? constraints = null)
	: M3FoldWindow(name, title, initialSize, constraints)
{
	private string _loggedError = string.Empty;
	private Vector2 _outerWindowSize = Vector2.Zero;
	private float _chromeWidth;
	private float _chromeHeight;
	private Vector2 _desiredAutoSize = Vector2.Zero;
	private bool _hasDesiredAutoSize;
	private float _reportedContentWidth;

	protected virtual string Title => BrandLabel;

	protected virtual (string Text, Vector4? Color) Status => (string.Empty, null);

	protected virtual bool BodyScrolls => true;

	protected virtual bool AutoSizeToContent => false;

	protected override bool PreventResize => AutoSizeToContent;

	protected void SetAutoSizeContentWidth(float contentWidth)
	{
		_reportedContentWidth = MathF.Max(_reportedContentWidth, contentWidth);
	}

	protected abstract void DrawContents();

	protected override void DrawAlways()
	{
		base.DrawAlways();
		if (IsMinimized || IsFoldActive)
		{
			return;
		}

		_outerWindowSize = ImGui.GetWindowSize();
		if (AutoSizeToContent
		 && _hasDesiredAutoSize
		 && (MathF.Abs(_outerWindowSize.X - _desiredAutoSize.X) > 1f
		  || MathF.Abs(_outerWindowSize.Y - _desiredAutoSize.Y) > 1f))
		{
			ImGui.SetWindowSize(_desiredAutoSize, ImGuiCond.Always);
		}
	}

	protected override void DrawOpen()
	{
		var (status, statusColor) = Status;
		DrawHeader(Title, status, statusColor);

		var origin = ImGui.GetCursorScreenPos();
		var available = ImGui.GetContentRegionAvail();
		using (var body = ImRaii.Child("##panel_body", -Vector2.One, false,
			(BodyScrolls ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse) | ClickthroughFlags))
		{
			if (body)
			{
				var bodySize = ImGui.GetWindowSize();
				if (_outerWindowSize.Y >= bodySize.Y && _outerWindowSize.Y > 0f)
				{
					_chromeWidth = MathF.Max(0f, _outerWindowSize.X - bodySize.X);
					_chromeHeight = MathF.Max(0f, _outerWindowSize.Y - bodySize.Y);
				}

				_reportedContentWidth = 0f;
				var cardDepth = M3Card.Depth;
				try
				{
					DrawContents();
					if (AutoSizeToContent && !IsMinimized && !IsFoldActive)
					{
						var minSize = DefaultConstraints is { } dcMin
							? dcMin.MinimumSize * ImGuiHelpers.GlobalScale
							: new Vector2(180f, 100f) * M3.Scale;
						var maxConstraint = DefaultConstraints is { } dcMax
							? dcMax.MaximumSize * ImGuiHelpers.GlobalScale
							: new Vector2(1200f, 1200f) * M3.Scale;
						var viewport = ImGui.GetWindowViewport();
						if (viewport.IsNull)
						{
							viewport = ImGui.GetMainViewport();
						}

						var viewportMax = viewport.WorkSize * 0.9f;
						var maxW = MathF.Max(minSize.X, MathF.Min(maxConstraint.X, viewportMax.X));
						var maxH = MathF.Max(minSize.Y, MathF.Min(maxConstraint.Y, viewportMax.Y));
						var pad = ImGui.GetStyle().WindowPadding;
						var chromeW = _chromeWidth > 0f ? _chromeWidth : 16f * M3.Scale;
						var chromeH = _chromeHeight > 0f ? _chromeHeight : 56f * M3.Scale;
						var desiredW = _reportedContentWidth > 0f
							? Math.Clamp(MathF.Ceiling(_reportedContentWidth + chromeW + (pad.X * 2f) + (4f * M3.Scale)), minSize.X, maxW)
							: _outerWindowSize.X;
						var desiredH = Math.Clamp(MathF.Ceiling(ImGui.GetCursorPosY() + (pad.Y * 2f) + chromeH + (8f * M3.Scale)), minSize.Y, maxH);
						_desiredAutoSize = new Vector2(desiredW, desiredH);
						_hasDesiredAutoSize = true;
					}
				}
				catch (Exception ex)
				{
					M3Card.RestoreDepth(cardDepth);
					var error = $"{Title}: {ex.Message}";
					if (error != _loggedError)
					{
						_loggedError = error;
						M3Services.Log?.Error(ex, $"[RebornMaterial] Exception while drawing {Title}");
					}

					M3Widgets.Banner("##panel_error", $"Something went wrong while drawing this window: {ex.Message}", M3Severity.Error, FontAwesomeIcon.Bug);
				}
			}
		}

		DrawSnackbar(origin, origin + available);
	}

	private void DrawHeader(string title, string status, Vector4? statusColor)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var width = MathF.Max(1f, ImGui.GetContentRegionAvail().X);
		var logoSize = 32f * scale;
		var gap = M3.Space2;
		var lineGap = 2f * M3.PaddingScale;

		var shown = M3Widgets.WindowActionsThatFit(TotalWindowActionCount, Brand, width - logoSize - gap - (80f * scale), MinimumActions, ShowCloseButton, IsPinned, IsClickthrough, ShowWindowOptionsMenu);
		var pill = M3Widgets.WindowActionsSize(shown, Brand, 0f, ShowCloseButton, IsPinned, IsClickthrough, ShowWindowOptionsMenu);

		var statusHeight = status.Length > 0 ? ImGui.GetTextLineHeight() : 0f;
		var textWidth = MathF.Max(0f, width - logoSize - gap - pill.X - gap);
		var titleFont = M3.TitleMedium;
		float titleHeight;
		float titleFontSize;
		string clippedTitle;
		using (ImRaii.PushFont(titleFont))
		{
			titleHeight = ImGui.CalcTextSize(title).Y;
			titleFontSize = ImGui.GetFontSize();
			clippedTitle = M3Navigation.Truncate(title, textWidth);
		}

		var textHeight = titleHeight + (statusHeight > 0f ? lineGap + statusHeight : 0f);
		var height = MathF.Max(pill.Y, MathF.Max(logoSize, textHeight));

		var origin = ImGui.GetCursorScreenPos();
		var drawList = ImGui.GetWindowDrawList();
		var logoMin = new Vector2(origin.X, origin.Y + ((height - logoSize) * 0.5f));
		M3Brand.DrawLogo(drawList, logoMin, logoSize);

		var textX = logoMin.X + logoSize + gap;
		var textY = origin.Y + ((height - textHeight) * 0.5f);
		drawList.AddText(titleFont, titleFontSize, new Vector2(textX, textY), M3.TextU32(s.OnSurface), clippedTitle);

		if (clippedTitle != title && M3Draw.MouseOver(new Vector2(textX, textY), new Vector2(textX + textWidth, textY + titleHeight)))
		{
			M3Tooltip.Show(title);
		}

		if (statusHeight > 0f)
		{
			var statusY = textY + titleHeight + lineGap;
			var clipped = M3Navigation.Truncate(status, textWidth);
			drawList.AddText(new Vector2(textX, statusY), M3.TextU32(statusColor ?? s.OnSurfaceVariant), clipped);
			if (clipped != status && M3Draw.MouseOver(new Vector2(textX, statusY), new Vector2(textX + textWidth, statusY + statusHeight)))
			{
				M3Tooltip.Show(status);
			}
		}

		SetActionBar(shown, (height - pill.Y) * 0.5f);
		HandleHeaderInteraction(origin, origin + new Vector2(width, height));
		ImGui.Dummy(new Vector2(width, height));

		var lineY = ImGui.GetCursorScreenPos().Y + M3.Space1;
		drawList.AddLine(new Vector2(origin.X, lineY), new Vector2(origin.X + width, lineY), M3.U32(s.OutlineVariant, 0.5f), 1f * scale);
		ImGui.Dummy(new Vector2(width, M3.Space2 + (1f * scale)));
	}
}
