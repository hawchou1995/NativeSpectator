using System;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using ForgeAudio;
using ForgeUI;
using ForgeVisual;
using GTFO.API;
using HarmonyLib.Public.Patching;
using UnityEngine;

namespace ForgeCore;

[BepInPlugin("HawChow.NativeSpectator.Core", "NativeSpectator Core", "1.2.0")]
[BepInDependency("dev.gtfomodding.gtfo-api", ">=0.6.1")]
internal sealed class Plugin : BasePlugin
{
	internal const string Id = "HawChow.NativeSpectator.Core";

	internal const string Version = "1.2.0";

	internal static ModLog Logger { get; private set; }

	public override void Load()
	{
		ManualLogSource own = base.Log;
		Settings.Adopt(Id, base.Config);
		bool development = (ForgeCore.Log.DevelopmentInstalled = DevelopmentInstalled());
		ForgeCore.Log.Developer = development || Settings.Bind(Id, "Logging", "DeveloperLogs", value: false, "Write NativeSpectator's core information and debug lines to the BepInEx log. Off: only warnings and errors. Always on while ForgeDevelopment is installed.", delegate(bool on)
		{
			ForgeCore.Log.Developer = on || development;
		}).Value;
		using StartupTiming startupTiming = (ForgeCore.Log.Developer ? new StartupTiming(Id, own.LogInfo) : null);
		ForgeCore.Log.Sinks = delegate(string id)
		{
			ManualLogSource source = ((id == Id) ? own : BepInEx.Logging.Logger.CreateLogSource(id));
			return delegate(string message)
			{
				source.LogError(message);
			};
		};
		Logger = ForgeCore.Log.For(Id);
		PatchManager.ResolvePatcher += Hooks.Resolve;
		SharedNativeBodies.Notice = delegate(string message)
		{
			if (ForgeCore.Log.Developer)
			{
				own.LogInfo(message);
			}
		};
		string text = HookBridgeBackend.Mismatch();
		if (text != null)
		{
			Logger.ErrorOnce("core-hook-bridge-mismatch", text);
		}
		Store.Root = Path.Combine(Paths.BepInExRootPath, "NativeSpectator", "Store");
		FileHashes.CacheFile = Path.Combine(Paths.CachePath, "NativeSpectator", "file-sha256.txt");
		AppDomain.CurrentDomain.ProcessExit += delegate
		{
			Store.Flush();
		};
		Net.Node = new NetNode(new GtfoTransport(), Id)
		{
			Clock = () => Time.time
		};
		Net.Notice = delegate(string message)
		{
			if (ForgeCore.Log.Developer)
			{
				own.LogInfo(message);
			}
		};
		OwnHits.Open();
		LevelAPI.OnBuildStart += delegate
		{
			Net.Node.NoteWorld(NetWorldReason.Build);
		};
		Patches.CheckTargets();
		IL2CPPChainloader.Instance.Finished += Hooks.CheckAll;
		HoldPoint.NeedShutHook = delegate
		{
			Patches.Ensure("HoldPoint.Shut", typeof(HoldPointShutHook));
		};
		LevelAPI.OnBuildDone += Level.ReadDimensions;
		LevelAPI.OnLevelCleanup += delegate
		{
			Level.SetDimensions(0uL);
			StackedVolumes.Clear();
			HoldPoint.ForgetAll();
			InputLease.ReleaseAll();
			CameraLease.ReleaseAll();
			Enemies.Clear();
			SpecialSlot.Local.Clear();
			Gear.ForgetToolSlotSentries();
		};
		EventAPI.OnCheckpointReached += SpecialSlotHooks.CheckpointReached;
		EventAPI.OnCheckpointReloaded += SpecialSlotHooks.CheckpointReloaded;
		try
		{
			ItemSpawnHook.Start();
		}
		catch (Exception ex)
		{
			Logger.Error("core-items-spawned-hook", "The Items.Spawned hook could not be put on; handlers of Items.Spawned will not run: " + ex);
		}
		ReplicationMisses.Start(delegate(string message)
		{
			own.LogInfo(message);
		});
		BorkenCells.Start();
		GameEventSources.Start();
		try
		{
			StartPlayingCatchUp.Install(delegate(string message)
			{
				own.LogInfo(message);
			});
		}
		catch (Exception ex2)
		{
			Logger.Error("start-playing-hook-failed", "Late clients cannot recover an early StartPlaying: " + ex2);
		}
		Frame.Stamp();
		startupTiming?.Mark("ui");
		ForgeUI.Plugin.Notice = delegate(string message)
		{
			if (ForgeCore.Log.Developer)
			{
				own.LogInfo(message);
			}
		};
		ForgeUI.Plugin.Load();
		startupTiming?.Mark("audio");
		ForgeAudio.Plugin.Load();
		startupTiming?.Mark("visual");
		ForgeVisual.Plugin.Notice = delegate(string message)
		{
			if (ForgeCore.Log.Developer)
			{
				own.LogInfo(message);
			}
		};
		ForgeVisual.Plugin.Load();
		AddComponent<CoreDriver>();
		startupTiming?.Complete();
	}

	public override bool Unload()
	{
		return false;
	}

	private static bool DevelopmentInstalled()
	{
		try
		{
			return Directory.EnumerateFiles(Paths.PluginPath, "ForgeDevelopment.Native.dll", SearchOption.AllDirectories).Any();
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return false;
		}
	}
}
