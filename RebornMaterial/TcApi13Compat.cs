// porting-note(api13): Dalamud 13 nests these two types inside Window.
global using WindowSizeConstraints = Dalamud.Interface.Windowing.Window.WindowSizeConstraints;
global using TitleBarButton = Dalamud.Interface.Windowing.Window.TitleBarButton;

using Dalamud.Interface.Windowing;
using System.Runtime.CompilerServices;

namespace RebornMaterial;

// porting-note(api13): Dalamud 13 has no window blur or per-window top-most, and its pin / clickthrough state is get-only.
public static class M3Api13
{
	public static bool SupportsTopMost => false;

	extension(Window window)
	{
		public bool AllowBackgroundBlur => false;

		public bool IsTopMost
		{
			get => false;
			set { }
		}

		public void SetPinned(bool value) => InternalIsPinned(window) = value;

		public void SetClickthrough(bool value) => InternalIsClickthrough(window) = value;
	}

	[UnsafeAccessor(UnsafeAccessorKind.Field, Name = "internalIsPinned")]
	private static extern ref bool InternalIsPinned(Window window);

	[UnsafeAccessor(UnsafeAccessorKind.Field, Name = "internalIsClickthrough")]
	private static extern ref bool InternalIsClickthrough(Window window);
}
