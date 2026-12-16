using System;

namespace ForgeReplay;

public static class ReplayEvents
{
	public static event Action<RecordingInfo>? RecordingFinished;

	public static event Action<ReplayNote>? OnNote;

	internal static void Finished(RecordingInfo info)
	{
		Plugin.Logger.RaiseEach(ReplayEvents.RecordingFinished, info, "core-handler-failed", "RecordingFinished");
	}

	internal static RecordingInfo Info(ReplayEntry e)
	{
		return new RecordingInfo(e.Path, RundownNames.Name(e) ?? "", RundownNames.Code(e) ?? "", e.Outcome, e.DurationMs, e.Complete, e.Starred);
	}

	internal static void Noted(ReplayNote note)
	{
		Plugin.Logger.RaiseEach(ReplayEvents.OnNote, note, "core-handler-failed", "OnNote");
	}
}
