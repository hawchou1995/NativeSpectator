using System;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TenCC.Utils;
using UnityEngine;

namespace ForgeUI;

public sealed class GameInteraction
{
	[PatchGroup(PatchGroup.Interaction)]
	[HarmonyPatch(typeof(PUI_InteractionPrompt), "SetPrompt", new Type[]
	{
		typeof(string),
		typeof(string)
	})]
	private static class PromptText
	{
		private static void Postfix(PUI_InteractionPrompt __instance, string header, string button)
		{
			UIKit.Interaction.Prompt(__instance, header ?? "", button ?? "");
		}
	}

	[PatchGroup(PatchGroup.Interaction)]
	[HarmonyPatch(typeof(PUI_InteractionPrompt), "SetMessage", new Type[] { typeof(string) })]
	private static class MessageString
	{
		private static void Postfix(PUI_InteractionPrompt __instance, string message)
		{
			GameInteraction interaction = UIKit.Interaction;
			interaction.Find();
			if (__instance.Pointer == interaction._messagePointer)
			{
				interaction.MessageText(message ?? "");
			}
		}
	}

	[PatchGroup(PatchGroup.Interaction)]
	[HarmonyPatch(typeof(PUI_InteractionPrompt), "SetMessage", new Type[] { typeof(CharBuffer) })]
	private static class MessageBuffer
	{
		private static void Postfix(PUI_InteractionPrompt __instance, CharBuffer buffer)
		{
			GameInteraction interaction = UIKit.Interaction;
			interaction.Find();
			if (__instance.Pointer == interaction._messagePointer)
			{
				interaction.MessageText(buffer);
			}
		}
	}

	[PatchGroup(PatchGroup.Interaction)]
	[HarmonyPatch(typeof(PUI_InteractionPrompt), "SetStyle")]
	private static class StyleSet
	{
		private static void Postfix(PUI_InteractionPrompt __instance, ePUIMessageStyle style)
		{
			GameInteraction interaction = UIKit.Interaction;
			interaction.Find();
			InteractionStyle interactionStyle = InteractionReading.Style((int)style);
			IntPtr pointer = __instance.Pointer;
			if (pointer == interaction._promptPointer && interaction.Style != interactionStyle)
			{
				interaction.Style = interactionStyle;
				interaction.Bump();
			}
			else if (pointer == interaction._messagePointer && interaction.MessageStyle != interactionStyle)
			{
				interaction.MessageStyle = interactionStyle;
				interaction.Bump();
			}
		}
	}

	[PatchGroup(PatchGroup.Interaction)]
	[HarmonyPatch(typeof(Interact_Timed), "GetAdditionalInteractionInfo")]
	private static class Additional
	{
		private static void Postfix(string __result)
		{
			GameInteraction interaction = UIKit.Interaction;
			if (__result == null)
			{
				__result = "";
			}
			if (!(interaction.AdditionalText == __result))
			{
				interaction.AdditionalText = __result;
				interaction.Bump();
			}
		}
	}

	private IntPtr _layerPointer;

	private IntPtr _promptPointer;

	private IntPtr _messagePointer;

	private PUI_InteractionPrompt? _prompt;

	private PUI_InteractionPrompt? _message;

	private GameObject? _promptObject;

	private GameObject? _messageObject;

	private GameObject? _promptBarObject;

	private GameObject? _messageBarObject;

	private SpriteRenderer? _promptBar;

	private SpriteRenderer? _messageBar;

	private float _promptBarFull;

	private float _messageBarFull;

	public bool Visible { get; private set; }

	public string Text { get; private set; } = "";

	public string Key { get; private set; } = "";

	public InteractionStyle Style { get; private set; }

	public bool Usable => Style == InteractionStyle.Usable;

	public float Progress { get; private set; } = -1f;

	public string AdditionalText { get; private set; } = "";

	public bool MessageVisible { get; private set; }

	public string Message { get; private set; } = "";

	public InteractionStyle MessageStyle { get; private set; } = InteractionStyle.Message;

	public float MessageProgress { get; private set; } = -1f;

	public int Version { get; private set; }

	public event Action? Changed;

	internal GameInteraction()
	{
	}

	private void Bump()
	{
		Version++;
		try
		{
			this.Changed?.Invoke();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-interaction-listener-failed", "An interaction listener failed: " + ex);
		}
	}

	internal void Tick()
	{
		try
		{
			Find();
			bool flag = Shown(_promptObject);
			float num = (flag ? Bar(_promptBarObject, _promptBar, _promptBarFull) : (-1f));
			bool flag2 = Shown(_messageObject);
			float num2 = (flag2 ? Bar(_messageBarObject, _messageBar, _messageBarFull) : (-1f));
			bool flag3 = flag != Visible || flag2 != MessageVisible || num != Progress || num2 != MessageProgress;
			if (!flag && AdditionalText.Length > 0)
			{
				AdditionalText = "";
				flag3 = true;
			}
			if (flag3)
			{
				Visible = flag;
				Progress = num;
				MessageVisible = flag2;
				MessageProgress = num2;
				Bump();
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-reading-interaction-prompt-failed", "Reading the interaction prompt failed: " + ex);
		}
	}

	private void Find()
	{
		InteractionGuiLayer interactionLayer = GuiManager.InteractionLayer;
		IntPtr intPtr = ((interactionLayer != null && !interactionLayer.WasCollected) ? interactionLayer.Pointer : IntPtr.Zero);
		if (!(intPtr == _layerPointer) || (!(_prompt == null) && _prompt.WasCollected) || (!(_message == null) && _message.WasCollected))
		{
			_layerPointer = intPtr;
			_prompt = ((intPtr != IntPtr.Zero) ? interactionLayer.m_interactPrompt : null);
			_message = ((intPtr != IntPtr.Zero) ? interactionLayer.m_message : null);
			_promptPointer = Piece(_prompt, out _promptObject, out _promptBar, out _promptBarObject, out _promptBarFull);
			_messagePointer = Piece(_message, out _messageObject, out _messageBar, out _messageBarObject, out _messageBarFull);
		}
	}

	private static IntPtr Piece(PUI_InteractionPrompt? piece, out GameObject? shown, out SpriteRenderer? bar, out GameObject? barShown, out float full)
	{
		shown = null;
		bar = null;
		barShown = null;
		full = 0f;
		if (piece == null || piece.WasCollected)
		{
			return IntPtr.Zero;
		}
		shown = piece.gameObject;
		bar = piece.m_timer;
		if (bar != null && !bar.WasCollected)
		{
			barShown = bar.gameObject;
		}
		full = piece.m_timerWidthMax;
		return piece.Pointer;
	}

	private static bool Shown(GameObject? o)
	{
		if (o != null && !o.WasCollected)
		{
			return o.activeSelf;
		}
		return false;
	}

	private static float Bar(GameObject? shown, SpriteRenderer? bar, float full)
	{
		if (!(bar == null) && !bar.WasCollected)
		{
			return InteractionReading.Fill(Shown(shown), bar.size.x, full);
		}
		return -1f;
	}

	private void Prompt(PUI_InteractionPrompt piece, string header, string button)
	{
		Find();
		IntPtr pointer = piece.Pointer;
		if (pointer == _promptPointer)
		{
			if (!(Text == header) || !(Key == button))
			{
				Text = header;
				Key = button;
				Bump();
			}
		}
		else if (pointer == _messagePointer)
		{
			MessageText((button.Length > 0) ? (header + " " + button) : header);
		}
	}

	private void MessageText(string text)
	{
		if (!(Message == text))
		{
			Message = text;
			Bump();
		}
	}

	private void MessageText(CharBuffer? buffer)
	{
		Il2CppStructArray<char> il2CppStructArray = buffer?.m_chars;
		int num = ((il2CppStructArray != null) ? Math.Min(buffer.m_length, il2CppStructArray.Length) : 0);
		if (num == Message.Length)
		{
			bool flag = true;
			for (int i = 0; i < num && flag; i++)
			{
				flag = il2CppStructArray[i] == Message[i];
			}
			if (flag)
			{
				return;
			}
		}
		char[] array = new char[num];
		for (int j = 0; j < num; j++)
		{
			array[j] = il2CppStructArray[j];
		}
		Message = new string(array);
		Bump();
	}
}
