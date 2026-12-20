#if FORGECORE_EXTERNAL
using System;
using System.Reflection;
using ForgeUI;

namespace ForgeReplay;

/// <summary>
/// Bridges the replay screen to ForgeCore 1.2.1's public HudTimeline API, which no longer
/// exposes SeekOnReleaseOnly or CancelDrag. The old behaviour is rebuilt for this plugin's
/// own bar only: seeks while dragging are filtered out and committed on release (or on
/// non-drag sends such as the scroll wheel); CancelDrag resets the external control's own
/// private drag flag, cached once, falling back to a release latch if that field is absent.
/// </summary>
internal static class ExternalTimeline
{
	private static readonly FieldInfo? DraggingField = typeof(HudTimeline).GetField("_dragging", BindingFlags.Instance | BindingFlags.NonPublic) is { FieldType: var type } field && type == typeof(bool) ? field : null;

	private static bool _cancelled;

	internal static Action<uint> SeekOnlyOnRelease(HudTimeline bar, Action<uint> seek)
	{
		return delegate(uint ms)
		{
			if (HudPointer.Held)
			{
				if (HudPointer.Pressed)
				{
					_cancelled = false;
				}
				return;
			}
			if (_cancelled)
			{
				_cancelled = false;
				return;
			}
			if (!bar.Visible || !HudPointer.Shown)
			{
				return;
			}
			seek(ms);
		};
	}

	internal static void CancelDrag(HudTimeline? bar)
	{
		if (bar == null || !HudPointer.Held || !bar.Busy)
		{
			return;
		}
		if (DraggingField != null)
		{
			// The external Tick sets _dragging=false before sending the release seek, so
			// clearing it here ends the drag and suppresses that send entirely.
			DraggingField.SetValue(bar, false);
			return;
		}
		_cancelled = true;
	}
}
#endif
