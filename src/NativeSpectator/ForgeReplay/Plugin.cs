using System;
using System.IO;
using System.Security;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using ForgeAudio;
using ForgeCore;
using ForgeUI;
using GTFO.API;

namespace ForgeReplay;

#if FORGECORE_EXTERNAL
[BepInPlugin("NAinfini.ForgeReplay", "NativeSpectator 0.4.2 (Forge Replay, external ForgeCore 1.2.1)", "1.1.0")]
[BepInDependency("NAinfini.ForgeCore", ">=1.2.1")]
#else
[BepInPlugin("NAinfini.ForgeReplay", "NativeSpectator 0.4.2 (Forge Replay)", "1.1.0")]
[BepInDependency("NAinfini.ForgeCore", ">=1.2.0")]
#endif
[BepInDependency("dev.gtfomodding.gtfo-api", ">=0.6.1")]
[BepInDependency(ForgeCoreCompatBridge.HawCoreGuid, BepInDependency.DependencyFlags.SoftDependency)]
internal sealed class Plugin : BasePlugin
{
	internal const string Id = "NAinfini.ForgeReplay";

	internal const string Version = "1.1.0";

	internal static ConfigEntry<bool> RecordingEnabled = null;

	private static bool _sessionRecordingOff;

	internal static ConfigEntry<int> DiskLimitMb = null;

	internal static string ReplayFolder = "";

	internal static string? UnusableFolder;

	internal static ModLog Logger { get; private set; } = null;

	internal static ForgeCoreCompatBridge Compat { get; private set; } = null;

	internal static Action<string> Notice { get; private set; } = delegate
	{
	};

	internal static bool RecordingAllowed
	{
		get
		{
			if (!_sessionRecordingOff)
			{
				return RecordingEnabled.Value;
			}
			return false;
		}
	}

	public override void Load()
	{
		Logger = ForgeCore.Log.For("NAinfini.ForgeReplay");
		Compat = ForgeCoreCompatBridge.Attach(ForgeCoreCompatBridge.DiscoverHawCore, true, message => base.Log.LogInfo(message));
		ManualLogSource own = base.Log;
		Notice = delegate(string message)
		{
			if (ForgeCore.Log.Developer)
			{
				own.LogInfo(message);
			}
		};
		ReplayLibrary.ConversionFailed = Logger.ErrorOnce;
		string value = base.Config.Bind("Recording", "Folder", "", "Where recordings are kept, as a full path. Empty: the replay folder beside the game, which every mod manager profile shares. A folder that does not exist is created; one that cannot be created or written is not used, the replay folder beside the game is, and the replays list says so. Changing it does not move the recordings already in the old place: move them yourself. Takes effect when the game starts.").Value;
		_sessionRecordingOff = Array.IndexOf(Environment.GetCommandLineArgs(), "--forge-replay-no-recording") >= 0;
		ReplayFolder = ChooseFolder(value, Path.Combine(Paths.GameRootPath, "replay"), !_sessionRecordingOff);
		RecordingEnabled = base.Config.Bind("Recording", "Enabled", defaultValue: true, "Record every level into the replay folder (Recording.Folder).");
		if (_sessionRecordingOff)
		{
			base.Log.LogWarning("ForgeReplay recording suppressed for this process (pid " + Environment.ProcessId + ") by --forge-replay-no-recording");
		}
		if (RecordingAllowed)
		{
			Session.PrepareContent();
			IL2CPPChainloader.Instance.Finished += Session.PreparePlugins;
		}
		DiskLimitMb = base.Config.Bind("Recording", "DiskLimitMB", 200, "The most the replay folder may take, in MB (0: no limit). Past it the oldest recordings that are not starred are deleted, as are those beyond the newest 20; starred ones are never deleted.");
		LevelAPI.OnBuildDone += Session.BuildDone;
		LevelAPI.OnLevelCleanup += Session.LevelCleanup;
		Frame.OnQuit("NAinfini.ForgeReplay", Session.LevelCleanup);
		LevelAPI.OnLevelCleanup += Replayer.Stop;
		LevelAPI.OnEnterLevel += Replayer.Entered;
		EventAPI.OnGameStateChanged += Session.StateChanged;
		Hooks.Install();
		FirstPerson.Install();
		HostSync.Install();
		UIKitMod ui = UIKit.Mod("NAinfini.ForgeReplay");
		ReplayList.Load(ui);
		ReplayScreen.Load(ui);
		HudPointer.ButtonSound = delegate(HudPointer.ButtonSoundKind kind)
		{
			string text = kind switch
			{
				HudPointer.ButtonSoundKind.Hover => "GAME_MENU_HOVER",
				HudPointer.ButtonSoundKind.Click => "GAME_MENU_CONFIRM",
				_ => null,
			};
			if (text != null && AudioKit.TryGameEventId(text, out var id))
			{
				AudioKit.PlayGameEvent(id);
			}
		};
		Frame.OnUpdate("NAinfini.ForgeReplay", PlayerRecorder.Tick);
		Frame.OnUpdate("NAinfini.ForgeReplay", HostSync.Tick);
		Frame.OnUpdate("NAinfini.ForgeReplay", Session.HeaderTick);
		Frame.OnUpdate("NAinfini.ForgeReplay", Session.WatchReplayLoad);
		Frame.OnUpdate("NAinfini.ForgeReplay", Session.RaiseFinished);
		Frame.OnUpdate("NAinfini.ForgeReplay", SpectatorLobby.Tick);
		Frame.OnQuit("NAinfini.ForgeReplay", SpectatorLobby.Shutdown);
		Frame.OnUpdate("NAinfini.ForgeReplay", Replayer.Tick);
		Frame.OnUpdate("NAinfini.ForgeReplay", ReplayList.Tick);
		Frame.OnUpdate("NAinfini.ForgeReplay", ReplayScreen.Tick);
	}

	private static string ChooseFolder(string chosen, string standard, bool probe)
	{
		if (string.IsNullOrWhiteSpace(chosen))
		{
			return standard;
		}
		try
		{
			string text = chosen.Trim();
			if (!Path.IsPathRooted(text))
			{
				throw new ArgumentException("not a full path");
			}
			if (!probe)
			{
				return text;
			}
			Directory.CreateDirectory(text);
			string path = Path.Combine(text, ".forge-replay-write-test");
			File.WriteAllBytes(path, Array.Empty<byte>());
			File.Delete(path);
			return Path.GetFullPath(text);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException || ex is SecurityException) ? 1 : 0) != 0)
		{
			UnusableFolder = chosen;
			Logger.Error("Recording.Folder " + chosen + " cannot be used, recordings stay in " + standard + ": " + ex.Message);
			return standard;
		}
	}

	public override bool Unload()
	{
		return false;
	}
}
