using System;
using CellMenu;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Player;
using UnityEngine;

namespace ForgeUI;

public static class UIKitColors
{
	private static readonly Color LevelFull = Hex(5235563);

	private static readonly Color LevelMid = Hex(16765500);

	private static readonly Color LevelEmpty = Hex(16731469);

	private static readonly Color[] Players = new Color[4]
	{
		Hex(12729147),
		Hex(3908443),
		Hex(3894210),
		Hex(12755515)
	};

	private static bool _log;

	private static bool _status;

	private static bool _mate;

	private static bool _players;

	private static bool _prompt;

	private static bool _menu;

	public static readonly Color Text = new Color(0.871f, 0.886f, 0.875f, 0.92f);

	public static readonly Color Bright = new Color(0.957f, 0.965f, 0.957f, 1f);

	public static readonly Color Dim = new Color(0.871f, 0.886f, 0.875f, 0.38f);

	public static readonly Color Accent = new Color(1f, 0.561f, 0.169f, 1f);

	public static readonly Color OnAccent = new Color(0.086f, 0.086f, 0.086f, 1f);

	public static readonly Color Slab = new Color(0.588f, 0.604f, 0.596f, 0.2f);

	public static readonly Color Line = new Color(0.871f, 0.886f, 0.875f, 0.45f);

	public static readonly Color Shade = new Color(0.039f, 0.047f, 0.051f, 0.72f);

	public static readonly Color Cockpit = new Color(0.851f, 0.949f, 0.98f, 1f);

	public static readonly Color Cyan = new Color(0.361f, 0.839f, 1f, 1f);

	public static readonly Color Orange = new Color(1f, 0.478f, 0.18f, 1f);

	public static readonly Color Amber = new Color(1f, 0.71f, 0.278f, 1f);

	public static readonly Color Red = new Color(1f, 0.231f, 0.231f, 1f);

	public static readonly Color Teal = new Color(0.31f, 0.541f, 0.58f, 1f);

	public static readonly Color Plate = new Color(0.031f, 0.075f, 0.102f, 1f);

	public static Color GameText { get; private set; } = Hex(12116730);

	public static Color Highlight { get; private set; } = Hex(15246140);

	public static Color Downed { get; private set; } = Hex(14829649);

	public static Color Grabbed { get; private set; } = new Color(0.98f, 0.78f, 0.25f, 1f);

	public static Color HealthGood { get; private set; } = Hex(12116730);

	public static Color HealthBad { get; private set; } = Hex(14829649);

	public static Color Infection { get; private set; } = new Color(0.62f, 0.42f, 0.95f, 1f);

	public static Color MenuText { get; private set; } = Hex(12116730);

	public static Color MenuOver { get; private set; } = Hex(16777215);

	public static Color Warn { get; private set; } = new Color(0.98f, 0.78f, 0.25f, 1f);

	public static Color Alert { get; private set; } = Hex(14829649);

	public static Color Good { get; private set; } = new Color(0.5f, 0.86f, 0.5f, 1f);

	public static Color Level(float share)
	{
		share = Mathf.Clamp01(share);
		if (!(share >= 0.5f))
		{
			return Color.Lerp(LevelEmpty, LevelMid, share * 2f);
		}
		return Color.Lerp(LevelMid, LevelFull, (share - 0.5f) * 2f);
	}

	public static string Tint(string text, Color colour)
	{
		return "<color=#" + ColorUtility.ToHtmlStringRGBA(colour) + ">" + text + "</color>";
	}

	public static void Refresh()
	{
		if (!_log)
		{
			_log = Read("the chat log line", delegate
			{
				PUI_GameEventLog_Item pUI_GameEventLog_Item = GuiManager.PlayerLayer?.m_gameEventLog?.m_logItemPrefab?.GetComponent<PUI_GameEventLog_Item>();
				if (pUI_GameEventLog_Item == null)
				{
					return false;
				}
				GameText = Opaque(pUI_GameEventLog_Item.m_colorGameEvent);
				Alert = Opaque(pUI_GameEventLog_Item.m_colorAlert);
				Good = Opaque(pUI_GameEventLog_Item.m_colorPositivePop);
				return true;
			});
		}
		if (!_status)
		{
			_status = Read("the player status", delegate
			{
				PUI_LocalPlayerStatus pUI_LocalPlayerStatus = GuiManager.PlayerLayer?.m_playerStatus;
				if (pUI_LocalPlayerStatus == null)
				{
					return false;
				}
				HealthGood = Opaque(pUI_LocalPlayerStatus.m_healthGood);
				HealthBad = Opaque(pUI_LocalPlayerStatus.m_healthBad);
				Infection = Opaque(pUI_LocalPlayerStatus.m_infectionHigh);
				return true;
			});
		}
		if (!_mate)
		{
			_mate = Read("a teammate status item", delegate
			{
				Transform transform = GuiManager.PlayerLayer?.Root;
				Il2CppArrayBase<PUI_TeammateStatusItem> il2CppArrayBase = ((transform == null) ? null : transform.GetComponentsInChildren<PUI_TeammateStatusItem>(includeInactive: true));
				PUI_TeammateStatusItem pUI_TeammateStatusItem = ((il2CppArrayBase != null && il2CppArrayBase.Length > 0) ? il2CppArrayBase[0] : PlayerGuiLayer.s_teammate);
				if (pUI_TeammateStatusItem == null)
				{
					return false;
				}
				Downed = Opaque(pUI_TeammateStatusItem.m_noticeDowned);
				Grabbed = Opaque(pUI_TeammateStatusItem.m_noticeGrabbed);
				Warn = Opaque(pUI_TeammateStatusItem.m_noticeAmmoLow);
				return true;
			});
		}
		ReadPlayers();
		if (!_prompt)
		{
			_prompt = Read("the interaction prompt", delegate
			{
				PUI_InteractionPrompt pUI_InteractionPrompt = GuiManager.InteractionLayer?.m_interactPrompt;
				if (pUI_InteractionPrompt == null)
				{
					return false;
				}
				Highlight = Opaque(pUI_InteractionPrompt.m_colorButtonPrompt);
				return true;
			});
		}
		if (_menu)
		{
			return;
		}
		_menu = Read("the settings page", delegate
		{
			CM_PageBase cM_PageBase = GuiManager.MainMenuLayer?.GetPage(eCM_MenuPage.CMP_SETTINGS);
			if (cM_PageBase == null)
			{
				return false;
			}
			CM_Item cM_Item = null;
			foreach (CM_Item componentsInChild in cM_PageBase.GetComponentsInChildren<CM_Item>(includeInactive: true))
			{
				if (!componentsInChild.gameObject.name.StartsWith("ForgeUI.", StringComparison.Ordinal) && componentsInChild.m_textColorOrg != null && componentsInChild.m_textColorOrg.Length > 0 && componentsInChild.m_textColorOver != null && componentsInChild.m_textColorOver.Length > 0)
				{
					cM_Item = componentsInChild;
					break;
				}
			}
			if (cM_Item == null)
			{
				return false;
			}
			MenuText = Opaque(cM_Item.m_textColorOrg[0]);
			MenuOver = Opaque(cM_Item.m_textColorOver[0]);
			return true;
		});
	}

	internal static Color Player(int slot)
	{
		ReadPlayers();
		return Players[slot & 3];
	}

	private static void ReadPlayers()
	{
		if (_players)
		{
			return;
		}
		_players = Read("the player colours", delegate
		{
			if (PlayerManager.Current == null)
			{
				return false;
			}
			for (int i = 0; i < 4; i++)
			{
				Players[i] = Opaque(PlayerManager.GetStaticPlayerColor(i));
			}
			return true;
		});
	}

	private static bool Read(string what, Func<bool> read)
	{
		try
		{
			return read();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-reading-games-colours-from-failed-screenshot", "Reading the game's colours from " + what + " failed; the screenshot values stay: " + ex.Message);
			return true;
		}
	}

	private static Color Opaque(Color c)
	{
		return new Color(c.r, c.g, c.b, 1f);
	}

	private static Color Hex(int rgb)
	{
		return new Color((float)((rgb >> 16) & 0xFF) / 255f, (float)((rgb >> 8) & 0xFF) / 255f, (float)(rgb & 0xFF) / 255f, 1f);
	}

	public static Color Of(NoticeTone tone)
	{
		return tone switch
		{
			NoticeTone.Good => Good,
			NoticeTone.Warn => Warn,
			NoticeTone.Alert => Alert,
			_ => Accent,
		};
	}

	public static Color Of(MeterTone tone, Color normal)
	{
		return tone switch
		{
			MeterTone.Warn => Warn,
			MeterTone.Critical => Alert,
			_ => normal,
		};
	}

	public static Color Tone(MeterTone tone, Color normal)
	{
		return tone switch
		{
			MeterTone.Warn => Amber,
			MeterTone.Critical => Red,
			_ => normal,
		};
	}

	public static Color Faded(Color colour, float alpha)
	{
		return new Color(colour.r, colour.g, colour.b, colour.a * alpha);
	}

	public static Color Readable(Color colour, float luminance = 0.35f)
	{
		if (Luminance(colour) >= luminance)
		{
			return colour;
		}
		float num = Math.Max(colour.r, Math.Max(colour.g, colour.b));
		if (num > 0f)
		{
			Color color = Scale(colour, 1f / num);
			if (Luminance(color) >= luminance)
			{
				float num2 = 1f;
				float num3 = 1f / num;
				for (int i = 0; i < 12; i++)
				{
					float num4 = (num2 + num3) / 2f;
					if (Luminance(Scale(colour, num4)) >= luminance)
					{
						num3 = num4;
					}
					else
					{
						num2 = num4;
					}
				}
				return Scale(colour, num3);
			}
			colour = color;
		}
		float num5 = 0f;
		float num6 = 1f;
		for (int j = 0; j < 12; j++)
		{
			float num7 = (num5 + num6) / 2f;
			if (Luminance(Mix(colour, num7)) >= luminance)
			{
				num6 = num7;
			}
			else
			{
				num5 = num7;
			}
		}
		return Mix(colour, num6);
	}

	private static Color Scale(Color colour, float by)
	{
		return new Color(Math.Min(1f, colour.r * by), Math.Min(1f, colour.g * by), Math.Min(1f, colour.b * by), colour.a);
	}

	private static Color Mix(Color colour, float toWhite)
	{
		return new Color(colour.r + (1f - colour.r) * toWhite, colour.g + (1f - colour.g) * toWhite, colour.b + (1f - colour.b) * toWhite, colour.a);
	}

	public static float Luminance(Color colour)
	{
		return 0.2126f * Linear(colour.r) + 0.7152f * Linear(colour.g) + 0.0722f * Linear(colour.b);
	}

	private static float Linear(float c)
	{
		if (!(c <= 0.04045f))
		{
			return MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
		}
		return c / 12.92f;
	}
}
