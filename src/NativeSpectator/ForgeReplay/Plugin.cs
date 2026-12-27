using System;
using System.IO;
using System.Security;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HawReplayAudio;
using HawReplayFoundation;
using HawReplayUI;
using HawCore;

namespace ForgeReplay;

[BepInPlugin("NAinfini.ForgeReplay", "NativeSpectator 0.4.2 (Forge Replay)", "1.2.3")]
[BepInDependency(ForgeCoreCompatBridge.HawCoreGuid, ">=1.2.3")]
internal sealed class Plugin : BasePlugin
{
	internal const string Id = "NAinfini.ForgeReplay";

	internal const string Version = "1.2.3";

	internal static ConfigEntry<bool> RecordingEnabled = null;

	private static bool _sessionRecordingOff;

	private static ConfigEntry<string> _folder = null!;
	private static string _lastFolder = "";
	private static string _standardFolder = "";

	internal static ConfigEntry<int> DiskLimitMb = null;

	internal static string ReplayFolder = "";

	internal static string? UnusableFolder;

	internal static ModLog Logger { get; private set; } = null;

	internal static ForgeCoreCompatBridge Compat { get; private set; } = null;

	internal static Action<string> Notice { get; private set; } = delegate
	{
	};

	// Per-process --forge-replay-no-recording switch. It always wins over both configs and the master switch.
	internal static bool SessionRecordingOff => _sessionRecordingOff;

	internal static bool RecordingAllowed => RecordingPolicy.AllowsRecording(RecordingEnabled != null && RecordingEnabled.Value, _sessionRecordingOff)
		&& HawGlobalSettings.IsModuleGateOpen();

	// Called on the main thread. Only a changed path warrants directory I/O.
	internal static string RefreshReplayFolder()
	{
		string chosen = _folder.Value ?? "";
		if (_sessionRecordingOff || chosen == _lastFolder) return ReplayFolder;
		_lastFolder = chosen;
		UnusableFolder = null;
		string resolved = ChooseFolder(chosen, _standardFolder, true);
		if (UnusableFolder == null) ReplayFolder = resolved;
		return ReplayFolder;
	}

	public override void Load()
	{
		var leftovers = UpgradeDiagnostics.FindConflictingPluginFiles(BepInEx.Paths.PluginPath, typeof(Plugin).Assembly.Location);
		foreach (string leftover in leftovers)
		{
			base.Log.LogError("[UPGRADE] Conflicting legacy Replay/core DLL must be retired before HawCore replay support can start: " + leftover);
		}
		if (leftovers.Count != 0 || IL2CPPChainloader.Instance.Plugins.ContainsKey("HawChow.NativeSpectator.Core"))
		{
			base.Log.LogError("[UPGRADE] NativeSpectator disabled to avoid a duplicate legacy runtime. Independent ForgeCore is supported and not removed.");
			return;
		}
		HawReplayUI.KeyBinds.ChooseKeyPath = HawKeyPolicy.ChooseKeysPath;
		HawReplayUI.KeyBinds.ShouldMigrateKeyPath = HawKeyPolicy.ShouldMigrate;
		HawReplayUI.KeyBinds.NotifyKeyMirrorSaved = KeyBindMirrorHost.NotifySaved;
		HawReplayUI.KeyBinds.AttachKeyMirror = KeyBindMirrorHost.Attach;
		var haw = HawCorePlugin.Current ?? throw new InvalidOperationException("HawCore 1.2.3 is required");
		haw.StartReplayFoundation(typeof(Plugin).Assembly);
		Logger = HawReplayFoundation.Log.For("NAinfini.ForgeReplay");
		Compat = ForgeCoreCompatBridge.Attach(ForgeCoreCompatBridge.DiscoverHawCore, ForgeCoreCompatBridge.HasExternalForgeCore(), message => base.Log.LogInfo(message));
		ManualLogSource own = base.Log;
		Notice = delegate(string message)
		{
			if (HawReplayFoundation.Log.Developer)
			{
				own.LogInfo(message);
			}
		};
		ReplayLibrary.ConversionFailed = Logger.ErrorOnce;
		_sessionRecordingOff = RecordingPolicy.HasNoRecordingSwitch(Environment.GetCommandLineArgs());
		ConfigEntry<bool> originalEnabled = base.Config.Bind("Recording", "Enabled", defaultValue: true, "Record every level into the replay folder (Recording.Folder).");
		ConfigEntry<string> originalFolder = base.Config.Bind("Recording", "Folder", "", "Where recordings are kept, as a full path. Empty: the replay folder beside the game, which every mod manager profile shares. A folder that does not exist is created; one that cannot be created or written is not used, the replay folder beside the game is, and the replays list says so. Changing it does not move the recordings already in the old place: move them yourself. A live folder change starts a new recording segment.");
		ConfigEntry<int> originalLimit = base.Config.Bind("Recording", "DiskLimitMB", 200, "The most the replay folder may take, in MB (0: no limit). Past it the oldest recordings that are not starred are deleted, as are those beyond the newest 20; starred ones are never deleted.");
		RecordingEnabled = originalEnabled;
		DiskLimitMb = originalLimit;
		_folder = originalFolder;
		_standardFolder = Path.Combine(Paths.GameRootPath, "replay");
		GlobalSettings? global = null;
		RecordingValues legacy = new RecordingValues(originalEnabled.Value, originalFolder.Value, originalLimit.Value);
		RecordingValues chosen = RecordingPolicy.Startup(_sessionRecordingOff, legacy, delegate
		{
			global = TryBindGlobalSettings(originalEnabled, originalFolder, originalLimit, base.Log);
			return global == null ? (RecordingValues?)null : new RecordingValues(global.Enabled.Value, global.Folder.Value, global.Limit.Value);
		});
		_lastFolder = chosen.Folder ?? "";
		if (global != null)
		{
			RecordingEnabled = global.Enabled;
			_folder = global.Folder;
			DiskLimitMb = global.Limit;
		}
		ReplayFolder = ChooseFolder(chosen.Folder, _standardFolder, !_sessionRecordingOff);
		if (_sessionRecordingOff)
		{
			base.Log.LogWarning("ForgeReplay recording suppressed for this process (pid " + Environment.ProcessId + ") by " + RecordingPolicy.NoRecordingSwitch);
		}
		if (!_sessionRecordingOff)
		{
			Session.PrepareContent();
			IL2CPPChainloader.Instance.Finished += Session.PreparePlugins;
		}
		HawReplayEvents.OnBuildDone(Session.BuildDone);
		HawReplayEvents.OnLevelCleanup(Session.LevelCleanup);
		Frame.OnQuit("NAinfini.ForgeReplay", Session.LevelCleanup);
		HawReplayEvents.OnLevelCleanup(Replayer.Stop);
		HawReplayEvents.OnEnterLevel(Replayer.Entered);
		HawReplayEvents.OnGameStateChanged(Session.StateChanged);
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
		Frame.OnUpdate("NAinfini.ForgeReplay", KeyBindMirrorHost.Tick);
	}

	private sealed class GlobalSettings
	{
		internal readonly ConfigEntry<bool> Enabled;

		internal readonly ConfigEntry<string> Folder;

		internal readonly ConfigEntry<int> Limit;

		internal GlobalSettings(ConfigEntry<bool> enabled, ConfigEntry<string> folder, ConfigEntry<int> limit)
		{
			Enabled = enabled;
			Folder = folder;
			Limit = limit;
		}
	}

	private static GlobalSettings? TryBindGlobalSettings(ConfigEntry<bool> originalEnabled, ConfigEntry<string> originalFolder, ConfigEntry<int> originalLimit, ManualLogSource log)
	{
		try
		{
			ConfigFile? config = HawGlobalSettings.Open();
			if (config == null)
			{
				return null;
			}
			ConfigEntry<bool>? enabled = HawGlobalSettings.BindGlobal(config, RecordingPolicy.Section, RecordingPolicy.EnabledKey, originalEnabled.Value, "在关卡内打开会开始录制，关闭会保存当前片段。关闭模组总开关也会停止录像。" + RecordingPolicy.NoRecordingSwitch + " 只在本次进程禁用录像，不会写回此项。");
			ConfigEntry<string>? folder = HawGlobalSettings.BindGlobal(config, RecordingPolicy.Section, RecordingPolicy.FolderKey, originalFolder.Value, "填写完整路径，留空使用游戏旁的 replay 文件夹。更换目录会保存当前片段，再从新目录开始录制。新目录不可写时继续使用当前目录。");
			ConfigEntry<int>? limit = HawGlobalSettings.BindGlobal(config, RecordingPolicy.Section, RecordingPolicy.LimitKey, originalLimit.Value, "录像文件夹最多可占用的 MB 数（0 表示不限）。超出时删除最旧且未加星标的录像；已加星标的永不删除。");
			if (enabled == null || folder == null || limit == null)
			{
				return null;
			}
			return new GlobalSettings(enabled, folder, limit);
		}
		catch (Exception ex)
		{
			log.LogWarning("HawCore global recording settings unavailable, falling back to NAinfini.ForgeReplay.cfg: " + ex.GetType().Name + ": " + ex.Message);
			return null;
		}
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
			if (!Path.IsPathFullyQualified(text))
			{
				throw new ArgumentException("not a full path");
			}
			if (!probe)
			{
				return text;
			}
			Directory.CreateDirectory(text);
			string path = Path.Combine(text, ".forge-replay-" + Guid.NewGuid().ToString("N"));
			using (new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
			return Path.GetFullPath(text);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException || ex is SecurityException) ? 1 : 0) != 0)
		{
			UnusableFolder = chosen;
			Logger.Error("Recording.Folder " + chosen + " cannot be used: " + ex.Message);
			return standard;
		}
	}

	public override bool Unload()
	{
		return false;
	}
}
