using System;
using HawReplayFoundation;
using UnityEngine;

namespace ForgeReplay;

internal static class Rec
{
	private static readonly PayloadWriter Writer = new PayloadWriter();

	internal static readonly KeyframeStates States = new KeyframeStates();

	internal static bool On
	{
		get
		{
			BlockPipeline pipeline = PlayerRecorder.Pipeline;
			if (pipeline != null)
			{
				return !pipeline.Failed;
			}
			return false;
		}
	}

	internal static ReadOnlySpan<byte> Built => Writer.Span;

	internal static int HookFailures { get; private set; }

	internal static PayloadWriter Begin()
	{
		return Writer.Reset();
	}

	internal static ulong Key(UnityEngine.Object thing)
	{
		return Key(thing.GetInstanceID());
	}

	internal static ulong Key(int id)
	{
		return Compact.ZigZag(id);
	}

	internal static void Emit(ushort kind)
	{
		PlayerRecorder.Pipeline?.Event(PlayerRecorder.Now, kind, Writer.Span);
		PlayerRecorder.Count(kind, Writer.Span);
		BodyRecorder.Note(kind, Writer.Span);
	}

	internal static void EmitState(ushort kind, ulong key, int track = 0, byte anchor = 0)
	{
		if (!States.Holds(kind, key, Writer.Span, track, anchor))
		{
			Emit(kind);
			States.Set(kind, key, Writer.Span, track, anchor);
		}
	}

	internal static void Reset()
	{
		States.Clear();
		Hooks.ResetRecordingState();
		HookFailures = 0;
	}

	internal static void Fail(string hook, Exception error)
	{
		HookFailures++;
		Plugin.Logger.ErrorOnce("The " + hook + " recording hook failed: " + error);
	}
}
