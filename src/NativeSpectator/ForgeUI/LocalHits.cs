using System;
using System.Collections.Generic;
using Enemies;
using ForgeCore;
using HarmonyLib;
using UnityEngine;

namespace ForgeUI;

internal static class LocalHits
{
	private struct Recent
	{
		public Vector3 At;

		public Dam_EnemyDamageBase? Enemy;

		public int CriticalFrame;
	}

	[PatchGroup(PatchGroup.LocalHits)]
	[HarmonyPatch(typeof(Dam_EnemyDamageLimb), "ShowHitIndicator")]
	private static class IndicatorPatch
	{
		private static void Prefix(Dam_EnemyDamageLimb __instance, ref bool __1)
		{
			if (!_lastDead || _lastFrame != CurrentFrame)
			{
				return;
			}
			try
			{
				Dam_EnemyDamageBase @base = __instance.m_base;
				if (@base != null && @base.Pointer == _lastEnemy)
				{
					__1 = true;
				}
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-reading-local-players-weak-spot-hit", "Predicting the game's death indicator failed: " + ex);
			}
		}

		private static void Postfix(Dam_EnemyDamageLimb __instance, bool __0)
		{
			if (!__0 || !HitFeedbacks.WantsLocalHits)
			{
				return;
			}
			try
			{
				Dam_EnemyDamageBase @base = __instance.m_base;
				if (!(@base == null))
				{
					long key = Combat.EnemyKey(@base);
					Hits.TryGetValue(key, out var value);
					Dictionary<long, Recent> hits = Hits;
					Recent value2 = value;
					value2.CriticalFrame = CurrentFrame;
					hits[key] = value2;
					HitFeedbacks.Critical(key);
				}
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-reading-local-players-weak-spot-hit", "Reading the local player's weak-spot hit failed: " + ex);
			}
		}
	}

	private static readonly Dictionary<long, Recent> Hits = new Dictionary<long, Recent>();

	private static IntPtr _lastEnemy;

	private static int _lastFrame = -1;

	private static bool _lastDead;

	private static bool _watching;

	private static bool Wanted
	{
		get
		{
			if (!EnemyHealthBars.WantsLocalHits)
			{
				return HitFeedbacks.WantsLocalHits;
			}
			return true;
		}
	}

	private static int CurrentFrame => Time.frameCount;

	private static void Predicted(OwnPrediction hit)
	{
		int currentFrame = CurrentFrame;
		_lastEnemy = hit.Enemy.Pointer;
		_lastFrame = currentFrame;
		_lastDead = hit.Confirmable && !Session.IsHost && hit.Before - hit.Damage <= 0f;
		if (Wanted)
		{
			Hits.TryGetValue(hit.Key, out var value);
			value.At = hit.Position;
			value.Enemy = hit.Enemy;
			Hits[hit.Key] = value;
			if (hit.Confirmable)
			{
				EnemyHealthBars.LocalHit(hit.Enemy, hit.Before, hit.Before - hit.Damage, hit.Enemy.HealthMax);
			}
			HitFeedbacks.LocalHit(hit.Key, hit.Damage, hit.Position, value.CriticalFrame == currentFrame);
			if (hit.Kill)
			{
				HitFeedbacks.LocalKill(known: true, hit.Position);
			}
		}
	}

	private static void Settled(OwnHit hit)
	{
		if (!Wanted)
		{
			return;
		}
		Recent value;
		bool flag = Hits.TryGetValue(hit.Key, out value);
		if (hit.Killed)
		{
			Hits.Remove(hit.Key);
		}
		Dam_EnemyDamageBase enemy = hit.Enemy;
		if (hit.Unmatched > 0 && enemy != null)
		{
			if (!hit.Killed)
			{
				EnemyAgent owner = enemy.Owner;
				if ((object)owner == null || !owner.Alive)
				{
					goto IL_0090;
				}
			}
			EnemyHealthBars.LocalHit(enemy, hit.Health + hit.Damage, hit.Health, hit.HealthMax);
		}
		goto IL_0090;
		IL_0090:
		if (!HitFeedbacks.Adjust(hit.Key, hit.DamageDelta) && hit.Unmatched > 0 && flag)
		{
			HitFeedbacks.LocalHit(hit.Key, hit.DamageDelta, value.At, critical: false);
		}
		if (hit.ShowKill)
		{
			HitFeedbacks.LocalKill(flag, value.At);
		}
		if (hit.KillDelta < 0 && flag)
		{
			Lives(hit.Key, value.Enemy);
		}
	}

	private static void TakenBack(OwnCorrection change)
	{
		if (change.Key != 0L && Wanted)
		{
			HitFeedbacks.Adjust(change.Key, change.DamageDelta);
			if (change.KillDelta < 0 && Hits.TryGetValue(change.Key, out var value))
			{
				Lives(change.Key, value.Enemy);
			}
		}
	}

	private static void Lives(long key, Dam_EnemyDamageBase? enemy)
	{
		if (NativeObjects.Gone(enemy))
		{
			return;
		}
		EnemyAgent owner = enemy.Owner;
		if ((object)owner != null && owner.Alive)
		{
			enemy.DeathIndicatorShown = false;
			float num = Combat.EnemyHealth(key, enemy);
			if (num > 0f)
			{
				EnemyHealthBars.LocalHit(enemy, num, num, enemy.HealthMax);
			}
		}
	}

	internal static void Ensure()
	{
		PatchGroups.Ensure(PatchGroup.LocalHits);
		if (_watching)
		{
			return;
		}
		_watching = true;
		Combat.HearOwnPredictions(delegate(OwnPrediction hit)
		{
			try
			{
				Predicted(hit);
			}
			catch (Exception ex3)
			{
				Plugin.Error("ui-reading-local-players-hit-failed", "Reading the local player's hit failed: " + ex3);
			}
		});
		Combat.HearOwnHits(delegate(OwnHit hit)
		{
			try
			{
				Settled(hit);
			}
			catch (Exception ex2)
			{
				Plugin.Error("ui-reading-local-players-hit-failed", "Reading the local player's hit failed: " + ex2);
			}
		});
		Combat.HearOwnCorrections(delegate(OwnCorrection change)
		{
			try
			{
				TakenBack(change);
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-reading-local-players-hit-failed", "Reading the local player's hit failed: " + ex);
			}
		});
	}

	internal static void LevelEnded()
	{
		Hits.Clear();
		_lastFrame = -1;
		if (EnemyHealthBars.Used)
		{
			EnemyHealthBars.Clear();
		}
		HitFeedbacks.Clear();
	}
}
