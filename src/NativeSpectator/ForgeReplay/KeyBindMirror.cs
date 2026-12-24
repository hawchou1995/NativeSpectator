using System;
using System.Collections.Generic;

namespace ForgeReplay;

// One mod key action exposed to the HawCore mirror. Implemented directly for the integrated
// ForgeUI book and through reflection for the external ForgeCore 1.2.1 book.
internal interface IKeyMirrorAction
{
	string Id { get; }

	string KeyText { get; }

	string ModeText { get; }

	string HoldText { get; }

	string WindowText { get; }

	bool TrySetKey(string value, out bool changed);

	bool TrySetMode(string value, out bool changed);

	bool TrySetHold(string value, out bool changed);

	bool TrySetWindow(string value, out bool changed);
}

internal interface IKeyMirrorStore
{
	IKeyMirrorEntry Bind(string key, string defaultValue, string description);

	void Save();
}

internal interface IKeyMirrorEntry
{
	string Value { get; set; }

	void SetChangedHandler(Action changed);
}

// Mirrors NativeSpectator's own key actions into the HawCore global settings page ([按键绑定]).
// Official and compat builds share this priority/validation/write-back flow.
internal sealed class KeyBindMirror
{
	internal const string Section = "按键绑定";

	internal const int KindKey = 0;

	internal const int KindMode = 1;

	internal const int KindHold = 2;

	internal const int KindDouble = 3;

	internal sealed class Mirror
	{
		internal readonly int Kind;

		internal readonly string Key;

		internal readonly IKeyMirrorAction Action;

		internal readonly IKeyMirrorEntry Entry;

		internal Mirror(int kind, string key, IKeyMirrorAction action, IKeyMirrorEntry entry)
		{
			Kind = kind;
			Key = key;
			Action = action;
			Entry = entry;
		}
	}

	private readonly Action? _saveKeys;

	private readonly List<Mirror> _mirrors = new List<Mirror>();

	private IKeyMirrorStore? _store;

	private bool _syncing;

	private Func<bool>? _gate;

	internal KeyBindMirror(Action? saveKeys = null)
	{
		_saveKeys = saveKeys;
	}

	// Optional live gate (HawCore master switch): while it returns false no mirroring, validation
	// write-back or storage save runs. Stored entries are left untouched so re-enabling resumes.
	internal void UseGate(Func<bool>? gate)
	{
		_gate = gate;
	}

	internal bool GateOpen => _gate == null || _gate();

	internal IReadOnlyList<Mirror> Mirrors => _mirrors;

	internal bool Ready => _store != null;
	internal void UseStore(IKeyMirrorStore store)
	{
		_store = store;
	}

	// Binds the four [按键绑定] items for one action (label, label·模式, label·长按秒, label·双击秒).
	// Existing global values win over the action's current value; invalid stored values are
	// overwritten with the action's current value. Returns how many new items were bound.
	internal int Attach(string label, IKeyMirrorAction action)
	{
		if (_store == null || action == null || !GateOpen)
		{
			return 0;
		}
		List<Mirror> added = new List<Mirror>();
		BindMirror(added, action, KindKey, label, "原生动作「" + label + "」的按键绑定：可填 Ctrl+Shift+G 这样的组合键、Mouse3 等按键名，或 None 清除；修改后立即生效并回写按键文件。");
		BindMirror(added, action, KindMode, label + "·模式", "原生动作「" + label + "」的触发模式：Press、Release、Tap、Hold 或 Double；不支持的组合会被拒绝并恢复。");
		BindMirror(added, action, KindHold, label + "·长按秒", "原生动作「" + label + "」在 Hold 模式下按住多久算长按，0.1 到 1 秒；越界或非法文本会被拒绝并恢复。");
		BindMirror(added, action, KindDouble, label + "·双击秒", "原生动作「" + label + "」在 Double 模式下两次按下之间允许的最长间隔，0.1 到 0.6 秒；越界或非法文本会被拒绝并恢复。");
		if (added.Count == 0)
		{
			return 0;
		}
		bool changed = false;
		bool restore = false;
		_syncing = true;
		try
		{
			for (int i = 0; i < added.Count; i++)
			{
				Mirror mirror = added[i];
				if (ApplyMirror(mirror, mirror.Entry.Value, out bool flag))
				{
					changed |= flag;
				}
				else
				{
					restore = true;
				}
			}
		}
		finally
		{
			_syncing = false;
		}
		if (changed)
		{
			_saveKeys?.Invoke();
		}
		if (changed || restore)
		{
			PushMirrors();
		}
		return added.Count;
	}

	// Called when the mod's own key bindings changed (menu rebind, reset, cycle...).
	internal void OnKeysSaved()
	{
		PushMirrors();
	}

	// Detects values edited outside this process (HawCore reloads the module config from disk on
	// external edits without raising SettingChanged), then applies them like a page edit.
	internal void PollStore()
	{
		if (_store == null || _syncing || _mirrors.Count == 0 || !GateOpen)
		{
			return;
		}
		for (int i = 0; i < _mirrors.Count; i++)
		{
			Mirror mirror = _mirrors[i];
			string stored = (mirror.Entry.Value ?? "").Trim();
			string current = MirrorValue(mirror.Action, mirror.Kind);
			if (string.Equals(stored, current, StringComparison.Ordinal))
			{
				continue;
			}
			OnMirrorChanged(mirror);
		}
	}

	private void BindMirror(List<Mirror> added, IKeyMirrorAction action, int kind, string key, string description)
	{
		for (int i = 0; i < _mirrors.Count; i++)
		{
			Mirror existing = _mirrors[i];
			if (existing.Kind == kind && string.Equals(existing.Key, key, StringComparison.Ordinal))
			{
				return;
			}
		}
		string value = MirrorValue(action, kind);
		IKeyMirrorEntry entry = _store!.Bind(key, value, description);
		Mirror mirror = new Mirror(kind, key, action, entry);
		_mirrors.Add(mirror);
		added.Add(mirror);
		entry.SetChangedHandler(delegate
		{
			OnMirrorChanged(mirror);
		});
	}

	private void OnMirrorChanged(Mirror mirror)
	{
		if (_syncing || !GateOpen)
		{
			return;
		}
		bool changed = false;
		bool applied = false;
		_syncing = true;
		try
		{
			applied = ApplyMirror(mirror, mirror.Entry.Value, out changed);
		}
		finally
		{
			_syncing = false;
		}
		if (!applied)
		{
			PushOneMirror(mirror);
			return;
		}
		if (changed)
		{
			_saveKeys?.Invoke();
		}
		PushOneMirror(mirror);
	}

	internal static bool ApplyMirror(Mirror mirror, string? text, out bool changed)
	{
		changed = false;
		string value = (text ?? "").Trim();
		switch (mirror.Kind)
		{
		case KindKey:
			return mirror.Action.TrySetKey(value, out changed);
		case KindMode:
			return mirror.Action.TrySetMode(value, out changed);
		case KindHold:
			return mirror.Action.TrySetHold(value, out changed);
		case KindDouble:
			return mirror.Action.TrySetWindow(value, out changed);
		default:
			return false;
		}
	}

	internal static string MirrorValue(IKeyMirrorAction action, int kind)
	{
		switch (kind)
		{
		case KindKey:
			return action.KeyText;
		case KindMode:
			return action.ModeText;
		case KindHold:
			return action.HoldText;
		case KindDouble:
			return action.WindowText;
		default:
			return "";
		}
	}

	private void PushMirrors()
	{
		if (_store == null || _syncing || _mirrors.Count == 0 || !GateOpen)
		{
			return;
		}
		bool changed = false;
		_syncing = true;
		try
		{
			for (int i = 0; i < _mirrors.Count; i++)
			{
				Mirror mirror = _mirrors[i];
				string value = MirrorValue(mirror.Action, mirror.Kind);
				if (!string.Equals(mirror.Entry.Value, value, StringComparison.Ordinal))
				{
					mirror.Entry.Value = value;
					changed = true;
				}
			}
			if (changed)
			{
				_store.Save();
			}
		}
		finally
		{
			_syncing = false;
		}
	}

	private void PushOneMirror(Mirror mirror)
	{
		if (_store == null || _syncing || !GateOpen)
		{
			return;
		}
		string value = MirrorValue(mirror.Action, mirror.Kind);
		if (string.Equals(mirror.Entry.Value, value, StringComparison.Ordinal))
		{
			return;
		}
		bool previous = _syncing;
		_syncing = true;
		try
		{
			mirror.Entry.Value = value;
			_store.Save();
		}
		finally
		{
			_syncing = previous;
		}
	}
}
