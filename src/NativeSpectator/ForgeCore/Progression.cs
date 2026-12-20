using System;
using System.Collections.Generic;
using BoosterImplants;
using DropServer;
using GameData;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;

namespace ForgeCore;

public static class Progression
{
	private static readonly System.Collections.Generic.Dictionary<uint, (bool Permanent, int Leases)> Supplied = new System.Collections.Generic.Dictionary<uint, (bool, int)>();

	private static bool _hooksInstalled;

	private static (RundownManager Manager, string Key, uint Id, bool Current)? _pending;

	private static bool _pumping;

	public static event Action<ExpeditionClear>? Cleared;

	public static ExpeditionProgress Get(uint rundownId, int tier, int index)
	{
		return ProgressionBook.Get(rundownId, RundownManager.GetRundownProgressionExpeditionKey((eRundownTier)tier, index));
	}

	public static void Reset(uint rundownId)
	{
		ProgressionBook.Reset(rundownId);
		RundownManager.Current?.RequestRundownProgressionUpdate();
	}

	public static void SuppliedByMod(uint rundownId)
	{
		if (EnsureHooks())
		{
			Supplied[rundownId] = (true, Supplied.GetValueOrDefault(rundownId).Leases);
		}
	}

	public static IDisposable? SupplyWhileLoaded(uint rundownId)
	{
		if (!EnsureHooks())
		{
			return null;
		}
		(bool, int) valueOrDefault = Supplied.GetValueOrDefault(rundownId);
		Supplied[rundownId] = (valueOrDefault.Item1, valueOrDefault.Item2 + 1);
		return new Subscription(delegate
		{
			(bool, int) tuple = Supplied[rundownId];
			if (tuple.Item1 || tuple.Item2 > 1)
			{
				Supplied[rundownId] = (tuple.Item1, tuple.Item2 - 1);
			}
			else
			{
				Supplied.Remove(rundownId);
				if (_pending.HasValue && _pending.GetValueOrDefault().Id == rundownId)
				{
					_pending = null;
				}
			}
		});
	}

	private static bool EnsureHooks()
	{
		if (_hooksInstalled)
		{
			return true;
		}
		IDisposable disposable = null;
		try
		{
			disposable = GameHooks.ExpeditionEnded.After(Ended);
			Patches.Ensure("Progression", typeof(ProgressionHook));
			_hooksInstalled = true;
			return true;
		}
		catch (Exception ex)
		{
			try
			{
				disposable?.Dispose();
			}
			catch (Exception ex2)
			{
				ex = new AggregateException(ex, ex2);
			}
			Plugin.Logger.ErrorOnce("core-progression-hook", "Local progress unavailable. The game keeps handling progress requests: " + ex);
			return false;
		}
	}

	internal static bool IsCustom(uint rundownId)
	{
		return Supplied.ContainsKey(rundownId);
	}

	private static void Ended(ExpeditionEndState end, bool ran)
	{
		if (!ran || end != 0 || !RundownManager.TryGetIdFromLocalRundownKey(RundownManager.ActiveRundownKey, out var id) || id == 0 || !IsCustom(id))
		{
			return;
		}
		ExpeditionInTierData activeExpedition = RundownManager.ActiveExpedition;
		if (activeExpedition == null || activeExpedition.ExcludeFromProgression)
		{
			return;
		}
		pActiveExpedition activeExpeditionData = RundownManager.GetActiveExpeditionData();
		pWardenObjectiveState currentState = WardenObjectiveManager.CurrentState;
		bool flag = RundownManager.HasSecondaryLayer(activeExpedition) && currentState.second_status == eWardenObjectiveStatus.WardenObjectiveItemSolved;
		bool flag2 = RundownManager.HasThirdLayer(activeExpedition) && currentState.third_status == eWardenObjectiveStatus.WardenObjectiveItemSolved;
		bool flag3 = RundownManager.HasAllCompletetionPossibility(activeExpedition) && (flag || !RundownManager.HasSecondaryLayer(activeExpedition)) && (flag2 || !RundownManager.HasThirdLayer(activeExpedition));
		ExpeditionClear expeditionClear = new ExpeditionClear(id, (int)activeExpeditionData.tier, activeExpeditionData.expeditionIndex, Main: true, flag, flag2, flag3, flag3 && NoBoosterNoCheckpoint());
		ProgressionBook.Record(expeditionClear, RundownManager.GetRundownProgressionExpeditionKey(activeExpeditionData.tier, activeExpeditionData.expeditionIndex), GameDataBlockBase<RundownDataBlock>.GetBlock(id)?.name ?? "");
		try
		{
			Progression.Cleared?.Invoke(expeditionClear);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-progression-cleared-handler-failed", "A Progression.Cleared handler failed: " + ex);
		}
	}

	private static bool NoBoosterNoCheckpoint()
	{
		if (CheckpointManager.CheckpointUsage != 0)
		{
			return false;
		}
		Il2CppReferenceArray<PlayerBoosterImplantState> il2CppReferenceArray = BoosterImplantManager.Current?.m_boosterPlayers;
		if (il2CppReferenceArray == null)
		{
			return true;
		}
		foreach (PlayerBoosterImplantState item in il2CppReferenceArray)
		{
			Il2CppReferenceArray<pBoosterImplantData> il2CppReferenceArray2 = item?.BoosterImplantDatas;
			if (il2CppReferenceArray2 == null)
			{
				continue;
			}
			foreach (pBoosterImplantData item2 in il2CppReferenceArray2)
			{
				if (item2.BoosterImplantID != 0)
				{
					return false;
				}
			}
		}
		return true;
	}

	internal static bool Request(RundownManager manager, string? rundownKey, bool updateCurrentRundown)
	{
		if (rundownKey == null || !RundownManager.TryGetIdFromLocalRundownKey(rundownKey, out var id) || id == 0 || !IsCustom(id))
		{
			_pending = null;
			return false;
		}
		_pending = (manager, rundownKey, id, updateCurrentRundown);
		if (!_pumping)
		{
			_pumping = true;
			Frame.OnUpdate("HawChow.NativeSpectator.Core", Deliver);
		}
		return true;
	}

	private static void Deliver()
	{
		(RundownManager, string, uint, bool)? pending = _pending;
		if (pending.HasValue)
		{
			(RundownManager, string, uint, bool) valueOrDefault = pending.GetValueOrDefault();
			_pending = null;
			try
			{
				Answer(valueOrDefault.Item1, valueOrDefault.Item2, valueOrDefault.Item3, valueOrDefault.Item4);
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("core-progression-supply-failed", "Local progress could not be handed to the game; the Rundown shows no progress: " + ex);
			}
		}
	}

	private static void Answer(RundownManager manager, string rundownKey, uint rundownId, bool updateCurrentRundown)
	{
		RundownProgression rundownProgression = new RundownProgression
		{
			Expeditions = new Il2CppSystem.Collections.Generic.Dictionary<string, RundownProgression.Expedition>()
		};
		foreach (System.Collections.Generic.KeyValuePair<string, ProgressionBook.Counts> item in ProgressionBook.Expeditions(rundownId))
		{
			item.Deconstruct(out var key, out var value);
			string expeditionName = key;
			ProgressionBook.Counts counts = value;
			for (int i = 0; i < counts.main; i++)
			{
				ExpeditionLayerMask layerMask = ExpeditionLayerMask.Main | ((i < counts.secondary) ? ExpeditionLayerMask.Secondary : ExpeditionLayerMask.None) | ((i < counts.third) ? ExpeditionLayerMask.Third : ExpeditionLayerMask.None);
				rundownProgression.UpdateExpeditionCompletion(expeditionName, layerMask, i < counts.allClear);
			}
		}
		manager.SetPlayerRundownProgression(new DropServerManager.RundownProgressionResponse
		{
			rundownName = rundownKey,
			rundownProgression = rundownProgression,
			updateCurrentRundown = updateCurrentRundown
		});
	}
}
