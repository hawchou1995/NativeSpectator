using System;
using ForgeCore;
using HarmonyLib;

namespace ForgeUI;

public sealed class GameSubtitles
{
	[PatchGroup(PatchGroup.Subtitles)]
	[HarmonyPatch(typeof(PUI_Subtitles), "ShowSingleLineSubtitle")]
	private static class Single
	{
		private static void Postfix(PUI_Subtitles __instance, string text, float duration)
		{
			UIKit.Subtitles.Show(__instance, text, duration, 1);
		}
	}

	[PatchGroup(PatchGroup.Subtitles)]
	[HarmonyPatch(typeof(PUI_Subtitles), "ShowMultiLineSubtitle")]
	private static class Multi
	{
		private static void Postfix(PUI_Subtitles __instance, string text, float duration)
		{
			UIKit.Subtitles.Show(__instance, text, duration, LineCount(text));
		}
	}

	public bool Visible
	{
		get
		{
			if (Text.Length > 0)
			{
				return Frame.GameTime < Until;
			}
			return false;
		}
	}

	public string Speaker { get; private set; } = "";

	public string Text { get; private set; } = "";

	public float Until { get; private set; }

	public int Version { get; private set; }

	public event Action? Changed;

	internal GameSubtitles()
	{
	}

	private void Show(PUI_Subtitles subtitles, string text, float seconds, int lines)
	{
		if (text == null)
		{
			text = "";
		}
		string text2 = "";
		try
		{
			text2 = ((subtitles.m_header != null) ? (subtitles.m_header.text ?? "") : "");
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-subtitle-speaker-could-not-be-read", "The subtitle speaker could not be read: " + ex);
		}
		Until = Frame.GameTime + Math.Max(0.5f, seconds) * (float)Math.Max(1, lines);
		if (Text == text && Speaker == text2)
		{
			return;
		}
		Text = text;
		Speaker = text2;
		Version++;
		try
		{
			this.Changed?.Invoke();
		}
		catch (Exception ex2)
		{
			Plugin.Error("ui-subtitles-listener-failed", "A subtitles listener failed: " + ex2);
		}
	}

	private static int LineCount(string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return 1;
		}
		int num = 1;
		for (int i = 0; i < text.Length; i++)
		{
			if (text[i] == '\n')
			{
				num++;
			}
		}
		return num;
	}
}
