using System;
using Feedback;
using HarmonyLib;
using UnityEngine;

namespace ForgeAudio;

[HarmonyPatch(typeof(FeedbackPlayer), "Play", new Type[] { typeof(int) })]
[LazyHook(HookGroup.Body)]
internal static class BodySoundRooted
{
	[HarmonyPrefix]
	private static bool Prefix(FeedbackPlayer __instance)
	{
		return !BodySounds.Taken(__instance, BodySound.Movement, default(Vector3), positioned: false);
	}
}
