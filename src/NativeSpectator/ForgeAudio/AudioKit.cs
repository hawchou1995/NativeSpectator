using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using AK;
using ForgeCore;
using UnityEngine;

namespace ForgeAudio;

public static class AudioKit
{
	private sealed class GameEventWatch : IDisposable
	{
		private Action<uint>? _observer;

		public GameEventWatch(Action<uint> observer)
		{
			_observer = observer;
		}

		public void Dispose()
		{
			if (_observer != null)
			{
				List<Action<uint>> list = new List<Action<uint>>(_gameEventObservers);
				list.Remove(_observer);
				_gameEventObservers = list.ToArray();
				_observer = null;
			}
		}
	}

	public const string FolderName = "audio";

	internal static int MainThread;

	internal static bool Ready;

	private static readonly Dictionary<string, uint> GameEventIds = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);

	private static bool _gameSilent;

	private static Action<uint>[] _gameEventObservers = Array.Empty<Action<uint>>();

	internal static bool PostingOwn;

	private static PointSoundPool? _points;

	private static readonly Queue<CellSoundPlayer> Switched = new Queue<CellSoundPlayer>();

	private const int SwitchedCapacity = 8;

	internal static bool OnMainThread
	{
		get
		{
			if (Ready)
			{
				return Environment.CurrentManagedThreadId == MainThread;
			}
			return false;
		}
	}

	private static PointSoundPool Points => _points ?? (_points = new PointSoundPool());

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static AudioLibrary Load(string identity, string? folder = null)
	{
		if (folder == null)
		{
			string location = Assembly.GetCallingAssembly().Location;
			folder = (string.IsNullOrEmpty(location) ? "" : Path.Combine(Path.GetDirectoryName(location), "audio"));
		}
		return Assets.Load(identity, folder, null, null);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static AudioLibrary Load(string identity, string cues, IReadOnlyDictionary<string, string> files)
	{
		return Assets.Load(identity, "", files ?? throw new ArgumentNullException("files"), cues ?? throw new ArgumentNullException("cues"));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static AudioLibrary Load(string identity, string cues, IReadOnlyDictionary<string, byte[]> clips, double maxSeconds = 3600.0)
	{
		return Assets.Load(identity, "", null, cues ?? throw new ArgumentNullException("cues"), clips ?? throw new ArgumentNullException("clips"), maxSeconds);
	}

	public static AudioFailure? CheckClip(byte[] bytes, double maxSeconds = 3600.0)
	{
		Result<OggInfo> result = AssetValidation.Ogg(bytes ?? throw new ArgumentNullException("bytes"), maxSeconds);
		if (result.Success)
		{
			return null;
		}
		return result.Error;
	}

	internal static bool ValidIdentity(string? identity)
	{
		if (identity != null && identity.Length <= 100)
		{
			return Regex.IsMatch(identity, "^[A-Za-z0-9][A-Za-z0-9_.-]*$");
		}
		return false;
	}

	public static BodySoundClaim? ClaimBodySounds(string modId, GameObject root, BodySound kinds, Func<BodySound, Vector3, bool> handler, int priority = 0)
	{
		return BodySounds.Claim(modId, root, kinds, handler, priority);
	}

	public static WeaponActionClaim? ClaimWeaponActions(string modId, Item weapon, WeaponAction kinds, Action<WeaponAction> handler, int priority = 0)
	{
		return WeaponActions.Claim(modId, weapon, kinds, handler, priority);
	}

	public static void SilenceGame(bool silent)
	{
		if (silent != _gameSilent)
		{
			CS_Value<float> cS_Value = CellSettingsManager.SettingsData?.Audio?.MasterVolume;
			if (cS_Value != null)
			{
				_gameSilent = silent;
				CellSettingsApply.ApplyMasterVolume(silent ? 0f : cS_Value.Value);
			}
		}
	}

	public static bool PostGameEvent(uint eventId, Vector3 position)
	{
		if (eventId == 0)
		{
			AudioLog.Report(AudioError.InvalidOptions, "A game sound event needs a non-zero event ID.");
			return false;
		}
		if (!OnMainThread)
		{
			AudioLog.Report(AudioError.WrongThread, "PostGameEvent must be called on the Unity main thread after the kit started.");
			return false;
		}
		try
		{
			PostingOwn = true;
			CellSound.Post(eventId, position);
			return true;
		}
		catch (Exception ex)
		{
			AudioLog.Report(AudioError.VoiceFailed, "Game sound event " + eventId + " could not be posted: " + ex);
			return false;
		}
		finally
		{
			PostingOwn = false;
		}
	}

	public static bool StopGameEvent(uint eventId)
	{
		if (eventId == 0)
		{
			AudioLog.Report(AudioError.InvalidOptions, "A game sound event needs a non-zero event ID.");
			return false;
		}
		if (!OnMainThread)
		{
			AudioLog.Report(AudioError.WrongThread, "StopGameEvent must be called on the Unity main thread after the kit started.");
			return false;
		}
		try
		{
			AkSoundEngine.ExecuteActionOnEvent(eventId, AkActionOnEventType.AkActionOnEventType_Stop);
			return true;
		}
		catch (Exception ex)
		{
			AudioLog.Report(AudioError.VoiceFailed, "Game sound event " + eventId + " could not be stopped: " + ex);
			return false;
		}
	}

	public static IDisposable? ObserveGameEvents(Action<uint> observer)
	{
		if (observer == null)
		{
			throw new ArgumentNullException("observer");
		}
		if (!OnMainThread)
		{
			AudioLog.Report(AudioError.WrongThread, "ObserveGameEvents must be called on the Unity main thread after the kit started.");
			return null;
		}
		Action<uint>[] gameEventObservers = _gameEventObservers;
		int num = 0;
		Action<uint>[] array = new Action<uint>[1 + gameEventObservers.Length];
		Action<uint>[] array2 = gameEventObservers;
		foreach (Action<uint> action in array2)
		{
			array[num] = action;
			num++;
		}
		array[num] = observer;
		num++;
		_gameEventObservers = array;
		Plugin.InstallHooks(HookGroup.Reserved);
		return new GameEventWatch(observer);
	}

	internal static void RaiseGameEvent(uint eventId)
	{
		if (PostingOwn)
		{
			return;
		}
		Action<uint>[] gameEventObservers = _gameEventObservers;
		foreach (Action<uint> action in gameEventObservers)
		{
			try
			{
				action(eventId);
			}
			catch (Exception ex)
			{
				AudioLog.Report(AudioError.CallbackFailed, "A game sound event observer failed: " + ex);
			}
		}
	}

	public static bool PostGameEvent(string eventName, Vector3 position)
	{
		if (!OnMainThread)
		{
			AudioLog.Report(AudioError.WrongThread, "PostGameEvent must be called on the Unity main thread after the kit started.");
			return false;
		}
		if (TryGameEventId(eventName, out var id))
		{
			return PostGameEvent(id, position);
		}
		return false;
	}

	public static bool TryGameEventId(string eventName, out uint id)
	{
		if (string.IsNullOrEmpty(eventName))
		{
			id = 0u;
			AudioLog.Report(AudioError.InvalidOptions, "A game sound event needs a name.");
			return false;
		}
		return LookUpGameEvent(eventName, out id, quiet: false);
	}

	public static bool HasGameEvent(string eventName, out uint id)
	{
		id = 0u;
		if (!string.IsNullOrEmpty(eventName))
		{
			return LookUpGameEvent(eventName, out id, quiet: true);
		}
		return false;
	}

	private static bool LookUpGameEvent(string eventName, out uint id, bool quiet)
	{
		if (GameEventIds.TryGetValue(eventName, out id))
		{
			return true;
		}
		try
		{
			Type typeFromHandle = typeof(EVENTS);
			object obj = typeFromHandle.GetProperty(eventName, BindingFlags.IgnoreCase | BindingFlags.Static | BindingFlags.Public)?.GetValue(null) ?? typeFromHandle.GetField(eventName, BindingFlags.IgnoreCase | BindingFlags.Static | BindingFlags.Public)?.GetValue(null);
			if (obj == null)
			{
				if (!quiet)
				{
					AudioLog.Report(AudioError.CueNotFound, "The game has no sound event named '" + eventName + "' (AK.EVENTS).");
				}
				return false;
			}
			id = Convert.ToUInt32(obj);
		}
		catch (Exception ex)
		{
			AudioLog.Report(AudioError.CueNotFound, "The game sound event '" + eventName + "' could not be read: " + ex);
			return false;
		}
		GameEventIds[eventName] = id;
		return true;
	}

	internal static void SubscribeGameSounds()
	{
		GameEvents.LevelEnded += ClearGameSoundPoints;
		GameEvents.CheckpointReloaded += ClearGameSoundPoints;
	}

	private static bool CanPlayGameEvent(string call, uint eventId)
	{
		if (eventId == 0)
		{
			AudioLog.Report(AudioError.InvalidOptions, "A game sound event needs a non-zero event ID.");
			return false;
		}
		if (!OnMainThread)
		{
			AudioLog.Report(AudioError.WrongThread, call + " must be called on the Unity main thread after the kit started.");
			return false;
		}
		return true;
	}

	private static GameSoundHandle? Played(uint eventId, params uint[] ids)
	{
		if (Array.IndexOf(ids, 0u) >= 0)
		{
			foreach (uint num in ids)
			{
				if (num != 0)
				{
					AkSoundEngine.StopPlayingID(num);
				}
			}
			AudioLog.Report(AudioError.VoiceFailed, "Game sound event " + eventId + " posted nothing (the game refused the event).");
			return null;
		}
		return new GameSoundHandle(ids);
	}

	public static GameSoundHandle? PlayGameEvent(uint eventId, Vector3 position)
	{
		if (!CanPlayGameEvent("PlayGameEvent", eventId))
		{
			return null;
		}
		try
		{
			PostingOwn = true;
			return Played(eventId, Points.Play(eventId, position));
		}
		catch (Exception ex)
		{
			AudioLog.Report(AudioError.VoiceFailed, "Game sound event " + eventId + " could not be played: " + ex);
			return null;
		}
		finally
		{
			PostingOwn = false;
		}
	}

	public static bool PostGameEvent(uint eventId, Vector3 position, uint switchGroup, uint switchValue)
	{
		if (!CanPlayGameEvent("PostGameEvent", eventId))
		{
			return false;
		}
		try
		{
			PostingOwn = true;
			if (Switched.Count >= 8)
			{
				Switched.Dequeue().Recycle();
			}
			CellSoundPlayer cellSoundPlayer = new CellSoundPlayer(position);
			Switched.Enqueue(cellSoundPlayer);
			cellSoundPlayer.SetSwitch(switchGroup, switchValue);
			return cellSoundPlayer.Post(eventId, position) != 0;
		}
		catch (Exception ex)
		{
			AudioLog.Report(AudioError.VoiceFailed, "Game sound event " + eventId + " could not be posted with a switch: " + ex);
			return false;
		}
		finally
		{
			PostingOwn = false;
		}
	}

	public static GameSoundHandle? PlayGameEvent(uint eventId, IReadOnlyList<Vector3> positions)
	{
		if (!CanPlayGameEvent("PlayGameEvent", eventId))
		{
			return null;
		}
		if (positions == null || positions.Count == 0)
		{
			AudioLog.Report(AudioError.InvalidOptions, "A game sound event played at points needs at least one point.");
			return null;
		}
		uint[] array = new uint[positions.Count];
		try
		{
			PostingOwn = true;
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = Points.Play(eventId, positions[i]);
			}
			return Played(eventId, array);
		}
		catch (Exception ex)
		{
			uint[] array2 = array;
			foreach (uint num in array2)
			{
				if (num != 0)
				{
					AkSoundEngine.StopPlayingID(num);
				}
			}
			AudioLog.Report(AudioError.VoiceFailed, "Game sound event " + eventId + " could not be played: " + ex);
			return null;
		}
		finally
		{
			PostingOwn = false;
		}
	}

	public static GameSoundHandle? PlayGameEvent(uint eventId)
	{
		if (!CanPlayGameEvent("PlayGameEvent", eventId))
		{
			return null;
		}
		try
		{
			PostingOwn = true;
			return Played(eventId, Points.PlayGlobal(eventId));
		}
		catch (Exception ex)
		{
			AudioLog.Report(AudioError.VoiceFailed, "Game sound event " + eventId + " could not be played: " + ex);
			return null;
		}
		finally
		{
			PostingOwn = false;
		}
	}

	public static GameSoundHandle? PlayGameEvent(uint eventId, GameObject target)
	{
		if (!CanPlayGameEvent("PlayGameEvent", eventId))
		{
			return null;
		}
		if (target == null)
		{
			AudioLog.Report(AudioError.InvalidOptions, "A followed game sound event needs a target object.");
			return null;
		}
		try
		{
			PostingOwn = true;
			if (target.GetComponent<AkGameObj>() == null)
			{
				target.AddComponent<AkGameObj>();
			}
			return Played(eventId, AkSoundEngine.PostEvent(eventId, target));
		}
		catch (Exception ex)
		{
			AudioLog.Report(AudioError.VoiceFailed, "Game sound event " + eventId + " could not be played on its target object: " + ex);
			return null;
		}
		finally
		{
			PostingOwn = false;
		}
	}

	public static GameSoundHandle? PlayGameEvent(string eventName, Vector3 position)
	{
		if (!OnMainThread || !TryGameEventId(eventName, out var id))
		{
			return null;
		}
		return PlayGameEvent(id, position);
	}

	public static GameSoundHandle? PlayGameEvent(string eventName, GameObject target)
	{
		if (!OnMainThread || !TryGameEventId(eventName, out var id))
		{
			return null;
		}
		return PlayGameEvent(id, target);
	}

	public static int StopGameEventAtPoints(uint stopEventId)
	{
		if (!CanPlayGameEvent("StopGameEventAtPoints", stopEventId))
		{
			return -1;
		}
		try
		{
			PostingOwn = true;
			return Points.Stop(stopEventId);
		}
		catch (Exception ex)
		{
			AudioLog.Report(AudioError.VoiceFailed, "Game sound stop event " + stopEventId + " could not be posted at the points: " + ex);
			return -1;
		}
		finally
		{
			PostingOwn = false;
		}
	}

	public static void ClearGameSoundPoints()
	{
		try
		{
			_points?.Clear();
		}
		catch (Exception ex)
		{
			AudioLog.Report(AudioError.VoiceFailed, "The game sound point emitters could not be given back: " + ex);
		}
		while (Switched.Count > 0)
		{
			try
			{
				Switched.Dequeue().Recycle();
			}
			catch (Exception ex2)
			{
				AudioLog.Report(AudioError.VoiceFailed, "A switched game sound emitter could not be given back: " + ex2);
			}
		}
	}

	public static uint ReserveGameEvent(string modId, Action<uint, IntPtr, Vector3, bool> handler)
	{
		return ReservedEvents.Reserve(modId, handler);
	}

	public static int DimensionAt(Vector3 position, bool preferLocalPlayer = false)
	{
		return GameContext.DimensionAt(position, preferLocalPlayer);
	}
}
