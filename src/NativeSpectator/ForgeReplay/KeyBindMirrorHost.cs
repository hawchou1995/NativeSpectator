using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Configuration;
using HawReplayUI;

namespace ForgeReplay;

// One mod key action as seen by the HawCore [按键绑定] mirror. Works for the integrated ForgeUI book
// and for the external ForgeCore 1.2.1 book: both expose the shown state on the public KeyAction
// (Id, Chord, Mode) and the same internal KeyBindBook/KeyBinds members, reached through reflection.
internal sealed class KeyBindMirrorAction : IKeyMirrorAction
{
	private static readonly Type ActionType = typeof(KeyAction);

	private static readonly Assembly UiAssembly = ActionType.Assembly;

	private static readonly Type? BindsType = UiAssembly.GetType("HawReplayUI.KeyBinds", throwOnError: false);

	private static readonly FieldInfo? BookField = BindsType?.GetField("Book", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

	private static readonly MethodInfo? KnownMethod = BindsType?.GetMethod("Known", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(string) }, null);

	private static readonly MethodInfo? SaveMethod = BindsType?.GetMethod("Save", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, Type.EmptyTypes, null);

	private static readonly MethodInfo? SetStaticMethod = BindsType?.GetMethod("Set", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(int), typeof(KeyChord) }, null);

	private static readonly MethodInfo? SetModeStaticMethod = BindsType?.GetMethod("SetMode", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(int), typeof(KeyMode) }, null);

	private readonly KeyAction _action;

	internal KeyBindMirrorAction(KeyAction action)
	{
		_action = action;
	}

	public string Id => _action.Id;

	public string KeyText => _action.Chord.ToString();

	public string ModeText => _action.Mode.ToString();

	public string HoldText => Format(HoldOf());

	public string WindowText => Format(WindowOf());

	internal static void Save()
	{
		try
		{
			SaveMethod?.Invoke(null, null);
		}
		catch
		{
		}
	}

	public bool TrySetKey(string value, out bool changed)
	{
		changed = false;
		try
		{
			if (!TryIndex(out int index))
			{
				return false;
			}
			if (!KeyChord.TryParse(value, KnownLookup(), out KeyChord chord, out string? _))
			{
				return false;
			}
			if (chord == _action.Chord)
			{
				return true;
			}
			if (SetStaticMethod == null)
			{
				return false;
			}
			SetStaticMethod.Invoke(null, new object[] { index, chord });
			changed = true;
			return true;
		}
		catch
		{
			return false;
		}
	}

	public bool TrySetMode(string value, out bool changed)
	{
		changed = false;
		try
		{
			if (!TryIndex(out int index))
			{
				return false;
			}
			if (!Enum.TryParse<KeyMode>(value, ignoreCase: true, out KeyMode mode) || !Enum.IsDefined(typeof(KeyMode), mode))
			{
				return false;
			}
			if (mode == _action.Mode)
			{
				return true;
			}
			if (SetModeStaticMethod == null)
			{
				return false;
			}
			object? result = SetModeStaticMethod.Invoke(null, new object[] { index, mode });
			// void SetMode (official ForgeCore 1.2.0/1.2.1) has no return value: read the real
			// mode back from the action and confirm it. bool SetMode keeps its contract, and the
			// read-back still guards against an accepted call that changed nothing.
			string? actualMode = null;
			try
			{
				actualMode = _action.Mode.ToString();
			}
			catch
			{
				actualMode = null;
			}
			if (!RecordingPolicy.ConfirmsModeApplication(SetModeStaticMethod.ReturnType, result, actualMode, mode.ToString()))
			{
				return false;
			}
			changed = true;
			return true;
		}
		catch
		{
			return false;
		}
	}

	public bool TrySetHold(string value, out bool changed)
	{
		changed = false;
		try
		{
			if (!TryIndex(out int index))
			{
				return false;
			}
			if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds)
				|| !(seconds >= Range("MinHold", 0.1f) && seconds <= Range("MaxHold", 1f)))
			{
				return false;
			}
			float current = HoldOf();
			if (Math.Abs(seconds - current) < 0.001f)
			{
				return true;
			}
			InvokeBook("SetHold", index, seconds);
			Save();
			changed = true;
			return true;
		}
		catch
		{
			return false;
		}
	}

	public bool TrySetWindow(string value, out bool changed)
	{
		changed = false;
		try
		{
			if (!TryIndex(out int index))
			{
				return false;
			}
			if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds)
				|| !(seconds >= Range("MinWindow", 0.1f) && seconds <= Range("MaxWindow", 0.6f)))
			{
				return false;
			}
			float current = WindowOf();
			if (Math.Abs(seconds - current) < 0.001f)
			{
				return true;
			}
			InvokeBook("SetWindow", index, seconds);
			Save();
			changed = true;
			return true;
		}
		catch
		{
			return false;
		}
	}

	private bool TryIndex(out int index)
	{
		index = -1;
		try
		{
			object? book = BookField?.GetValue(null);
			if (book == null)
			{
				return false;
			}
			MethodInfo? method = book.GetType().GetMethod("IndexOf", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(string) }, null);
			if (method == null)
			{
				return false;
			}
			object? result = method.Invoke(book, new object[] { _action.Id });
			if (!(result is int value) || value < 0)
			{
				return false;
			}
			index = value;
			return true;
		}
		catch
		{
			index = -1;
			return false;
		}
	}

	private float HoldOf()
	{
		return ReadBookFloat("HoldOf");
	}

	private float WindowOf()
	{
		return ReadBookFloat("WindowOf");
	}

	private float ReadBookFloat(string name)
	{
		try
		{
			if (!TryIndex(out int index))
			{
				return 0f;
			}
			object? book = BookField?.GetValue(null);
			MethodInfo? method = book?.GetType().GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(int) }, null);
			object? result = method?.Invoke(book, new object[] { index });
			return result is float value ? value : 0f;
		}
		catch
		{
			return 0f;
		}
	}

	private void InvokeBook(string name, int index, float seconds)
	{
		object? book = BookField?.GetValue(null);
		MethodInfo? method = book?.GetType().GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(int), typeof(float) }, null);
		method?.Invoke(book, new object[] { index, seconds });
	}

	private static float Range(string constant, float fallback)
	{
		try
		{
			FieldInfo? field = UiAssembly.GetType("HawReplayUI.KeyBindBook", throwOnError: false)?.GetField(constant, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
			object? value = field?.GetRawConstantValue();
			return value is float number ? number : fallback;
		}
		catch
		{
			return fallback;
		}
	}

	private static Func<string, string?> KnownLookup()
	{
		if (KnownMethod == null)
		{
			return _ => null;
		}
		return delegate(string name)
		{
			try
			{
				return KnownMethod.Invoke(null, new object[] { name }) as string;
			}
			catch
			{
				return null;
			}
		};
	}

	private static string Format(float seconds)
	{
		return seconds.ToString("0.###", CultureInfo.InvariantCulture);
	}
}

// Connects NativeSpectator's own key actions (core Confirm/Cancel, replay keys) to the HawCore
// global settings page. The HawCore module is opened lazily; when HawCore is absent or the process
// runs with --forge-replay-no-recording nothing is bound and no configuration is written.
internal static class KeyBindMirrorHost
{
	private sealed class Pending
	{
		internal KeyAction? Action;

		internal string ModId = "";

		internal string NameKey = "";

		internal string Fallback = "";
	}

	private static readonly List<Pending> PendingItems = new List<Pending>();

	private static readonly HashSet<string> Attached = new HashSet<string>(StringComparer.Ordinal);

	private static readonly HashSet<string> Queued = new HashSet<string>(StringComparer.Ordinal);

	private static KeyBindMirror? _mirror;

	private static readonly bool Disabled = RecordingPolicy.HasNoRecordingSwitch(Environment.GetCommandLineArgs());

	private static int _skip;

	private static int _lastVersion = -1;

	private static bool _warned;

	private static bool Ensure()
	{
		if (Disabled || !HawGlobalSettings.IsModuleGateOpen())
		{
			return false;
		}
		if (_mirror != null && _mirror.Ready)
		{
			return true;
		}
		try
		{
			ConfigFile? config = HawGlobalSettings.Open();
			if (config == null)
			{
				return false;
			}
			KeyBindMirror mirror = new KeyBindMirror(KeyBindMirrorAction.Save);
			mirror.UseStore(new ConfigMirrorStore(config));
			// Hot switch: while HawCore reports the module inactive, no validation write-back or
			// storage save runs; stored entries stay untouched and resume when re-enabled.
			mirror.UseGate(HawGlobalSettings.IsModuleGateOpen);
			_mirror = mirror;
			_lastVersion = KeyVersion();
			return true;
		}
		catch (Exception ex)
		{
			Warn(ex);
			return false;
		}
	}

	// Called by ForgeUI.KeyBinds.Add for the core actions and by ReplayKeys for the replay actions.
	// Both the integrated and the external ForgeCore builds register through the same public
	// UIKitMod.AddKeyAction, so this runs for every variant.
	internal static void Attach(KeyAction? action, string modId, string nameKey, string fallbackName)
	{
		if (Disabled || action == null)
		{
			return;
		}
		string id;
		try
		{
			id = action.Id;
		}
		catch
		{
			return;
		}
		if (string.IsNullOrEmpty(id) || Attached.Contains(id) || Queued.Contains(id))
		{
			return;
		}
		if (!Ensure())
		{
			Queued.Add(id);
			PendingItems.Add(new Pending
			{
				Action = action,
				ModId = modId ?? "",
				NameKey = nameKey ?? "",
				Fallback = fallbackName ?? ""
			});
			return;
		}
		AttachReady(action, id, modId, nameKey, fallbackName);
	}

	// Called by ForgeUI.KeyBinds.Save after the key bindings file was written (menu rebind, reset,
	// cycle...): the new effective values are pushed to the mirror entries.
	internal static void NotifySaved()
	{
		if (_mirror == null || !_mirror.Ready || !HawGlobalSettings.IsModuleGateOpen())
		{
			return;
		}
		try
		{
			_mirror.OnKeysSaved();
		}
		catch (Exception ex)
		{
			Warn(ex);
		}
	}

	internal static void Tick()
	{
		if (Disabled || !HawGlobalSettings.IsModuleGateOpen())
		{
			return;
		}
		if (_mirror == null || !_mirror.Ready)
		{
			if (_skip > 0)
			{
				_skip--;
				return;
			}
			_skip = 120;
			if (!Ensure())
			{
				return;
			}
		}
		FlushPending();
		try
		{
			int version = KeyVersion();
			if (version != _lastVersion)
			{
				_lastVersion = version;
				_mirror.OnKeysSaved();
			}
			_mirror.PollStore();
		}
		catch (Exception ex)
		{
			Warn(ex);
		}
	}

	private static void FlushPending()
	{
		if (_mirror == null || !_mirror.Ready || PendingItems.Count == 0)
		{
			return;
		}
		List<Pending> items = new List<Pending>(PendingItems);
		PendingItems.Clear();
		Queued.Clear();
		for (int i = 0; i < items.Count; i++)
		{
			Pending item = items[i];
			if (item.Action == null)
			{
				continue;
			}
			string id;
			try
			{
				id = item.Action.Id;
			}
			catch
			{
				continue;
			}
			if (!string.IsNullOrEmpty(id) && !Attached.Contains(id))
			{
				AttachReady(item.Action, id, item.ModId, item.NameKey, item.Fallback);
			}
		}
	}

	private static void AttachReady(KeyAction action, string id, string modId, string nameKey, string fallbackName)
	{
		if (_mirror == null || !_mirror.Ready)
		{
			return;
		}
		string label = Label(modId, nameKey, fallbackName);
		if (string.IsNullOrEmpty(label))
		{
			return;
		}
		try
		{
			if (_mirror.Attach(label, new KeyBindMirrorAction(action)) > 0)
			{
				Attached.Add(id);
			}
		}
		catch (Exception ex)
		{
			Warn(ex);
		}
	}

	private static string Label(string modId, string nameKey, string fallbackName)
	{
		string fallback = string.IsNullOrEmpty(fallbackName) ? nameKey : fallbackName;
		try
		{
			return HawKeyPolicy.ChineseLabel(nameKey, fallback, delegate(string key)
			{
				return UIKit.Mod(modId).Texts.TryText(key, out string text) ? text : "";
			});
		}
		catch
		{
			return HawKeyPolicy.ChineseLabel(nameKey, fallback, _ => "");
		}
	}

	private static int KeyVersion()
	{
		try
		{
			return KeyAction.Version;
		}
		catch
		{
			return -1;
		}
	}

	private static void Warn(Exception ex)
	{
		if (_warned)
		{
			return;
		}
		_warned = true;
		try
		{
			ForgeReplay.Plugin.Notice("HawCore key binding mirror: " + ex.GetType().Name + ": " + ex.Message);
		}
		catch
		{
		}
	}
}
