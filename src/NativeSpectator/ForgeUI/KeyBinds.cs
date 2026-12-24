using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

internal static class KeyBinds
{
	internal static readonly KeyBindBook Book = new KeyBindBook(Known);

	internal static readonly List<KeyAction> Actions = new List<KeyAction>();

	internal static readonly KeyCapture Capture = new KeyCapture();

	private static string? _path;

	private static int _frame = -1;

	private static int _codesVersion = -1;

	private static KeyCode[] _candidates = Array.Empty<KeyCode>();

	private static readonly KeyCode[] Modifiers = new KeyCode[7]
	{
		KeyCode.LeftControl,
		KeyCode.RightControl,
		KeyCode.LeftShift,
		KeyCode.RightShift,
		KeyCode.LeftAlt,
		KeyCode.RightAlt,
		KeyCode.AltGr
	};

	private static ConfigEntry<float>? _longPress;

	private static ConfigEntry<float>? _doublePress;

	private static float LongPress => Math.Clamp(_longPress?.Value ?? 0.25f, 0.1f, 1f);

	private static float DoublePress => Math.Clamp(_doublePress?.Value ?? 0.3f, 0.1f, 0.6f);

	internal static string? Known(string name)
	{
		if (!Enum.TryParse<KeyCode>(name, ignoreCase: true, out var result) || !Enum.IsDefined(typeof(KeyCode), result) || result == KeyCode.None)
		{
			return null;
		}
		string text = result.ToString();
		if (!text.StartsWith("Joystick", StringComparison.Ordinal))
		{
			return text;
		}
		return null;
	}

	internal static void Load(string configFolder)
	{
		_longPress = Settings.Bind("HawChow.NativeSpectator.Core", "Keys", "LongPressSeconds", 0.25f, "How long a key must be held to count as a long press (Hold), in seconds, 0.1 to 1, for every action without its own time in the key settings; a shorter press is a tap (Tap) and goes to the game's own action on that key when the Forge action does not take taps.");
		Book.DefaultHold = LongPress;
		_doublePress = Settings.Bind("HawChow.NativeSpectator.Core", "Keys", "DoublePressSeconds", 0.3f, "How far apart the two presses of a double press (Double) may be, in seconds, 0.1 to 0.6, for every action without its own time in the key settings.");
		Book.DefaultWindow = DoublePress;
		_path = ResolveKeysPath(configFolder);
		if (!File.Exists(_path))
		{
			return;
		}
		try
		{
			List<string> list = new List<string>();
			Book.Load(File.ReadAllText(_path), list);
			foreach (string item in list)
			{
				Plugin.Error("ui-key-bindings-file-that-line-ignored", "Key bindings file " + _path + ": " + item + "; that line is ignored.");
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-key-bindings-file", "Key bindings file " + _path + " could not be read; every action uses its default key: " + ex);
		}
	}


	private static string ResolveKeysPath(string configFolder)
	{
		string legacyPath = Path.Combine(configFolder, "HawChow.NativeSpectator.Core.keys.cfg");
		string path = ForgeReplay.HawKeyPolicy.ChooseKeysPath(HawKeysRoot(), legacyPath);
		try
		{
			if (ForgeReplay.HawKeyPolicy.ShouldMigrate(path, legacyPath))
			{
				string? directory = Path.GetDirectoryName(path);
				if (!string.IsNullOrEmpty(directory))
				{
					Directory.CreateDirectory(directory);
				}
				File.Copy(legacyPath, path);
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-key-bindings-file", "Key bindings file " + legacyPath + " could not be migrated to " + path + "; the old file is kept: " + ex);
			return legacyPath;
		}
		return path;
	}

	// HawCore exposes the shared per-user root; without HawCore the old profile file is used.
	private static string? HawKeysRoot()
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		for (int i = 0; i < assemblies.Length; i++)
		{
			try
			{
				Type? settings = assemblies[i].GetType("HawCore.HawSettings", throwOnError: false);
				if (settings != null && settings.IsClass && settings.IsAbstract && settings.IsSealed)
				{
					string? root = settings.GetProperty("Root", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as string;
					if (!string.IsNullOrEmpty(root))
					{
						return root;
					}
				}
			}
			catch
			{
			}
		}
		return null;
	}
	private static void Save()
	{
		if (_path == null)
		{
			return;
		}
		try
		{
			Store.WriteText(_path, Book.Save());
			ForgeReplay.KeyBindMirrorHost.NotifySaved();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-key-bindings-could-not-be-saved", "Key bindings could not be saved to " + _path + ": " + ex);
		}
	}

	internal static KeyAction? Add(UIKitMod mod, string name, string nameKey, string groupKey, string defaultKey, KeyMode mode, string context, KeyModes allowed)
	{
		PatchGroups.Ensure(PatchGroup.Settings);
		string problem;
		int num = Book.Register(mod.Id, name, nameKey, groupKey, defaultKey, mode, allowed, context, out problem);
		if (num < 0)
		{
			Plugin.Error("ui-key-action-not-added", mod.Id + ": key action not added: " + problem + ".");
			return null;
		}
		KeyAction keyAction = new KeyAction(mod, num);
		Actions.Add(keyAction);
		if (mod.Id == "HawChow.NativeSpectator.Core")
		{
			ForgeReplay.KeyBindMirrorHost.Attach(keyAction, mod.Id, nameKey, name);
		}
		return keyAction;
	}

	internal static void Set(int index, KeyChord chord)
	{
		KeyBindBook.Entry entry = Book[index];
		if (!(chord == entry.Effective))
		{
			Book.Set(index, chord);
			Save();
		}
	}

	internal static void SetMode(int index, KeyMode mode)
	{
		if (mode != Book[index].Mode && Book.SetMode(index, mode))
		{
			Save();
		}
	}

	internal static void CycleHold(int index)
	{
		Book.SetHold(index, Book.NextHold(index));
		Save();
	}

	internal static void CycleWindow(int index)
	{
		Book.SetWindow(index, Book.NextWindow(index));
		Save();
	}

	internal static void ToggleWithGame(int index)
	{
		Book.SetWithGame(index, !Book[index].WithGame);
		Save();
	}

	internal static void ResetAll()
	{
		bool flag = false;
		for (int i = 0; i < Book.Count; i++)
		{
			flag |= Book[i].Custom.HasValue || Book[i].CustomMode.HasValue || Book[i].CustomHold.HasValue || Book[i].CustomWindow.HasValue || Book[i].WithGame;
		}
		if (flag)
		{
			Book.ResetAll();
			Save();
		}
	}

	internal static void Sync()
	{
		int frameCount = Time.frameCount;
		if (frameCount == _frame)
		{
			return;
		}
		_frame = frameCount;
		float doublePress = DoublePress;
		if (doublePress != Book.DefaultWindow)
		{
			Book.DefaultWindow = doublePress;
			_codesVersion = -1;
		}
		if (_codesVersion != Book.Version)
		{
			Codes();
		}
		if (Actions.Count == 0)
		{
			return;
		}
		bool active = Capture.Active;
		KeyMods keyMods = ((!active) ? HeldMods() : KeyMods.None);
		float unscaledTime = Frame.UnscaledTime;
		Book.DefaultHold = LongPress;
		for (int i = 0; i < Actions.Count; i++)
		{
			KeyAction keyAction = Actions[i];
			KeyMode mode = Book[keyAction.Index].Mode;
			float seconds = Book.TimeOf(keyAction.Index);
			if (keyAction.Driven)
			{
				keyAction.Pulse.Step(keyAction.DrivenDown(), mode, unscaledTime, seconds, keyAction.TapWait);
				continue;
			}
			if (active || keyAction.Code == 0)
			{
				keyAction.Pulse.Step(down: false, mode, unscaledTime, seconds, keyAction.TapWait);
				continue;
			}
			bool down = UnityEngine.Input.GetKey((KeyCode)keyAction.Code) && ((uint)keyMods & (uint)(~keyAction.OwnMod)) == (uint)Book[keyAction.Index].Effective.Mods;
			keyAction.Pulse.Step(down, mode, unscaledTime, seconds, keyAction.TapWait);
		}
	}

	internal static void Update()
	{
		Sync();
		KeyHandBack.Update();
	}

	private static KeyMods HeldMods()
	{
		KeyMods keyMods = KeyMods.None;
		if (UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl))
		{
			keyMods |= KeyMods.Ctrl;
		}
		if (UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift))
		{
			keyMods |= KeyMods.Shift;
		}
		if (UnityEngine.Input.GetKey(KeyCode.LeftAlt) || UnityEngine.Input.GetKey(KeyCode.RightAlt) || UnityEngine.Input.GetKey(KeyCode.AltGr))
		{
			keyMods |= KeyMods.Alt;
		}
		return keyMods;
	}

	private static void Codes()
	{
		_codesVersion = Book.Version;
		foreach (KeyAction action in Actions)
		{
			KeyChord effective = Book[action.Index].Effective;
			action.Code = (int)((!effective.IsNone && Enum.TryParse<KeyCode>(effective.Key, out var result)) ? result : KeyCode.None);
			action.OwnMod = (int)KeyChords.ModOf(effective.Key);
			action.TapWait = Book.TapWait(action.Index);
			action.Pulse.Drop();
		}
	}

	internal static string NameOf(KeyAction action)
	{
		string language = UITexts.Language;
		if (action.ShownName != null && action.ShownVersion == Book.Version && action.ShownLanguage == language)
		{
			return action.ShownName;
		}
		action.ShownVersion = Book.Version;
		action.ShownLanguage = language;
		return action.ShownName = Display(Book[action.Index].Effective);
	}

	internal static string Display(KeyChord chord)
	{
		if (chord.IsNone)
		{
			return UIKit.Mod("HawChow.NativeSpectator.Core").Text("keys.none");
		}
		string text = "";
		if ((chord.Mods & KeyMods.Ctrl) != 0)
		{
			text += "Ctrl+";
		}
		if ((chord.Mods & KeyMods.Shift) != 0)
		{
			text += "Shift+";
		}
		if ((chord.Mods & KeyMods.Alt) != 0)
		{
			text += "Alt+";
		}
		KeyCode result;
		return text + (Enum.TryParse<KeyCode>(chord.Key, out result) ? UIKitKeys.Name(result) : chord.Key);
	}

	internal static void BeginCapture()
	{
		if (_candidates.Length == 0)
		{
			_candidates = Candidates();
		}
		Capture.Begin();
		for (int i = 0; i < Actions.Count; i++)
		{
			Actions[i].Pulse.Drop();
		}
	}

	internal static KeyCapture.Result StepCapture()
	{
		string down = null;
		string text = null;
		string text2 = null;
		KeyCode[] candidates;
		if (UnityEngine.Input.anyKeyDown)
		{
			candidates = _candidates;
			for (int i = 0; i < candidates.Length; i++)
			{
				KeyCode key = candidates[i];
				if (UnityEngine.Input.GetKeyDown(key))
				{
					down = key.ToString();
					break;
				}
			}
		}
		candidates = Modifiers;
		for (int i = 0; i < candidates.Length; i++)
		{
			KeyCode key2 = candidates[i];
			if (text == null && UnityEngine.Input.GetKeyDown(key2))
			{
				text = key2.ToString();
			}
			if (text2 == null && UnityEngine.Input.GetKeyUp(key2))
			{
				text2 = key2.ToString();
			}
		}
		return Capture.Step(UnityEngine.Input.anyKey, down, text, text2, HeldMods());
	}

	private static KeyCode[] Candidates()
	{
		List<KeyCode> list = new List<KeyCode>();
		foreach (KeyCode value in Enum.GetValues(typeof(KeyCode)))
		{
			if (value != 0 && Array.IndexOf(Modifiers, value) < 0 && !value.ToString().StartsWith("Joystick", StringComparison.Ordinal) && !list.Contains(value))
			{
				list.Add(value);
			}
		}
		return list.ToArray();
	}
}
