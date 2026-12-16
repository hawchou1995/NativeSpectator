using System;
using Enemies;

namespace ForgeCore;

internal static class EnemyLifeHooks
{
	private static bool _on;

	internal static void Ensure()
	{
		if (_on)
		{
			return;
		}
		_on = true;
		GameHooks.EnemySetup.Before(delegate(EnemyAgent enemy)
		{
			try
			{
				Enemies.Forget(enemy);
			}
			catch (Exception ex2)
			{
				Plugin.Logger.ErrorOnce("core-forgetting-reused-enemys-limbs-failed", "Forgetting a reused enemy's limbs failed: " + ex2);
			}
		});
		GameHooks.EnemySetup.After(delegate(EnemyAgent enemy, bool _)
		{
			try
			{
				Enemies.Register(enemy);
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("core-registering-spawned-enemy-failed", "Registering a spawned enemy failed: " + ex);
			}
		});
		GameHooks.EnemyDead.Before(delegate(EnemyAgent enemy)
		{
			Gone(enemy);
		});
		GameHooks.EnemyDespawned.Before(delegate(EnemyAgent enemy)
		{
			Gone(enemy);
		});
		GameHooks.EnemyDestroyed.Before(delegate(EnemyAgent enemy)
		{
			Gone(enemy);
		});
	}

	private static void Gone(EnemyAgent enemy)
	{
		try
		{
			Enemies.Forget(enemy);
			Enemies.Unregister(enemy);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-forgetting-enemy-that-left-level-failed", "Forgetting an enemy that left the level failed: " + ex);
		}
	}
}
