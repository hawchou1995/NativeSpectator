using System;
using Feedback;
using HarmonyLib;
using UnityEngine;

namespace ForgeAudio;

[HarmonyPatch(typeof(FeedbackPlayer), "Play", new Type[]
{
	typeof(Vector3),
	typeof(Quaternion),
	typeof(int)
})]
[LazyHook(HookGroup.Body)]
internal static class BodySoundAt
{
	[HarmonyPrefix]
	private static bool Prefix(FeedbackPlayer __instance, Vector3 __0)
	{
		return !BodySounds.Taken(__instance, BodySound.Footstep, __0, positioned: true);
	}
}
