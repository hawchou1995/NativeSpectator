using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using ForgeCore;
#if FORGECORE_EXTERNAL
using ChunkLog = ForgeReplay.CompatChunks.ChunkLog;
using ChunkWriter = ForgeReplay.CompatChunks.ChunkWriter;
#endif
using ForgeVisual;
using Gear;
using Player;
using SNetwork;

namespace ForgeReplay;

internal static class Session
{
	private static FileStream? _stream;

	private static List<PluginEntry>? _plugins;

	private static Task<List<PluginEntry>>? _pluginsTask;

	private static Task<List<ContentEntry>>? _content;

	private static IEnumerator<string>? _header;

	private static readonly InventorySlot[] LoadoutSlots = new InventorySlot[4]
	{
		InventorySlot.GearStandard,
		InventorySlot.GearSpecial,
		InventorySlot.GearMelee,
		InventorySlot.GearClass
	};

	private static long _looksChanged;

	private static bool _watchingLooks;

	private static readonly ClothesType[] OutfitSlots = new ClothesType[5]
	{
		ClothesType.Helmet,
		ClothesType.Torso,
		ClothesType.Legs,
		ClothesType.Backpack,
		ClothesType.Palette
	};

	private static readonly Stopwatch LoadClock = new Stopwatch();

	private static readonly LoadWatch Load = new LoadWatch();

	private static bool _pending;

	private static readonly ConcurrentQueue<ReplayEntry> Closed = new ConcurrentQueue<ReplayEntry>();

	internal static ReplayHeader? Header { get; private set; }

	internal static string? FilePath { get; private set; }

	internal static Outcome Outcome { get; private set; } = Outcome.Left;

	internal static void PreparePlugins()
	{
		if (_pluginsTask != null)
		{
			return;
		}
		_pluginsTask = Task.Run(delegate
		{
			List<PluginEntry> list = new List<PluginEntry>();
			foreach (PluginPrint item in InstalledPlugins.List())
			{
				list.Add(new PluginEntry(item.Guid, item.Version, item.DllHash));
			}
			return list;
		});
	}

	internal static IReadOnlyList<PluginEntry> PluginsHere()
	{
		if (_plugins != null)
		{
			return _plugins;
		}
		try
		{
			PreparePlugins();
			return _plugins = _pluginsTask.Result;
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("Listing the installed plugins failed: " + ex.Message);
			return _plugins = new List<PluginEntry>();
		}
	}

	internal static void PrepareContent()
	{
		if (_content != null)
		{
			return;
		}
		_content = Task.Run(delegate
		{
			List<ContentEntry> list = new List<ContentEntry>();
			foreach (ContentPrint item in InstalledPlugins.ContentPrints())
			{
				list.Add(new ContentEntry(item.Package, item.Hash));
			}
			return list;
		});
	}

	internal static IReadOnlyList<ContentEntry> ContentHere()
	{
		PrepareContent();
		try
		{
			return _content.Result;
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("Fingerprinting the installed content failed: " + ex.Message);
			return new List<ContentEntry>();
		}
	}

	internal static void BuildDone()
	{
		_header = null;
		if (!Plugin.RecordingAllowed)
		{
			return;
		}
		try
		{
			if (!Level.TryCurrentLevel(out var id, out var seeds))
			{
				throw new InvalidOperationException("The game cannot say which level was built.");
			}
			_header = HeaderSteps(id, seeds).GetEnumerator();
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("Recording the level header failed: " + ex);
		}
	}

	internal static void HeaderTick()
	{
		if (_header == null)
		{
			return;
		}
		try
		{
			if (!_header.MoveNext())
			{
				_header = null;
			}
		}
		catch (Exception ex)
		{
			_header = null;
			Plugin.Logger.Error("Recording the level header failed: " + ex);
		}
	}

	private static IEnumerable<string> HeaderSteps(LevelId level, LevelSeeds seeds)
	{
		GenerationFingerprint generation = null;
		foreach (string item in Level.FingerprintSteps(delegate(GenerationFingerprint? found)
		{
			generation = found;
		}))
		{
			yield return item;
		}
		if (generation == null)
		{
			throw new InvalidOperationException("The level has no built floor to fingerprint.");
		}
		ReplayHeader header = new ReplayHeader
		{
			ReplayVersion = "1.1.0",
			GameRevision = CellBuildData.GetRevision(),
			RundownId = level.RundownId,
			Tier = level.Tier,
			Index = level.Index,
			RundownName = (RundownNames.Loaded(level.RundownId) ?? ""),
			BuildSeed = seeds.BuildSeed,
			HostIdSeed = seeds.HostIdSeed,
			SessionSeed = seeds.SessionSeed,
			GenerationHash = generation.Whole,
			RecorderName = (SNet.LocalPlayer?.NickName ?? ""),
			RecorderIsHost = ForgeCore.Session.IsHost,
			Start = ((!ForgeCore.Session.IsHost && SNet.IsInDropin) ? StartMode.MidJoin : StartMode.Launch)
		};
		header.Plugins.AddRange(PluginsHere());
		header.Content.AddRange(ContentHere());
		foreach (var (name, hash) in generation.Sections)
		{
			header.GenerationSections.Add(new NamedHash(name, hash));
		}
		for (int i = 0; i < 4; i++)
		{
			SNet_Player playerInSlot = SNet.Slots.GetPlayerInSlot(i);
			if ((object)playerInSlot != null)
			{
				header.Players.Add(new PlayerEntry(i, playerInSlot.NickName, Loadout(playerInSlot)));
				if (playerInSlot.IsLocal && !playerInSlot.IsBot)
				{
					header.RecorderSlot = i;
				}
			}
		}
		yield return "header";
		Open(level, header);
	}

	internal static string Loadout(SNet_Player player)
	{
		if (!PlayerBackpackManager.TryGetBackpack(player, out var backpack))
		{
			return "";
		}
		string[] array = new string[LoadoutSlots.Length + 2];
		for (int i = 0; i < LoadoutSlots.Length; i++)
		{
			int num = i;
			GearIDRange gearIDRange = GearAt(backpack, LoadoutSlots[i]);
			array[num] = ((gearIDRange != null) ? gearIDRange.ToJSON().Replace("\n", " ") : "");
		}
		array[LoadoutSlots.Length] = Outfit(backpack);
		array[LoadoutSlots.Length + 1] = Look(player);
		return string.Join("\n", array);
	}

	private static string Look(SNet_Player player)
	{
		PlayerLook? playerLook = PlayerLooks.Describe(player);
		if (playerLook.HasValue)
		{
			PlayerLook valueOrDefault = playerLook.GetValueOrDefault();
			return valueOrDefault.ProviderId + " " + Convert.ToBase64String(valueOrDefault.Data);
		}
		return "";
	}

	private static string Outfit(PlayerBackpack backpack)
	{
		string[] array = new string[OutfitSlots.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = backpack.GetBackpackVanityItem(OutfitSlots[i]).ToString(CultureInfo.InvariantCulture);
		}
		return string.Join(" ", array);
	}

	internal static long LoadoutKey(SNet_Player player)
	{
		if (!PlayerBackpackManager.TryGetBackpack(player, out var backpack))
		{
			return -1L;
		}
		if (!_watchingLooks)
		{
			_watchingLooks = true;
			PlayerLooks.Changed += delegate
			{
				_looksChanged++;
			};
		}
		long num = 17 + _looksChanged;
		InventorySlot[] loadoutSlots = LoadoutSlots;
		foreach (InventorySlot slot in loadoutSlots)
		{
			long num2 = num * 1000003;
			GearIDRange gearIDRange = GearAt(backpack, slot);
			num = num2 + ((gearIDRange != null) ? ((long)gearIDRange.GetChecksum() + 1L) : 0);
		}
		ClothesType[] outfitSlots = OutfitSlots;
		foreach (ClothesType type in outfitSlots)
		{
			num = num * 1000003 + backpack.GetBackpackVanityItem(type);
		}
		return num & 0x7FFFFFFFFFFFFFFFL;
	}

	private static GearIDRange? GearAt(PlayerBackpack backpack, InventorySlot slot)
	{
		if (!backpack.TryGetBackpackItem(slot, out var backpackItem) || backpackItem == null)
		{
			return null;
		}
		GearIDRange gearIDRange = backpackItem.GearIDRange;
		if (gearIDRange == null)
		{
			Item instance = backpackItem.Instance;
			if ((object)instance == null)
			{
				return null;
			}
			ItemEquippable? itemEquippable = instance.TryCast<ItemEquippable>();
			if ((object)itemEquippable == null)
			{
				return null;
			}
			gearIDRange = itemEquippable.GearIDRange;
		}
		return gearIDRange;
	}

	private static void Open(LevelId level, ReplayHeader header)
	{
		Close();
		if (!Plugin.RecordingAllowed || Replayer.Pending != null)
		{
			return;
		}
		Directory.CreateDirectory(Plugin.ReplayFolder);
		Outcome = Outcome.Left;
		string text = Path.Combine(Plugin.ReplayFolder, DateTime.Now.ToString("yyyyMMdd-HHmmss") + "_" + level.Coordinate + ".frpl");
		_stream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
		FilePath = text;
		Header = header;
		try
		{
			ChunkWriter chunkWriter = ChunkLog.Create(_stream, 13u);
			chunkWriter.Append(0, 0u, 0u, header.Encode());
			PlayerRecorder.Start(chunkWriter);
		}
		catch
		{
			Close(complete: false);
			throw;
		}
	}

	internal static void StateChanged(eGameStateName from, eGameStateName to)
	{
		switch (to)
		{
		case eGameStateName.ExpeditionSuccess:
			Outcome = Outcome.Success;
			break;
		case eGameStateName.ExpeditionFail:
			Outcome = Outcome.Failed;
			break;
		}
		if (Load.Loading)
		{
			switch (to)
			{
			case eGameStateName.Generating:
				Load.BuildStarted(LoadClock.Elapsed.TotalMilliseconds);
				break;
			case eGameStateName.InLevel:
				WriteLoad(Load.Entered(LoadClock.Elapsed.TotalMilliseconds));
				break;
			}
		}
	}

	internal static void WatchReplayLoad()
	{
		bool flag = Replayer.Pending != null;
		if (flag != _pending)
		{
			_pending = flag;
			if (flag)
			{
				LoadClock.Restart();
				Load.Start();
			}
			else
			{
				WriteLoad(Load.Failed(LoadClock.Elapsed.TotalMilliseconds));
				LoadClock.Reset();
			}
		}
		if (Load.Loading)
		{
			WriteLoad(Load.Tick(LoadClock.Elapsed.TotalMilliseconds));
		}
	}

	private static void WriteLoad(LoadReport? report)
	{
		if (report.HasValue)
		{
			LoadReport valueOrDefault = report.GetValueOrDefault();
			if (valueOrDefault.Kind != LoadReportKind.EnteredSlow && (valueOrDefault.Kind != 0 || !(valueOrDefault.BuildingAtMs >= 0.0)))
			{
				string text = Log.Num(valueOrDefault.TotalMs / 1000.0) + " s since play was chosen, " + ((valueOrDefault.BuildingAtMs < 0.0) ? "the build never started" : (Log.Num(valueOrDefault.BuildingAtMs / 1000.0) + " s until the build started, " + Log.Num((valueOrDefault.TotalMs - valueOrDefault.BuildingAtMs) / 1000.0) + " s building"));
				LoadReportKind kind = valueOrDefault.Kind;
				Plugin.Logger.Error(kind switch
				{
					LoadReportKind.StillLoading => "The replay level is still being built: ",
					LoadReportKind.EnteredSlow => "Loading the replay level was slow, the level was entered: ",
					_ => "Loading the replay level ended without the level being entered: ",
				} + text + ".");
			}
		}
	}

	internal static void LevelCleanup()
	{
		_header = null;
		Close();
	}

	private static void Close(bool complete = true)
	{
		if (_stream == null)
		{
			return;
		}
		try
		{
			PlayerRecorder.Stop(complete);
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("Finishing the recording failed: " + ex);
		}
		string path = FilePath;
		try
		{
			_stream.Dispose();
		}
		catch (Exception ex2)
		{
			Plugin.Logger.Error("Closing the recording failed: " + ex2);
			return;
		}
		finally
		{
			_stream = null;
			FilePath = null;
			Header = null;
		}
		if (!complete)
		{
			return;
		}
		string folder = Plugin.ReplayFolder;
		long limit = (long)Math.Max(0, Plugin.DiskLimitMb.Value) * 1048576L;
		Task.Run(delegate
		{
			try
			{
				ReplayLibrary.Prune(folder, limit);
			}
			catch (Exception ex3)
			{
				Plugin.Logger.Error("Removing old recordings failed: " + ex3.Message);
			}
			try
			{
				if (path != null && File.Exists(path))
				{
					Closed.Enqueue(ReplayLibrary.One(path, starred: false));
				}
			}
			catch (Exception ex4)
			{
				Plugin.Logger.Error("Reading the finished recording failed: " + ex4.Message);
			}
		});
	}

	internal static void RaiseFinished()
	{
		ReplayEntry result;
		while (Closed.TryDequeue(out result))
		{
			ReplayEvents.Finished(ReplayEvents.Info(result));
		}
	}
}
