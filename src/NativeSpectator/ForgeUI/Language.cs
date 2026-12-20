using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using ForgeCore;
using Localization;

namespace ForgeUI;

internal static class Language
{
	internal const string Auto = "Auto";

	private const float GameInterval = 0.25f;

	private static ConfigEntry<string>? _setting;

	private static float _nextGameRead;

	private static bool _gameUnreadable;

	private static bool _waitingForGame;

	internal static void Bind()
	{
		_setting = Settings.Bind("HawChow.NativeSpectator.Core", "Language", "Language", "Auto", "The language of the texts mods show through ForgeUI: Auto follows the game's language; or a language code such as zh or en. A language a mod has no file for shows its English texts.");
		_setting.SettingChanged += delegate
		{
			Apply();
		};
		GameEvents.LanguageChanged += Apply;
		UITexts.Changed += UIKit.LanguageSwitched;
		_waitingForGame = true;
	}

	internal static void Update()
	{
		if (_waitingForGame)
		{
			float unscaledTime = Frame.UnscaledTime;
			if (!(unscaledTime < _nextGameRead))
			{
				_nextGameRead = unscaledTime + 0.25f;
				Apply();
			}
		}
	}

	private static void Apply()
	{
		if (_setting == null)
		{
			return;
		}
		_waitingForGame = false;
		string text = UITexts.Normalize(_setting.Value);
		string text2;
		if (text.Length != 0 && text != "auto")
		{
			text2 = text;
		}
		else
		{
			if (!TryGameLanguage(out string name))
			{
				_waitingForGame = !_gameUnreadable;
				return;
			}
			text2 = UITexts.GameLanguageCode(name);
			if (text2 == null)
			{
				return;
			}
		}
		UITexts.SetLanguage(text2);
	}

	private static bool TryGameLanguage(out string name)
	{
		name = "";
		try
		{
			ITextLocalizationService textLocalizationService = Text.TextLocalizationService;
			if (textLocalizationService == null)
			{
				return false;
			}
			name = textLocalizationService.CurrentLanguage.ToString();
			return true;
		}
		catch (Exception ex)
		{
			if (!_gameUnreadable)
			{
				Plugin.Error("ui-games-language-could-not-be-read", "The game's language could not be read; texts stay " + UITexts.Language + ": " + ex);
			}
			_gameUnreadable = true;
			return false;
		}
	}

	internal static UITexts ForPlugin(string modId)
	{
		string modId2 = modId;
		string text = null;
		if (modId2 == "HawChow.NativeSpectator.Core")
		{
			text = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "lang");
		}
		else if (modId2 == "NAinfini.ForgeReplay")
		{
			text = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "ReplayLang");
		}
		else
		{
			IL2CPPChainloader instance = IL2CPPChainloader.Instance;
			if (instance != null && instance.Plugins.TryGetValue(modId2, out var value) && !string.IsNullOrEmpty(value.Location))
			{
				text = Path.Combine(Path.GetDirectoryName(value.Location), "lang");
			}
		}
		if (text == null)
		{
			return new UITexts(modId2, delegate
			{
				Plugin.Error("ui-no-loaded-plugin-has-this-id", modId2 + ": no loaded plugin has this ID, so its language files cannot be found; texts show their keys. Pass your plugin GUID to UIKit.Mod.");
				return Array.Empty<KeyValuePair<string, string>>();
			}, delegate(string message)
			{
				Plugin.Error("ui-language-file-problem", message);
			});
		}
		return InFolder(modId2 + " (" + Shown(text) + ")", text);
	}

	internal static UITexts InFolder(string owner, string folder)
	{
		string folder2 = folder;
		string owner2 = owner;
		return new UITexts(owner2, delegate
		{
			List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
			if (!Directory.Exists(folder2))
			{
				return list;
			}
			string[] files = Directory.GetFiles(folder2, "*.forge");
			Array.Sort(files, (IComparer<string>?)StringComparer.Ordinal);
			string[] array = files;
			foreach (string path in array)
			{
				try
				{
					list.Add(new KeyValuePair<string, string>(Path.GetFileName(path), File.ReadAllText(path)));
				}
				catch (Exception ex)
				{
					Plugin.Error("ui-could-not-be-read", owner2 + ": " + Path.GetFileName(path) + " could not be read: " + ex);
				}
			}
			return list;
		}, delegate(string message)
		{
			Plugin.Error("ui-language-file-problem", message);
		});
	}

	private static string Shown(string path)
	{
		string relativePath = Path.GetRelativePath(Paths.BepInExRootPath, path);
		if (!relativePath.StartsWith("..", StringComparison.Ordinal))
		{
			return PosixPath.ToPosix(relativePath);
		}
		return path;
	}
}
