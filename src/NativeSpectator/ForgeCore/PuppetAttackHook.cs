using System;
using System.Collections.Generic;
using System.Reflection;
using Agents;
using Enemies;
using HarmonyLib;
using UnityEngine;

namespace ForgeCore;

[HarmonyPatch]
internal static class PuppetAttackHook
{
	internal static readonly HashSet<IntPtr> Held = new HashSet<IntPtr>();

	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return AccessTools.Method(typeof(EAB_ProjectileShooter), "FireBurst");
		yield return AccessTools.Method(typeof(EAB_MovingEnemeyTentacle), "Attack", new Type[1] { typeof(Agent) });
		yield return AccessTools.Method(typeof(EAB_MovingEnemeyTentacle), "Attack", new Type[1] { typeof(Vector3) });
		yield return AccessTools.Method(typeof(EAB_MovingEnemyTentacleMultiple), "Attack", new Type[3]
		{
			typeof(int),
			typeof(Agent),
			typeof(int)
		});
		yield return AccessTools.Method(typeof(EAB_MovingEnemyTentacleMultiple), "Attack", new Type[3]
		{
			typeof(int),
			typeof(Vector3),
			typeof(int)
		});
	}

	private static bool Prefix(EnemyAbility __instance)
	{
		if (Held.Count != 0)
		{
			EnemyAgent owner = __instance.m_owner;
			if ((object)owner != null)
			{
				return !Held.Contains(owner.Pointer);
			}
		}
		return true;
	}
}
