using HarmonyLib;
using Localization;

namespace ForgeCore;

internal static class LanguageHooks
{
	[HarmonyPatch(typeof(GameDataTextLocalizationService), "SetCurrentLanguage")]
	[HarmonyPostfix]
	private static void Set()
	{
		GameEvents.NoteLanguage();
	}
}
