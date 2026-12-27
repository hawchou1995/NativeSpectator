using System;
using System.Collections.Generic;
using HawReplayUI;
using UnityEngine;

namespace ForgeReplay;

internal static class ReplayKeys
{
	internal const string Context = "replay";

	internal static KeyAction? CameraNext;

	internal static KeyAction? CameraNextKey;

	internal static KeyAction? PlayerNext;

	internal static KeyAction? PlayerPrevious;

	internal static KeyAction? PlayerNextKey;

	internal static KeyAction? PlayerPreviousKey;

	internal static KeyAction? Auto;

	internal static KeyAction? Free;

	internal static KeyAction? Above;

	internal static KeyAction? Reset;

	internal static KeyAction? Play;

	internal static KeyAction? Back;

	internal static KeyAction? Forward;

	internal static KeyAction? Rewind;

	internal static KeyAction? FastForward;

	internal static KeyAction? Close;

	internal static KeyAction? PreviousMark;

	internal static KeyAction? NextMark;

	internal static KeyAction? MarkBack;

	internal static KeyAction? MarkForward;

	internal static KeyAction? Faster;

	internal static KeyAction? Slower;

	internal static KeyAction? FrameBack;

	internal static KeyAction? FrameForward;

	internal static KeyAction? ToStart;

	internal static KeyAction? ToEnd;

	internal static KeyAction? Scores;

	internal static KeyAction? Chat;

	internal static KeyAction? Help;

	internal static KeyAction? HideUi;

	internal static KeyAction? Rise;

	internal static KeyAction? Sink;

	internal static KeyAction? Fast;

	internal static KeyAction? Enemy;

	internal static KeyAction? PathMark;

	internal static KeyAction? PathClear;

	internal static KeyAction? PathPlay;

	internal static readonly KeyAction?[] Watch = new KeyAction[4];

	private static readonly Dictionary<KeyAction, (string Key, KeyCode Code)> Codes = new Dictionary<KeyAction, (string, KeyCode)>();

	internal static void Load(UIKitMod ui)
	{
		UIKitMod ui2 = ui;
		CameraNext = Add("CameraNext", "Mouse0");
		CameraNextKey = Add("CameraNextKey", "V");
		PlayerNext = Add("PlayerNext", "Mouse1");
		PlayerPrevious = Add("PlayerPrevious", "Shift+Mouse1");
		PlayerPreviousKey = Add("PlayerPreviousKey", "LeftBracket");
		PlayerNextKey = Add("PlayerNextKey", "RightBracket");
		for (int i = 0; i < 4; i++)
		{
			Watch[i] = Add("Watch" + (i + 1), "Alpha" + (i + 1));
		}
		Auto = Add("Auto", "Alpha0");
		Free = Add("Free", "F");
		Above = Add("Above", "T");
		Reset = Add("Reset", "Mouse2");
		Play = Add("Play", "Space");
		Back = Add("Back", "LeftArrow", KeyMode.Tap);
		Forward = Add("Forward", "RightArrow", KeyMode.Tap);
		Rewind = Add("Rewind", "LeftArrow", KeyMode.Hold);
		FastForward = Add("FastForward", "RightArrow", KeyMode.Hold);
		PreviousMark = Add("PreviousMark", "Shift+LeftArrow");
		NextMark = Add("NextMark", "Shift+RightArrow");
		MarkBack = Add("MarkBack", "Mouse3");
		MarkForward = Add("MarkForward", "Mouse4");
		Faster = Add("Faster", "UpArrow");
		Slower = Add("Slower", "DownArrow");
		FrameBack = Add("FrameBack", "Comma");
		FrameForward = Add("FrameForward", "Period");
		ToStart = Add("ToStart", "Home");
		ToEnd = Add("ToEnd", "End");
		Scores = Add("Scores", "Tab");
		Chat = Add("Chat", "Return");
		Help = Add("Help", "Slash");
		HideUi = Add("HideUi", "F1");
		Rise = Add("Rise", "E");
		Sink = Add("Sink", "Q");
		Fast = Add("Fast", "LeftShift");
		Enemy = Add("Enemy", "G");
		PathMark = Add("PathMark", "K");
		PathClear = Add("PathClear", "Shift+K");
		PathPlay = Add("PathPlay", "L");
		Close = Add("Close", "Escape");
		ui2.TakeGameInput("replay");
		KeyAction? Add(string name, string key, KeyMode mode = KeyMode.Press)
		{
			string nameKey = "keys." + name.ToLowerInvariant();
			KeyAction? action = ui2.AddKeyAction(name, nameKey, "keys.group", key, mode, "replay");
			KeyBindMirrorHost.Attach(action, ui2.Id, nameKey, name);
			return action;
		}
	}

	internal static bool Pressed(KeyAction? action)
	{
		return action?.Pressed ?? false;
	}

	internal static bool Held(KeyAction? action)
	{
		return action?.Held ?? false;
	}

	internal static bool Released(KeyAction? action)
	{
		return action?.Released ?? false;
	}

	internal static bool HeldAnyModifiers(KeyAction? action)
	{
		if (action == null)
		{
			return false;
		}
		if (action.Held)
		{
			return true;
		}
		string key = action.Chord.Key;
		if (!Codes.TryGetValue(action, out (string, KeyCode) value) || (object)value.Item1 != key)
		{
			value = (key, Enum.TryParse<KeyCode>(key, out var result) ? result : KeyCode.None);
			Codes[action] = value;
		}
		if (value.Item2 != 0)
		{
			return UnityEngine.Input.GetKey(value.Item2);
		}
		return false;
	}

	internal static string Name(KeyAction? action)
	{
		return action?.Name ?? "";
	}
}
