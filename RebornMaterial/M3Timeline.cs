using System.Runtime.InteropServices;
using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public enum M3TimelineMarker
{
	Dot,
	Diamond,
	Triangle,
	Tick,
	Icon,
}

public readonly record struct M3TimelineResult(double? Seek, int? Clicked, int? RightClicked, int? Hovered, double? HoverTime, bool Scrubbing);

public sealed class M3Timeline
{
	private static readonly double[] _steps = [0.01, 0.02, 0.05, 0.1, 0.2, 0.25, 0.5, 1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 900, 1800, 3600, 7200, 14400];

	private readonly List<LaneInfo> _lanes = [];
	private readonly List<Item> _items = [];
	private readonly List<BandInfo> _bands = [];
	private readonly List<int> _order = [];
	private readonly List<double> _rowEnds = [];
	private readonly List<float> _laneTops = [];
	private readonly List<float> _laneHeights = [];
	private readonly Comparison<int> _byStart;

	private string _id = string.Empty;
	private Vector2 _origin;
	private float _width;
	private double? _current;
	private bool _building;
	private bool _fitted;
	private DragMode _drag;
	private double _anchorTime;
	private float _lastScrubX = float.NaN;

	public M3Timeline()
	{
		_byStart = (a, b) => _items[a].Start.CompareTo(_items[b].Start);
	}

	public double ExtentStart { get; private set; }

	public double ExtentEnd { get; private set; } = 1;

	public double ViewStart { get; private set; }

	public double ViewEnd { get; private set; } = 1;

	public double MinSpan { get; set; } = 0.5;

	public bool Follow { get; set; }

	public bool ShowOverview { get; set; } = true;

	public float LabelWidth { get; set; }

	public Func<double, double, string>? Format { get; set; }

	public static float RowHeight => M3.FitText(24f, 3f);

	public static float StackedRowHeight => M3.FitText(18f, 1f);

	public void Begin(string id, double start, double end, double? current = null, float width = 0f)
	{
		if (_building)
		{
			throw new InvalidOperationException("M3Timeline.Begin called twice without M3Timeline.End.");
		}

		_building = true;
		_id = id;
		_lanes.Clear();
		_items.Clear();
		_bands.Clear();
		_current = current;

		if (!double.IsFinite(start))
		{
			start = 0;
		}

		if (!double.IsFinite(end) || end <= start)
		{
			end = start + 1;
		}

		var extentChanged = start != ExtentStart || end != ExtentEnd;
		ExtentStart = start;
		ExtentEnd = end;
		if (!_fitted)
		{
			_fitted = true;
			ViewStart = start;
			ViewEnd = end;
		}
		else if (extentChanged)
		{
			SetView(ViewStart, ViewEnd);
		}

		_origin = ImGui.GetCursorScreenPos();
		_width = width > 0f ? width : MathF.Max(64f * M3.Scale, ImGui.GetContentRegionAvail().X);
	}

	public void Lane(string label, FontAwesomeIcon icon = FontAwesomeIcon.None, Vector4? color = null, bool stack = false, string? tooltip = null)
	{
		EnsureBuilding();
		_lanes.Add(new LaneInfo(label, icon, color, stack, tooltip));
	}

	public void Range(double start, double end, Vector4 color, string? label = null, string? tooltip = null, int id = -1, bool selected = false)
	{
		EnsureLane();
		if (!double.IsFinite(start) || !double.IsFinite(end))
		{
			return;
		}

		if (end < start)
		{
			(start, end) = (end, start);
		}

		_items.Add(new Item(_lanes.Count - 1, start, end, false, color, label, tooltip, id, selected, M3TimelineMarker.Dot, FontAwesomeIcon.None));
	}

	public void Marker(double time, Vector4 color, M3TimelineMarker shape = M3TimelineMarker.Dot, string? tooltip = null, int id = -1, bool selected = false,
		FontAwesomeIcon icon = FontAwesomeIcon.None)
	{
		EnsureLane();
		if (!double.IsFinite(time))
		{
			return;
		}

		_items.Add(new Item(_lanes.Count - 1, time, time, true, color, null, tooltip, id, selected, shape, icon));
	}

	public void Band(double start, double end, Vector4 color, string? label = null)
	{
		EnsureBuilding();
		if (!double.IsFinite(start) || !double.IsFinite(end))
		{
			return;
		}

		if (end < start)
		{
			(start, end) = (end, start);
		}

		_bands.Add(new BandInfo(start, end, color, label));
	}

	public void Fit()
	{
		ViewStart = ExtentStart;
		ViewEnd = ExtentEnd;
	}

	public void Show(double start, double end)
	{
		SetView(start, end);
	}

	public void ZoomAround(double anchor, double factor)
	{
		if (!double.IsFinite(anchor) || !double.IsFinite(factor) || factor <= 0)
		{
			return;
		}

		var extent = ExtentEnd - ExtentStart;
		var minSpan = SafeMinSpan(extent);
		var span = ViewEnd - ViewStart;
		var target = Math.Clamp(span * factor, minSpan, extent);
		var fraction = span > 0 ? (anchor - ViewStart) / span : 0.5;
		var start = anchor - (fraction * target);
		SetView(start, start + target);
	}

	public static string FormatTime(double seconds, double precision)
	{
		if (!double.IsFinite(seconds))
		{
			return "-";
		}

		var decimals = precision >= 1 ? 0 : precision >= 0.1 ? 1 : precision >= 0.01 ? 2 : 3;
		var factor = Math.Pow(10, decimals);
		var value = Math.Round(Math.Abs(seconds) * factor) / factor;
		var sign = value > 0 && seconds < 0 ? "-" : string.Empty;
		var hours = (int)(value / 3600);
		var minutes = (int)((value - (hours * 3600)) / 60);
		var rest = value - (hours * 3600) - (minutes * 60);
		return decimals switch
		{
			0 => hours > 0 ? $"{sign}{hours}:{minutes:00}:{rest:00}" : $"{sign}{minutes}:{rest:00}",
			1 => hours > 0 ? $"{sign}{hours}:{minutes:00}:{rest:00.0}" : $"{sign}{minutes}:{rest:00.0}",
			2 => hours > 0 ? $"{sign}{hours}:{minutes:00}:{rest:00.00}" : $"{sign}{minutes}:{rest:00.00}",
			_ => hours > 0 ? $"{sign}{hours}:{minutes:00}:{rest:00.000}" : $"{sign}{minutes}:{rest:00.000}",
		};
	}

	public M3TimelineResult End()
	{
		EnsureBuilding();
		_building = false;

		var s = M3.Scheme;
		var scale = M3.Scale;
		var drawList = ImGui.GetWindowDrawList();
		var io = ImGui.GetIO();
		var mouse = io.MousePos;

		float axisHeight;
		float smallLine;
		using (ImRaii.PushFont(M3.LabelSmall))
		{
			smallLine = ImGui.GetTextLineHeight();
			axisHeight = smallLine + (10f * scale);
		}

		var labelWidth = MeasureLabels(scale);
		var labelGap = labelWidth > 0f ? 8f * scale : 0f;
		var plotLeft = _origin.X + labelWidth + labelGap;
		var plotRight = MathF.Max(plotLeft + (16f * scale), _origin.X + _width);
		var plotWidth = plotRight - plotLeft;
		var top = _origin.Y;
		var lanesTop = top + axisHeight;
		var lanesBottom = LayoutLanes(lanesTop, scale);
		var overviewHeight = ShowOverview ? 8f * scale : 0f;
		var overviewTop = lanesBottom + (ShowOverview ? 6f * scale : 0f);
		var totalHeight = overviewTop + overviewHeight - top;

		if (Follow && _current is { } followed && _drag == DragMode.None && (followed < ViewStart || followed > ViewEnd))
		{
			var span = ViewEnd - ViewStart;
			SetView(followed - (span * 0.1), followed + (span * 0.9));
		}

		ImGui.PushID(_id);
		ImGui.SetCursorScreenPos(new Vector2(plotLeft, top));
		_ = ImGui.InvisibleButton("##plot", new Vector2(plotWidth, MathF.Max(1f, lanesBottom - top)),
			ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight | ImGuiButtonFlags.MouseButtonMiddle);
		var hovered = ImGui.IsItemHovered();
		var active = ImGui.IsItemActive();
		var activated = ImGui.IsItemActivated();
		if (hovered)
		{
			ImGuiP.SetItemUsingMouseWheel();
		}

		var hoveredItem = hovered && _drag == DragMode.None ? HitTest(mouse, plotLeft, plotWidth, scale) : -1;
		var hoveredId = hoveredItem >= 0 && _items[hoveredItem].Id >= 0 ? _items[hoveredItem].Id : (int?)null;

		double? seek = null;
		int? clicked = null;
		int? rightClicked = null;

		if (activated)
		{
			if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
			{
				if (hoveredId is { } id)
				{
					clicked = id;
				}
				else if (ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
				{
					Fit();
				}
				else
				{
					_drag = DragMode.Scrub;
					_lastScrubX = float.NaN;
				}
			}
			else if (ImGui.IsMouseClicked(ImGuiMouseButton.Right) && hoveredId is { } id)
			{
				rightClicked = id;
			}
			else if (ImGui.IsMouseClicked(ImGuiMouseButton.Right) || ImGui.IsMouseClicked(ImGuiMouseButton.Middle))
			{
				_drag = DragMode.Pan;
				_anchorTime = TimeAt(mouse.X, plotLeft, plotWidth);
			}
		}

		if (!active && _drag is DragMode.Scrub or DragMode.Pan)
		{
			_drag = DragMode.None;
		}

		if (!ShowOverview && _drag == DragMode.Overview)
		{
			_drag = DragMode.None;
		}

		if (_drag == DragMode.Scrub && mouse.X != _lastScrubX)
		{
			_lastScrubX = mouse.X;
			seek = Math.Clamp(TimeAt(Math.Clamp(mouse.X, plotLeft, plotRight), plotLeft, plotWidth), ExtentStart, ExtentEnd);
		}
		else if (_drag == DragMode.Pan)
		{
			var span = ViewEnd - ViewStart;
			var start = _anchorTime - ((mouse.X - plotLeft) / plotWidth * span);
			SetView(start, start + span);
			ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
		}

		if (hovered)
		{
			if (io.MouseWheel != 0f)
			{
				if (io.KeyShift)
				{
					Pan(-io.MouseWheel * 0.1);
				}
				else
				{
					ZoomAround(TimeAt(mouse.X, plotLeft, plotWidth), Math.Pow(0.85, io.MouseWheel));
				}
			}

			if (io.MouseWheelH != 0f)
			{
				Pan(io.MouseWheelH * 0.1);
			}
		}

		if (ShowOverview)
		{
			OverviewInput(new Vector2(plotLeft, overviewTop), new Vector2(plotRight, overviewTop + overviewHeight), mouse);
		}

		var viewSpan = ViewEnd - ViewStart;
		var ticks = Math.Clamp((int)(plotWidth / (90f * scale)), 2, 12);
		var step = TickStep(viewSpan, ticks);

		DrawLaneBackgrounds(drawList, lanesTop, lanesBottom, s, scale);
		DrawBands(drawList, plotLeft, plotWidth, lanesTop, lanesBottom, smallLine, s, scale);
		DrawGrid(drawList, plotLeft, plotRight, plotWidth, top, lanesTop, lanesBottom, step, s, scale);
		DrawLaneLabels(drawList, labelWidth, s, scale);
		DrawItems(drawList, plotLeft, plotRight, plotWidth, lanesTop, lanesBottom, hoveredItem, s, scale);
		DrawPlayhead(drawList, plotLeft, plotWidth, lanesTop, lanesBottom, s, scale);

		double? hoverTime = null;
		if (hovered && _drag != DragMode.Pan)
		{
			var time = TimeAt(mouse.X, plotLeft, plotWidth);
			hoverTime = time;
			DrawHover(drawList, mouse.X, top, lanesTop, lanesBottom, time, step, s, scale);
		}

		if (ShowOverview)
		{
			DrawOverview(drawList, new Vector2(plotLeft, overviewTop), new Vector2(plotRight, overviewTop + overviewHeight), s, scale);
		}

		if (hoveredItem >= 0)
		{
			M3Tooltip.Show(_items[hoveredItem].Tooltip);
		}

		ImGui.PopID();
		ImGui.SetCursorScreenPos(_origin);
		ImGui.Dummy(new Vector2(MathF.Max(_width, plotRight - _origin.X), totalHeight));

		return new M3TimelineResult(seek, clicked, rightClicked, hoveredId, hoverTime, _drag == DragMode.Scrub);
	}

	private void EnsureBuilding()
	{
		if (!_building)
		{
			throw new InvalidOperationException("M3Timeline items must be added between Begin and End.");
		}
	}

	private void EnsureLane()
	{
		EnsureBuilding();
		if (_lanes.Count == 0)
		{
			_lanes.Add(new LaneInfo(string.Empty, FontAwesomeIcon.None, null, false, null));
		}
	}

	private double SafeMinSpan(double extent)
	{
		return double.IsFinite(MinSpan) && MinSpan > 0 ? Math.Min(MinSpan, extent) : Math.Min(1e-6, extent);
	}

	private void SetView(double start, double end)
	{
		var extent = ExtentEnd - ExtentStart;
		if (!double.IsFinite(start) || !double.IsFinite(end) || !double.IsFinite(extent) || extent <= 0)
		{
			ViewStart = ExtentStart;
			ViewEnd = ExtentEnd;
			return;
		}

		var span = Math.Clamp(end - start, SafeMinSpan(extent), extent);
		start = Math.Clamp(start, ExtentStart, ExtentEnd - span);
		ViewStart = start;
		ViewEnd = start + span;
	}

	private void Pan(double fraction)
	{
		var span = ViewEnd - ViewStart;
		SetView(ViewStart + (span * fraction), ViewEnd + (span * fraction));
	}

	private double TimeAt(float x, float plotLeft, float plotWidth)
	{
		return ViewStart + ((x - plotLeft) / plotWidth * (ViewEnd - ViewStart));
	}

	private float XAt(double time, float plotLeft, float plotWidth)
	{
		var span = ViewEnd - ViewStart;
		return plotLeft + (float)((time - ViewStart) / span * plotWidth);
	}

	private string Label(double time, double precision)
	{
		return Format?.Invoke(time, precision) ?? FormatTime(time, precision);
	}

	private static double TickStep(double span, int ticks)
	{
		var rough = span / Math.Max(1, ticks);
		foreach (var step in _steps)
		{
			if (step >= rough)
			{
				return step;
			}
		}

		return Math.Ceiling(rough / 3600) * 3600;
	}

	private float MeasureLabels(float scale)
	{
		if (LabelWidth > 0f)
		{
			return LabelWidth;
		}

		var widest = 0f;
		foreach (var lane in _lanes)
		{
			var width = lane.Label.Length > 0 ? ImGui.CalcTextSize(lane.Label).X : 0f;
			if (lane.Icon != FontAwesomeIcon.None)
			{
				width += M3Draw.MeasureIcon(lane.Icon).X + (6f * scale);
			}

			widest = MathF.Max(widest, width);
		}

		return widest > 0f ? MathF.Min(widest + (12f * scale), _width * 0.35f) : 0f;
	}

	private float LayoutLanes(float lanesTop, float scale)
	{
		_laneTops.Clear();
		_laneHeights.Clear();
		var items = CollectionsMarshal.AsSpan(_items);
		var y = lanesTop;
		for (var lane = 0; lane < _lanes.Count; lane++)
		{
			var rows = 1;
			if (_lanes[lane].Stack)
			{
				_order.Clear();
				for (var i = 0; i < items.Length; i++)
				{
					if (items[i].Lane == lane && !items[i].IsMarker)
					{
						_order.Add(i);
					}
				}

				_order.Sort(_byStart);
				_rowEnds.Clear();
				foreach (var index in _order)
				{
					ref var item = ref items[index];
					var row = -1;
					for (var r = 0; r < _rowEnds.Count; r++)
					{
						if (_rowEnds[r] <= item.Start)
						{
							row = r;
							break;
						}
					}

					if (row < 0)
					{
						row = _rowEnds.Count;
						_rowEnds.Add(item.End);
					}
					else
					{
						_rowEnds[row] = item.End;
					}

					item.Row = row;
				}

				rows = Math.Max(1, _rowEnds.Count);
			}

			var height = _lanes[lane].Stack ? MathF.Max(RowHeight, (rows * StackedRowHeight) + (4f * scale)) : RowHeight;
			_laneTops.Add(y);
			_laneHeights.Add(height);
			y += height;
		}

		return y;
	}

	private (Vector2 Min, Vector2 Max) ItemRect(in Item item, float plotLeft, float plotWidth, float scale)
	{
		var laneTop = _laneTops[item.Lane];
		var laneHeight = _laneHeights[item.Lane];
		if (item.IsMarker)
		{
			var x = XAt(item.Start, plotLeft, plotWidth);
			var radius = MarkerRadius(scale);
			var middle = laneTop + (laneHeight * 0.5f);
			if (item.Shape == M3TimelineMarker.Tick)
			{
				return (new Vector2(x - (3f * scale), laneTop + (2f * scale)), new Vector2(x + (3f * scale), laneTop + laneHeight - (2f * scale)));
			}

			return (new Vector2(x - radius - (2f * scale), middle - radius - (2f * scale)), new Vector2(x + radius + (2f * scale), middle + radius + (2f * scale)));
		}

		var x0 = XAt(item.Start, plotLeft, plotWidth);
		var x1 = MathF.Max(XAt(item.End, plotLeft, plotWidth), x0 + (2f * scale));
		var inset = 3f * scale;
		if (_lanes[item.Lane].Stack)
		{
			var rowTop = laneTop + (2f * scale) + (item.Row * StackedRowHeight);
			return (new Vector2(x0, rowTop + (1f * scale)), new Vector2(x1, rowTop + StackedRowHeight - (1f * scale)));
		}

		return (new Vector2(x0, laneTop + inset), new Vector2(x1, laneTop + laneHeight - inset));
	}

	private static float MarkerRadius(float scale)
	{
		return 5f * scale;
	}

	private int HitTest(Vector2 mouse, float plotLeft, float plotWidth, float scale)
	{
		var items = CollectionsMarshal.AsSpan(_items);
		var margin = (ViewEnd - ViewStart) * 0.02;
		var visStart = ViewStart - margin;
		var visEnd = ViewEnd + margin;
		var best = -1;
		for (var pass = 0; pass < 2 && best < 0; pass++)
		{
			for (var i = items.Length - 1; i >= 0; i--)
			{
				ref readonly var item = ref items[i];
				if (item.IsMarker != (pass == 0) || item.End < visStart || item.Start > visEnd)
				{
					continue;
				}

				var laneTop = _laneTops[item.Lane];
				if (mouse.Y < laneTop || mouse.Y > laneTop + _laneHeights[item.Lane])
				{
					continue;
				}

				var (min, max) = ItemRect(item, plotLeft, plotWidth, scale);
				if (mouse.X >= min.X - (1f * scale) && mouse.X <= max.X + (1f * scale) && mouse.Y >= min.Y && mouse.Y <= max.Y)
				{
					best = i;
					break;
				}
			}
		}

		return best;
	}

	private void OverviewInput(Vector2 min, Vector2 max, Vector2 mouse)
	{
		var width = max.X - min.X;
		ImGui.SetCursorScreenPos(new Vector2(min.X, min.Y - (3f * M3.Scale)));
		_ = ImGui.InvisibleButton("##overview", new Vector2(MathF.Max(1f, width), MathF.Max(1f, max.Y - min.Y + (6f * M3.Scale))));
		var extent = ExtentEnd - ExtentStart;
		double Ov(float x) => ExtentStart + ((x - min.X) / width * extent);

		if (ImGui.IsItemHovered())
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}

		if (ImGui.IsItemActivated())
		{
			var time = Ov(mouse.X);
			_drag = DragMode.Overview;
			_anchorTime = time >= ViewStart && time <= ViewEnd ? time - ViewStart : (ViewEnd - ViewStart) * 0.5;
		}

		if (_drag == DragMode.Overview)
		{
			if (!ImGui.IsItemActive())
			{
				_drag = DragMode.None;
				return;
			}

			var span = ViewEnd - ViewStart;
			var start = Ov(mouse.X) - _anchorTime;
			SetView(start, start + span);
		}
	}

	private void DrawLaneBackgrounds(ImDrawListPtr drawList, float lanesTop, float lanesBottom, M3Scheme s, float scale)
	{
		var left = _origin.X;
		var right = _origin.X + _width;
		if (lanesBottom > lanesTop)
		{
			drawList.AddRectFilled(new Vector2(left, lanesTop), new Vector2(right, lanesBottom), M3.U32(s.SurfaceContainerLow, 0.6f), M3.ShapeExtraSmall);
		}

		for (var lane = 0; lane < _lanes.Count; lane++)
		{
			var laneTop = _laneTops[lane];
			var laneBottom = laneTop + _laneHeights[lane];
			if ((lane & 1) == 1)
			{
				drawList.AddRectFilled(new Vector2(left, laneTop), new Vector2(right, laneBottom), M3.U32(s.OnSurface, 0.03f));
			}

			if (lane > 0)
			{
				drawList.AddLine(new Vector2(left, laneTop), new Vector2(right, laneTop), M3.U32(s.OutlineVariant, 0.4f), 1f * scale);
			}
		}
	}

	private void DrawBands(ImDrawListPtr drawList, float plotLeft, float plotWidth, float lanesTop, float lanesBottom, float smallLine, M3Scheme s, float scale)
	{
		if (_bands.Count == 0)
		{
			return;
		}

		var plotRight = plotLeft + plotWidth;
		var bottom = MathF.Max(lanesBottom, lanesTop + 1f);
		using var font = ImRaii.PushFont(M3.LabelSmall);
		foreach (var band in _bands)
		{
			if (band.End < ViewStart || band.Start > ViewEnd)
			{
				continue;
			}

			var x0 = MathF.Max(plotLeft, XAt(band.Start, plotLeft, plotWidth));
			var x1 = MathF.Min(plotRight, MathF.Max(XAt(band.End, plotLeft, plotWidth), x0 + 1f));
			drawList.AddRectFilled(new Vector2(x0, lanesTop), new Vector2(x1, bottom), M3.U32(band.Color, band.Color.W * 0.18f));
			drawList.AddLine(new Vector2(x0, lanesTop), new Vector2(x0, bottom), M3.U32(band.Color, band.Color.W * 0.6f), 1f * scale);
			if (!string.IsNullOrEmpty(band.Label) && x1 - x0 > 24f * scale)
			{
				var text = M3Navigation.Truncate(band.Label, x1 - x0 - (8f * scale));
				drawList.AddText(new Vector2(x0 + (4f * scale), bottom - smallLine - (2f * scale)), M3.TextU32(M3.Alpha(band.Color, 1f), 0.9f), text);
			}
		}
	}

	private void DrawGrid(ImDrawListPtr drawList, float plotLeft, float plotRight, float plotWidth, float top, float lanesTop, float lanesBottom, double step,
		M3Scheme s, float scale)
	{
		using var font = ImRaii.PushFont(M3.LabelSmall);
		var first = Math.Ceiling(ViewStart / step) * step;
		var count = 0;
		for (var tick = first; tick <= ViewEnd + (step * 0.001) && count < 64; tick += step, count++)
		{
			var x = XAt(tick, plotLeft, plotWidth);
			drawList.AddLine(new Vector2(x, lanesTop - (4f * scale)), new Vector2(x, MathF.Max(lanesBottom, lanesTop)), M3.U32(s.OutlineVariant, 0.35f), 1f * scale);
			var text = Label(tick, step);
			var size = ImGui.CalcTextSize(text);
			var left = MathF.Max(plotLeft, MathF.Min(x - (size.X * 0.5f), plotRight - size.X));
			drawList.AddText(new Vector2(left, top + (2f * scale)), M3.TextU32(s.OnSurfaceVariant), text);
		}

		drawList.AddLine(new Vector2(plotLeft, lanesTop), new Vector2(plotRight, lanesTop), M3.U32(s.OutlineVariant, 0.7f), 1f * scale);
	}

	private void DrawLaneLabels(ImDrawListPtr drawList, float labelWidth, M3Scheme s, float scale)
	{
		if (labelWidth <= 0f)
		{
			return;
		}

		for (var lane = 0; lane < _lanes.Count; lane++)
		{
			var info = _lanes[lane];
			var laneTop = _laneTops[lane];
			var laneHeight = _laneHeights[lane];
			var x = _origin.X + (6f * scale);
			var color = info.Color ?? s.OnSurfaceVariant;
			if (info.Icon != FontAwesomeIcon.None)
			{
				var iconSize = M3Draw.MeasureIcon(info.Icon);
				M3Draw.Icon(drawList, info.Icon, new Vector2(x, laneTop + ((laneHeight - iconSize.Y) * 0.5f)), color);
				x += iconSize.X + (6f * scale);
			}

			var room = _origin.X + labelWidth - x - (4f * scale);
			var text = M3Navigation.Truncate(info.Label, MathF.Max(8f * scale, room));
			var textHeight = ImGui.GetTextLineHeight();
			drawList.AddText(new Vector2(x, laneTop + ((laneHeight - textHeight) * 0.5f)), M3.TextU32(color), text);

			if (M3Draw.MouseOver(new Vector2(_origin.X, laneTop), new Vector2(_origin.X + labelWidth, laneTop + laneHeight)))
			{
				M3Tooltip.Show(info.Tooltip ?? (text != info.Label ? info.Label : null));
			}
		}
	}

	private void DrawItems(ImDrawListPtr drawList, float plotLeft, float plotRight, float plotWidth, float lanesTop, float lanesBottom, int hoveredItem, M3Scheme s,
		float scale)
	{
		if (lanesBottom <= lanesTop)
		{
			return;
		}

		drawList.PushClipRect(new Vector2(plotLeft, lanesTop), new Vector2(plotRight, lanesBottom), true);
		var items = CollectionsMarshal.AsSpan(_items);
		for (var pass = 0; pass < 2; pass++)
		{
			for (var i = 0; i < items.Length; i++)
			{
				ref readonly var item = ref items[i];
				if (item.IsMarker != (pass == 1) || item.End < ViewStart - (ViewEnd - ViewStart) * 0.02 || item.Start > ViewEnd + (ViewEnd - ViewStart) * 0.02)
				{
					continue;
				}

				var (min, max) = ItemRect(item, plotLeft, plotWidth, scale);
				var hovered = i == hoveredItem;
				if (item.IsMarker)
				{
					DrawMarker(drawList, item, min, max, hovered, s, scale);
				}
				else
				{
					DrawRange(drawList, item, min, max, hovered, s, scale);
				}
			}
		}

		drawList.PopClipRect();
	}

	private static void DrawRange(ImDrawListPtr drawList, in Item item, Vector2 min, Vector2 max, bool hovered, M3Scheme s, float scale)
	{
		var rounding = MathF.Min(M3.ShapeExtraSmall, (max.X - min.X) * 0.5f);
		drawList.AddRectFilled(min, max, M3.U32(item.Color, item.Color.W * 0.9f), rounding);
		var content = M3.ContentOn(item.Color);
		if (hovered)
		{
			drawList.AddRectFilled(min, max, M3.U32(content, M3.StateHover * 2f), rounding);
		}

		if (item.Selected)
		{
			drawList.AddRect(min - new Vector2(1f * scale), max + new Vector2(1f * scale), M3.U32(s.OnSurface), rounding + (1f * scale), ImDrawFlags.None, 2f * scale);
		}

		if (string.IsNullOrEmpty(item.Label))
		{
			return;
		}

		var room = max.X - min.X - (8f * scale);
		if (room < 16f * scale)
		{
			return;
		}

		if (ImGui.GetTextLineHeight() > max.Y - min.Y + (2f * scale))
		{
			using var font = ImRaii.PushFont(M3.LabelSmall);
			var smallText = M3Navigation.Truncate(item.Label, room);
			var smallSize = ImGui.CalcTextSize(smallText);
			drawList.AddText(new Vector2(min.X + (4f * scale), min.Y + ((max.Y - min.Y - smallSize.Y) * 0.5f)), M3.TextU32(content), smallText);
			return;
		}

		var text = M3Navigation.Truncate(item.Label, room);
		var size = ImGui.CalcTextSize(text);
		drawList.AddText(new Vector2(min.X + (4f * scale), min.Y + ((max.Y - min.Y - size.Y) * 0.5f)), M3.TextU32(content), text);
	}

	private static void DrawMarker(ImDrawListPtr drawList, in Item item, Vector2 min, Vector2 max, bool hovered, M3Scheme s, float scale)
	{
		var center = (min + max) * 0.5f;
		var radius = MarkerRadius(scale);
		var color = M3.U32(item.Color);
		if (hovered || item.Selected)
		{
			drawList.AddCircleFilled(center, radius + (5f * scale), M3.U32(item.Color, hovered ? 0.3f : 0.2f), 20);
		}

		switch (item.Shape)
		{
			case M3TimelineMarker.Diamond:
				drawList.AddQuadFilled(center + new Vector2(0f, -radius - (1f * scale)), center + new Vector2(radius + (1f * scale), 0f),
					center + new Vector2(0f, radius + (1f * scale)), center + new Vector2(-radius - (1f * scale), 0f), color);
				break;
			case M3TimelineMarker.Triangle:
				drawList.AddTriangleFilled(center + new Vector2(-radius, -radius * 0.8f), center + new Vector2(radius, -radius * 0.8f), center + new Vector2(0f, radius), color);
				break;
			case M3TimelineMarker.Tick:
				drawList.AddRectFilled(new Vector2(center.X - (1f * scale), min.Y), new Vector2(center.X + (1f * scale), max.Y), color);
				break;
			case M3TimelineMarker.Icon when item.Icon != FontAwesomeIcon.None:
				M3Draw.IconCentered(drawList, item.Icon, min, max, item.Color);
				break;
			default:
				drawList.AddCircleFilled(center, radius, color, 16);
				break;
		}

		if (item.Selected)
		{
			drawList.AddCircle(center, radius + (3f * scale), M3.U32(s.OnSurface), 20, 1.5f * scale);
		}
	}

	private void DrawPlayhead(ImDrawListPtr drawList, float plotLeft, float plotWidth, float lanesTop, float lanesBottom, M3Scheme s, float scale)
	{
		if (_current is not { } current || current < ViewStart || current > ViewEnd)
		{
			return;
		}

		var x = XAt(current, plotLeft, plotWidth);
		var color = M3.U32(s.Primary);
		drawList.AddLine(new Vector2(x, lanesTop), new Vector2(x, MathF.Max(lanesBottom, lanesTop + 1f)), color, 2f * scale);
		var head = 5f * scale;
		drawList.AddTriangleFilled(new Vector2(x - head, lanesTop - head - (1f * scale)), new Vector2(x + head, lanesTop - head - (1f * scale)), new Vector2(x, lanesTop + (1f * scale)), color);
	}

	private void DrawHover(ImDrawListPtr drawList, float x, float top, float lanesTop, float lanesBottom, double time, double step, M3Scheme s, float scale)
	{
		drawList.AddLine(new Vector2(x, lanesTop), new Vector2(x, MathF.Max(lanesBottom, lanesTop + 1f)), M3.U32(s.OnSurface, 0.35f), 1f * scale);
		using var font = ImRaii.PushFont(M3.LabelSmall);
		var text = Label(time, Math.Max(0.001, step / 10));
		var size = ImGui.CalcTextSize(text);
		var padding = new Vector2(6f, 1f) * scale;
		var left = MathF.Max(_origin.X, MathF.Min(x - (size.X * 0.5f) - padding.X, _origin.X + _width - size.X - (padding.X * 2f)));
		var min = new Vector2(left, top);
		var max = min + size + (padding * 2f);
		drawList.AddRectFilled(min, max, M3.U32(s.InverseSurface), M3.ShapeExtraSmall);
		drawList.AddText(min + padding, M3.TextU32(s.InverseOnSurface), text);
	}

	private void DrawOverview(ImDrawListPtr drawList, Vector2 min, Vector2 max, M3Scheme s, float scale)
	{
		var width = max.X - min.X;
		var extent = ExtentEnd - ExtentStart;
		float Ox(double time) => min.X + (float)((time - ExtentStart) / extent * width);
		var rounding = (max.Y - min.Y) * 0.5f;
		drawList.AddRectFilled(min, max, M3.U32(s.SurfaceContainerHighest), rounding);
		foreach (var band in _bands)
		{
			if (band.End < ExtentStart || band.Start > ExtentEnd)
			{
				continue;
			}

			var x0 = MathF.Max(min.X, Ox(band.Start));
			var x1 = MathF.Min(max.X, MathF.Max(Ox(band.End), x0 + 1f));
			if (x1 > x0)
			{
				drawList.AddRectFilled(new Vector2(x0, min.Y), new Vector2(x1, max.Y), M3.U32(band.Color, band.Color.W * 0.45f));
			}
		}

		var minHandle = 4f * scale;
		var v0 = MathF.Max(min.X, MathF.Min(Ox(ViewStart), max.X - minHandle));
		var v1 = MathF.Min(max.X, MathF.Max(Ox(ViewEnd), v0 + minHandle));
		var focused = _drag == DragMode.Overview;
		drawList.AddRectFilled(new Vector2(v0, min.Y), new Vector2(v1, max.Y), M3.U32(s.Primary, focused ? 0.55f : 0.35f), rounding);
		drawList.AddRect(new Vector2(v0, min.Y), new Vector2(v1, max.Y), M3.U32(s.Primary, 0.9f), rounding, ImDrawFlags.None, 1f * scale);

		if (_current is { } current)
		{
			var x = Ox(Math.Clamp(current, ExtentStart, ExtentEnd));
			drawList.AddRectFilled(new Vector2(x - (1f * scale), min.Y - (2f * scale)), new Vector2(x + (1f * scale), max.Y + (2f * scale)), M3.U32(s.Primary));
		}
	}

	private enum DragMode
	{
		None,
		Scrub,
		Pan,
		Overview,
	}

	private readonly record struct LaneInfo(string Label, FontAwesomeIcon Icon, Vector4? Color, bool Stack, string? Tooltip);

	private readonly record struct BandInfo(double Start, double End, Vector4 Color, string? Label);

	private struct Item(int lane, double start, double end, bool isMarker, Vector4 color, string? label, string? tooltip, int id, bool selected,
		M3TimelineMarker shape, FontAwesomeIcon icon)
	{
		public readonly int Lane = lane;
		public readonly double Start = start;
		public readonly double End = end;
		public readonly bool IsMarker = isMarker;
		public readonly Vector4 Color = color;
		public readonly string? Label = label;
		public readonly string? Tooltip = tooltip;
		public readonly int Id = id;
		public readonly bool Selected = selected;
		public readonly M3TimelineMarker Shape = shape;
		public readonly FontAwesomeIcon Icon = icon;
		public int Row;
	}
}
