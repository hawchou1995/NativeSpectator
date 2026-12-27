using System;
using System.Collections.Generic;
using Agents;
using ChainedPuzzles;
using Enemies;
using HawReplayFoundation;
using Player;
using SNetwork;

namespace ForgeReplay;

internal static class Observer
{
	private static bool _on;

	private static readonly HashSet<IntPtr> Puppets = new HashSet<IntPtr>();

	private static PE_FPSDamageFeedback? _warp;

	private static bool _subscribed;

	internal static void Enter()
	{
		_on = true;
		if (!_subscribed)
		{
			_subscribed = true;
			try
			{
				GameHooks.ExpeditionSuccessCheck.Skip((ExpeditionSuccessResult _) => _on);
			}
			catch (Exception ex)
			{
				Plugin.Logger.Error("The replay cannot keep the expedition from ending: " + ex);
			}
			try
			{
				GameHooks.ChainedPuzzleInteract.Skip((ChainedPuzzleInstance puzzle) => _on && !Replayer.StoppingExitScan(puzzle));
			}
			catch (Exception ex2)
			{
				Plugin.Logger.Error("The replay cannot keep the level's alarms from starting: " + ex2);
			}
			try
			{
				GameHooks.SurvivalWaveStarted.Before(delegate(SurvivalWaveStart wave)
				{
					if (_on)
					{
						wave.Refuse();
					}
				});
			}
			catch (Exception ex3)
			{
				Plugin.Logger.Error("The replay cannot keep the level's waves from starting: " + ex3);
			}
		}
		PlayerHits.Redirect("NAinfini.ForgeReplay", (Dam_PlayerDamageBase _, float _, Agent? _) => 0f);
		PlayerHits.GateInfection("NAinfini.ForgeReplay", (Dam_PlayerDamageBase _, pInfection _) => false);
		try
		{
			PlayerManager.WantToSetGodMode(cannotDie: true, ignoreAllDamage: true);
		}
		catch (Exception ex4)
		{
			Plugin.Logger.ErrorOnce("The observer could not be made untouchable: " + ex4.Message);
		}
	}

	internal static void Exit()
	{
		if (!_on)
		{
			return;
		}
		_on = false;
		if (_warp != null && !_warp.WasCollected)
		{
			_warp.enabled = true;
		}
		_warp = null;
		PlayerHits.Redirect("NAinfini.ForgeReplay", null);
		PlayerHits.GateInfection("NAinfini.ForgeReplay", null);
		try
		{
			PlayerManager.WantToSetGodMode(cannotDie: false, ignoreAllDamage: false);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("The observer's protection could not be lifted: " + ex.Message);
		}
	}

	internal static void Sweep()
	{
		if (!_on)
		{
			return;
		}
		PE_FPSDamageFeedback pE_FPSDamageFeedback = Players.Local?.FPSCamera?.m_fpsDamageFeedback;
		if (pE_FPSDamageFeedback != null && pE_FPSDamageFeedback.enabled)
		{
			pE_FPSDamageFeedback.enabled = false;
			_warp = pE_FPSDamageFeedback;
		}
		Puppets.Clear();
		Puppeteer.CollectEnemies(Puppets);
		ReadOnlySpan<EnemyAgent> live = HawReplayFoundation.Enemies.Live;
		for (int i = 0; i < live.Length; i++)
		{
			EnemyAgent enemyAgent = live[i];
			if (enemyAgent == null || enemyAgent.WasCollected || !enemyAgent.Alive || Puppets.Contains(enemyAgent.Pointer))
			{
				continue;
			}
			EnemyAI aI = enemyAgent.AI;
			if ((object)aI == null || aI == null || aI.Mode == AgentMode.Off)
			{
				continue;
			}
			try
			{
				IReplicator replicator = enemyAgent.Sync?.Replicator;
				if (replicator != null)
				{
					replicator.Despawn();
				}
				else
				{
					enemyAgent.Disable();
				}
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("A game-spawned enemy could not be taken out of the level: " + ex.Message);
			}
		}
	}
}
