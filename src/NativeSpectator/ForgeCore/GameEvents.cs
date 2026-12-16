using System;

namespace ForgeCore;

public static class GameEvents
{
	private static Action? _master;

	private static Action? _migrated;

	private static Action? _language;

	private static Action? _levelEnded;

	private static Action? _checkpointReached;

	private static Action? _checkpointReloaded;

	private static Action? _localPlayerDown;

	private static Action? _state;

	private static Action<bool>? _lobby;

	private static Action<uint?, int, int>? _expeditionSelected;

	private static int _languageRevision;

	internal static Action NeedLanguage { get; set; } = delegate
	{
	};

	internal static Action NeedLocalPlayerDown { get; set; } = delegate
	{
	};

	internal static Action NeedExpeditionSelected { get; set; } = delegate
	{
	};

	public static bool InLobby { get; private set; }

	public static ulong Master { get; private set; }

	public static int LanguageRevision
	{
		get
		{
			NeedLanguage();
			return _languageRevision;
		}
	}

	public static event Action<bool>? LobbyChanged
	{
		add
		{
			_lobby = (Action<bool>)Delegate.Combine(_lobby, value);
		}
		remove
		{
			_lobby = (Action<bool>)Delegate.Remove(_lobby, value);
		}
	}

	public static event Action? StateChanged
	{
		add
		{
			_state = (Action)Delegate.Combine(_state, value);
		}
		remove
		{
			_state = (Action)Delegate.Remove(_state, value);
		}
	}

	public static event Action<uint?, int, int>? ExpeditionSelected
	{
		add
		{
			NeedExpeditionSelected();
			_expeditionSelected = (Action<uint?, int, int>)Delegate.Combine(_expeditionSelected, value);
		}
		remove
		{
			_expeditionSelected = (Action<uint?, int, int>)Delegate.Remove(_expeditionSelected, value);
		}
	}

	public static event Action? MasterChanged
	{
		add
		{
			_master = (Action)Delegate.Combine(_master, value);
		}
		remove
		{
			_master = (Action)Delegate.Remove(_master, value);
		}
	}

	public static event Action? MasterMigrated
	{
		add
		{
			_migrated = (Action)Delegate.Combine(_migrated, value);
		}
		remove
		{
			_migrated = (Action)Delegate.Remove(_migrated, value);
		}
	}

	public static event Action? LanguageChanged
	{
		add
		{
			NeedLanguage();
			_language = (Action)Delegate.Combine(_language, value);
		}
		remove
		{
			_language = (Action)Delegate.Remove(_language, value);
		}
	}

	public static event Action? LevelEnded
	{
		add
		{
			_levelEnded = (Action)Delegate.Combine(_levelEnded, value);
		}
		remove
		{
			_levelEnded = (Action)Delegate.Remove(_levelEnded, value);
		}
	}

	public static event Action? CheckpointReached
	{
		add
		{
			_checkpointReached = (Action)Delegate.Combine(_checkpointReached, value);
		}
		remove
		{
			_checkpointReached = (Action)Delegate.Remove(_checkpointReached, value);
		}
	}

	public static event Action? CheckpointReloaded
	{
		add
		{
			_checkpointReloaded = (Action)Delegate.Combine(_checkpointReloaded, value);
		}
		remove
		{
			_checkpointReloaded = (Action)Delegate.Remove(_checkpointReloaded, value);
		}
	}

	public static event Action? LocalPlayerDown
	{
		add
		{
			NeedLocalPlayerDown();
			_localPlayerDown = (Action)Delegate.Combine(_localPlayerDown, value);
		}
		remove
		{
			_localPlayerDown = (Action)Delegate.Remove(_localPlayerDown, value);
		}
	}

	internal static void NoteMaster(ulong master, bool localChanged = false, Action? settled = null)
	{
		bool num = master != Master || (localChanged && master != 0);
		Master = master;
		settled?.Invoke();
		if (num)
		{
			Raise(_master, "master-changed");
		}
	}

	internal static void NoteMasterMigrated()
	{
		Raise(_migrated, "master-migrated");
	}

	internal static void NoteLanguage()
	{
		_languageRevision++;
		Raise(_language, "language-changed");
	}

	internal static void NoteLevelEnded()
	{
		Raise(_levelEnded, "level-ended");
	}

	internal static void NoteCheckpointReached()
	{
		Raise(_checkpointReached, "checkpoint-reached");
	}

	internal static void NoteCheckpointReloaded()
	{
		Raise(_checkpointReloaded, "checkpoint-reloaded");
	}

	internal static void NoteLocalPlayerDown()
	{
		Raise(_localPlayerDown, "local-player-down");
	}

	internal static void SeedLobby(bool inLobby)
	{
		InLobby = inLobby;
	}

	internal static void NoteState()
	{
		Raise(_state, "state-changed");
	}

	internal static void NoteLobby(bool inLobby)
	{
		if (inLobby != InLobby)
		{
			InLobby = inLobby;
			Raise(_lobby, inLobby, "lobby-changed");
		}
	}

	internal static void NoteExpeditionSelected(uint? rundownId, int tier, int index)
	{
		Log.For("ForgeCore").RaiseEach(_expeditionSelected, rundownId, tier, index, "core-expedition-selected-handler-failed", "expedition-selected");
	}

	private static void Raise(Action<bool>? handlers, bool value, string key)
	{
		Log.For("ForgeCore").RaiseEach(handlers, value, "core-handler-failed", key);
	}

	private static void Raise(Action? handlers, string key)
	{
		Log.For("ForgeCore").RaiseEach(handlers, "core-handler-failed", key);
	}

	internal static void Reset()
	{
		_master = (_migrated = (_language = (_levelEnded = (_checkpointReached = (_checkpointReloaded = (_localPlayerDown = (_state = null)))))));
		_lobby = null;
		_expeditionSelected = null;
		Master = 0uL;
		InLobby = false;
		Session.Reset();
		_languageRevision = 0;
	}
}
