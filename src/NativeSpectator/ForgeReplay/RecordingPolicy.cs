using System;
using System.IO;

namespace ForgeReplay;

internal readonly record struct RecordingValues(bool Enabled, string Folder, int LimitMb);

internal static class RecordingPolicy
{
	internal const string NoRecordingSwitch = "--forge-replay-no-recording";

	internal const string Section = "录像";

	internal const string EnabledKey = "启用录像";

	internal const string FolderKey = "录像文件夹";

	internal const string LimitKey = "磁盘上限（MB）";

	internal static bool HasNoRecordingSwitch(string[]? args)
	{
		return args != null && Array.IndexOf(args, NoRecordingSwitch) >= 0;
	}

	// Two tiers: an existing HawCore global configuration wins over the mod's own config;
	// without HawCore the mod config is used unchanged.
	internal static RecordingValues Resolve(RecordingValues legacy, RecordingValues global, bool globalAvailable)
	{
		return globalAvailable ? global : legacy;
	}

	// The command line switch is a per-process gate on top of the configured switch; it never
	// edits either configuration file.
	internal static bool AllowsRecording(bool enabled, bool sessionDisabled)
	{
		return enabled && !sessionDisabled;
	}

	// HawCore master switch (HawModule.Active): with HawCore present and the module inactive,
	// recording and key mirroring stop without touching either configuration file; without
	// HawCore (hawCorePresent false) the unchanged fallback stays open.
	internal static bool MasterAllows(bool hawCorePresent, bool moduleActive)
	{
		return !hawCorePresent || moduleActive;
	}

	// Effective condition for starting a recording: the configured switch, the per-process
	// switch and the live HawCore master switch must all allow it.
	internal static bool CanStart(bool enabled, bool sessionDisabled, bool hawCorePresent, bool moduleActive)
	{
		return AllowsRecording(enabled, sessionDisabled) && MasterAllows(hawCorePresent, moduleActive);
	}

	// Key mirroring runs only while the command line allows it and the HawCore master switch is on.
	internal static bool AllowsMirror(bool sessionDisabled, bool hawCorePresent, bool moduleActive)
	{
		return !sessionDisabled && MasterAllows(hawCorePresent, moduleActive);
	}

	// Reflection SetMode result contract shared by the integrated and the external ForgeCore:
	//   * bool return: true means accepted, false means refused; the read-back mode must still match.
	//   * void return (official ForgeCore 1.2.0 / 1.2.1 SetMode): no return value to trust, so the
	//     real mode is read back after the call and must equal the requested mode.
	//   * any other return type: refused conservatively.
	internal static bool ConfirmsModeApplication(Type? returnType, object? result, string? actualMode, string? requestedMode)
	{
		if (returnType == null || string.IsNullOrEmpty(actualMode) || string.IsNullOrEmpty(requestedMode))
		{
			return false;
		}
		if (returnType == typeof(void))
		{
			return string.Equals(actualMode, requestedMode, StringComparison.Ordinal);
		}
		if (returnType == typeof(bool))
		{
			return result is bool accepted && accepted
				&& string.Equals(actualMode, requestedMode, StringComparison.Ordinal);
		}
		return false;
	}

	// Binding the HawCore global entries creates or saves NativeSpectator.cfg on first use, so
	// the per-process no-recording switch skips that binding entirely: the command line never
	// persists anything to disk.
	internal static bool ShouldBindGlobal(bool sessionDisabled)
	{
		return !sessionDisabled;
	}

	internal static RecordingValues Startup(bool sessionDisabled, RecordingValues legacy, Func<RecordingValues?> bindGlobal)
	{
		if (!ShouldBindGlobal(sessionDisabled) || bindGlobal == null)
		{
			return legacy;
		}
		RecordingValues? global = bindGlobal();
		return Resolve(legacy, global.GetValueOrDefault(), global.HasValue);
	}
}

// Hot reload action for one recording session after HawCore values or the master switch change.
internal enum RecordingAction
{
	Keep,
	Start,
	Stop,
	Restart
}

internal static class RecordingPolicyHot
{
	internal static RecordingAction Decide(bool recording, bool allowed, string activeFolder, string wantedFolder)
	{
		if (!allowed)
		{
			return recording ? RecordingAction.Stop : RecordingAction.Keep;
		}
		if (!recording) return RecordingAction.Start;
		if (string.Equals(activeFolder, wantedFolder, StringComparison.OrdinalIgnoreCase)) return RecordingAction.Keep;
		return SameFolder(activeFolder, wantedFolder) ? RecordingAction.Keep : RecordingAction.Restart;
	}

	internal static bool SameFolder(string left, string right)
	{
		if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
		{
			return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
		}
		try
		{
			string a = Path.TrimEndingDirectorySeparator(Path.GetFullPath(left.Trim()));
			string b = Path.TrimEndingDirectorySeparator(Path.GetFullPath(right.Trim()));
			return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
		}
	}

	internal static bool ShouldStartRecording(bool allowed, bool levelActive, bool headerReady, bool headerPending, bool replayPending, bool sessionDisabled)
	{
		return allowed && levelActive && headerReady && !headerPending && !replayPending && !sessionDisabled;
	}

	internal static bool ShouldCaptureHeader(bool sessionDisabled)
	{
		return !sessionDisabled;
	}

	internal static string ResolveSegmentFile(string stem, string folder, string candidate, bool exists)
	{
		if (!exists)
		{
			return candidate;
		}
		int suffix = 2;
		string next;
		do
		{
			next = Path.Combine(folder, stem + "-" + suffix++ + ".frpl");
		}
		while (File.Exists(next));
		return next;
	}
}
