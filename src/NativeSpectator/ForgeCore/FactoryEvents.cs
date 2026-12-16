using System;
using Il2CppSystem;
using LevelGeneration;

namespace ForgeCore;

public static class FactoryEvents
{
	private static readonly Observers<System.Action> Started = new Observers<System.Action>();

	private static readonly Observers<System.Action> Finished = new Observers<System.Action>();

	private static readonly Observers<System.Action<LG_Factory.BatchName>> Batches = new Observers<System.Action<LG_Factory.BatchName>>();

	private static Il2CppSystem.Action? _started;

	private static Il2CppSystem.Action? _finished;

	private static Il2CppSystem.Action<LG_Factory.BatchName>? _batch;

	public static System.IDisposable OnBuildStart(System.Action handler)
	{
		if (_started == null)
		{
			_started = (System.Action)delegate
			{
				Raise(Started, "build-start");
			};
			LG_Factory.add_OnFactoryBuildStart(_started);
		}
		return Started.Add(handler);
	}

	public static System.IDisposable OnBuildDone(System.Action handler)
	{
		if (_finished == null)
		{
			_finished = (System.Action)delegate
			{
				Raise(Finished, "build-done");
			};
			LG_Factory.add_OnFactoryBuildDone(_finished);
		}
		return Finished.Add(handler);
	}

	public static System.IDisposable OnBatchDone(System.Action<LG_Factory.BatchName> handler)
	{
		if (_batch == null)
		{
			_batch = (System.Action<LG_Factory.BatchName>)RaiseBatch;
			LG_Factory.add_OnFactoryBatchDone(_batch);
		}
		return Batches.Add(handler);
	}

	private static void Raise(Observers<System.Action> handlers, string key)
	{
		System.Action[] items = handlers.Items;
		foreach (System.Action action in items)
		{
			try
			{
				action();
			}
			catch (System.Exception ex)
			{
				Log.For("ForgeCore").ErrorOnce("A factory " + key + " handler failed: " + ex);
			}
		}
	}

	private static void RaiseBatch(LG_Factory.BatchName batch)
	{
		System.Action<LG_Factory.BatchName>[] items = Batches.Items;
		foreach (System.Action<LG_Factory.BatchName> action in items)
		{
			try
			{
				action(batch);
			}
			catch (System.Exception ex)
			{
				Log.For("ForgeCore").ErrorOnce("A factory batch-done handler failed: " + ex);
			}
		}
	}
}
