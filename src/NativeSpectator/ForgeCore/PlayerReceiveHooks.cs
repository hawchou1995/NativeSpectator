using System;
using Agents;
using HarmonyLib;
using SNetwork;

namespace ForgeCore;

internal static class PlayerReceiveHooks
{
	private static bool Open(PlayerReceiveKind kind, Dam_PlayerDamageBase receiver, UFloat16 damage, pAgent source, out PlayerReceive call)
	{
		float amount = 0f;
		try
		{
			amount = damage.Get(receiver.HealthMax);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-reading-damage-player-hit-failed", "Reading the damage of a player hit failed: " + ex);
		}
		call = new PlayerReceive(kind, receiver, amount, source);
		bool num = GameHooks.PlayerReceived.Skipped(call);
		GameHooks.PlayerReceived.RunBefore(call);
		return !num;
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveBulletDamage")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool LocalBulletBefore(Dam_PlayerDamageLocal __instance, pBulletDamageData data, out PlayerReceive __state)
	{
		return Open(PlayerReceiveKind.Bullet, __instance, data.damage, data.source, out __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveBulletDamage")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void LocalBulletAfter(PlayerReceive __state, bool __runOriginal)
	{
		GameHooks.PlayerReceived.RunAfter(__state, __runOriginal);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveBulletDamage")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? LocalBulletFaulted(Exception? __exception, PlayerReceive __state)
	{
		return Faulted(__exception, __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveMeleeDamage")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool LocalMeleeBefore(Dam_PlayerDamageLocal __instance, pFullDamageData data, out PlayerReceive __state)
	{
		return Open(PlayerReceiveKind.Melee, __instance, data.damage, data.source, out __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveMeleeDamage")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void LocalMeleeAfter(PlayerReceive __state, bool __runOriginal)
	{
		GameHooks.PlayerReceived.RunAfter(__state, __runOriginal);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveMeleeDamage")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? LocalMeleeFaulted(Exception? __exception, PlayerReceive __state)
	{
		return Faulted(__exception, __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveExplosionDamage")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool LocalExplosionBefore(Dam_PlayerDamageLocal __instance, pExplosionDamageData data, out PlayerReceive __state)
	{
		return Open(PlayerReceiveKind.Explosion, __instance, data.damage, default(pAgent), out __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveExplosionDamage")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void LocalExplosionAfter(PlayerReceive __state, bool __runOriginal)
	{
		GameHooks.PlayerReceived.RunAfter(__state, __runOriginal);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveExplosionDamage")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? LocalExplosionFaulted(Exception? __exception, PlayerReceive __state)
	{
		return Faulted(__exception, __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveTentacleAttackDamage")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool LocalTentacleBefore(Dam_PlayerDamageLocal __instance, pMediumDamageData data, out PlayerReceive __state)
	{
		return Open(PlayerReceiveKind.TentacleAttack, __instance, data.damage, data.source, out __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveTentacleAttackDamage")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void LocalTentacleAfter(PlayerReceive __state, bool __runOriginal)
	{
		GameHooks.PlayerReceived.RunAfter(__state, __runOriginal);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveTentacleAttackDamage")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? LocalTentacleFaulted(Exception? __exception, PlayerReceive __state)
	{
		return Faulted(__exception, __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveShooterProjectileDamage")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool LocalProjectileBefore(Dam_PlayerDamageLocal __instance, pMediumDamageData data, out PlayerReceive __state)
	{
		return Open(PlayerReceiveKind.ShooterProjectile, __instance, data.damage, data.source, out __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveShooterProjectileDamage")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void LocalProjectileAfter(PlayerReceive __state, bool __runOriginal)
	{
		GameHooks.PlayerReceived.RunAfter(__state, __runOriginal);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveShooterProjectileDamage")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? LocalProjectileFaulted(Exception? __exception, PlayerReceive __state)
	{
		return Faulted(__exception, __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveFallDamage")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool LocalFallBefore(Dam_PlayerDamageLocal __instance, pMiniDamageData data, out PlayerReceive __state)
	{
		return Open(PlayerReceiveKind.Fall, __instance, data.damage, default(pAgent), out __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveFallDamage")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void LocalFallAfter(PlayerReceive __state, bool __runOriginal)
	{
		GameHooks.PlayerReceived.RunAfter(__state, __runOriginal);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveFallDamage")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? LocalFallFaulted(Exception? __exception, PlayerReceive __state)
	{
		return Faulted(__exception, __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveBulletDamage")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool BulletBefore(Dam_PlayerDamageBase __instance, pBulletDamageData data, out PlayerReceive __state)
	{
		return Open(PlayerReceiveKind.Bullet, __instance, data.damage, data.source, out __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveBulletDamage")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void BulletAfter(PlayerReceive __state, bool __runOriginal)
	{
		GameHooks.PlayerReceived.RunAfter(__state, __runOriginal);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveBulletDamage")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? BulletFaulted(Exception? __exception, PlayerReceive __state)
	{
		return Faulted(__exception, __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveMeleeDamage")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool MeleeBefore(Dam_PlayerDamageBase __instance, pFullDamageData data, out PlayerReceive __state)
	{
		return Open(PlayerReceiveKind.Melee, __instance, data.damage, data.source, out __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveMeleeDamage")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void MeleeAfter(PlayerReceive __state, bool __runOriginal)
	{
		GameHooks.PlayerReceived.RunAfter(__state, __runOriginal);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveMeleeDamage")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? MeleeFaulted(Exception? __exception, PlayerReceive __state)
	{
		return Faulted(__exception, __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveExplosionDamage")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool ExplosionBefore(Dam_PlayerDamageBase __instance, pExplosionDamageData data, out PlayerReceive __state)
	{
		return Open(PlayerReceiveKind.Explosion, __instance, data.damage, default(pAgent), out __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveExplosionDamage")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void ExplosionAfter(PlayerReceive __state, bool __runOriginal)
	{
		GameHooks.PlayerReceived.RunAfter(__state, __runOriginal);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveExplosionDamage")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? ExplosionFaulted(Exception? __exception, PlayerReceive __state)
	{
		return Faulted(__exception, __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveTentacleAttackDamage")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool TentacleBefore(Dam_PlayerDamageBase __instance, pMediumDamageData data, out PlayerReceive __state)
	{
		return Open(PlayerReceiveKind.TentacleAttack, __instance, data.damage, data.source, out __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveTentacleAttackDamage")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void TentacleAfter(PlayerReceive __state, bool __runOriginal)
	{
		GameHooks.PlayerReceived.RunAfter(__state, __runOriginal);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveTentacleAttackDamage")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? TentacleFaulted(Exception? __exception, PlayerReceive __state)
	{
		return Faulted(__exception, __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveShooterProjectileDamage")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool ProjectileBefore(Dam_PlayerDamageBase __instance, pMediumDamageData data, out PlayerReceive __state)
	{
		return Open(PlayerReceiveKind.ShooterProjectile, __instance, data.damage, data.source, out __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveShooterProjectileDamage")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void ProjectileAfter(PlayerReceive __state, bool __runOriginal)
	{
		GameHooks.PlayerReceived.RunAfter(__state, __runOriginal);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveShooterProjectileDamage")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? ProjectileFaulted(Exception? __exception, PlayerReceive __state)
	{
		return Faulted(__exception, __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveFallDamage")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool FallBefore(Dam_PlayerDamageBase __instance, pMiniDamageData data, out PlayerReceive __state)
	{
		return Open(PlayerReceiveKind.Fall, __instance, data.damage, default(pAgent), out __state);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveFallDamage")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void FallAfter(PlayerReceive __state, bool __runOriginal)
	{
		GameHooks.PlayerReceived.RunAfter(__state, __runOriginal);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveFallDamage")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? FallFaulted(Exception? __exception, PlayerReceive __state)
	{
		return Faulted(__exception, __state);
	}

	private static Exception? Faulted(Exception? error, PlayerReceive call)
	{
		if (error != null)
		{
			GameHooks.PlayerReceived.RunFaulted(call, error);
		}
		return error;
	}
}
