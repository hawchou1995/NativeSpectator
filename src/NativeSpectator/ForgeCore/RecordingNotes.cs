using System;

namespace ForgeCore;

internal static class RecordingNotes
{
	private static readonly Observers<Action<RecordingNote>> All = new Observers<Action<RecordingNote>>();

	internal static IDisposable Add(Action<RecordingNote> listener)
	{
		return All.Add(listener);
	}

	internal static void Send(in RecordingNote note, Action<Exception> failed)
	{
		Action<RecordingNote>[] items = All.Items;
		for (int i = 0; i < items.Length; i++)
		{
			try
			{
				items[i](note);
			}
			catch (Exception obj)
			{
				failed(obj);
			}
		}
	}
}
