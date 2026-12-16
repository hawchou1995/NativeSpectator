using System;
using System.Collections.Generic;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public sealed class FxInstancePool : IDisposable
{
	private static readonly List<FxInstancePool> Pools = new List<FxInstancePool>();

	private readonly GameObject _root;

	private readonly List<FxInstance> _instances = new List<FxInstance>();

	private bool _disposed;

	public FxInstancePool(string name)
	{
		_root = new GameObject(name);
		UnityEngine.Object.DontDestroyOnLoad(_root);
		Assets.Keep(_root);
		Pools.Add(this);
	}

	public FxInstance Take(ModelHandle model, Color? tint = null)
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("FxInstancePool");
		}
		if (model == null)
		{
			return (Failed(null) ?? FxInstance.Blank).Reserve();
		}
		for (int num = _instances.Count - 1; num >= 0; num--)
		{
			FxInstance fxInstance = _instances[num];
			if (!fxInstance.Valid)
			{
				_instances.RemoveAt(num);
			}
			else if (fxInstance.Is(model, tint) && fxInstance.Free)
			{
				return fxInstance.Reserve();
			}
		}
		return (Create(model, tint) ?? FxInstance.Blank).Reserve();
	}

	public IEnumerable<object?> Prepare(ModelHandle model, int count, Color? tint = null)
	{
		if (model == null)
		{
			Failed(null);
			yield break;
		}
		for (int i = 0; i < count; i++)
		{
			if (Create(model, tint) == null)
			{
				break;
			}
			yield return null;
		}
	}

	private FxInstance? Create(ModelHandle model, Color? tint)
	{
		try
		{
			GameObject gameObject = model.Make(Vector3.zero, Quaternion.identity, _root.transform) ?? throw new InvalidOperationException("ForgeVisual cannot make a copy of " + model.Name + ": its materials are not ready.");
			string name2;
			if (tint.HasValue)
			{
				Color valueOrDefault = tint.GetValueOrDefault();
				string name = model.Name;
				Color color = valueOrDefault;
				name2 = name + "#" + color.ToString();
			}
			else
			{
				name2 = model.Name;
			}
			gameObject.name = name2;
			FxInstance fxInstance = new FxInstance(model, tint, gameObject);
			_instances.Add(fxInstance);
			return fxInstance;
		}
		catch (Exception ex)
		{
			return Failed(model.Name + ": " + ex);
		}
	}

	private FxInstance? Failed(string? why)
	{
		Plugin.Logger.ErrorOnce("visual-pool-draws-nothing", "effect pool " + _root.name + " draws nothing for " + (why ?? "an effect that was not found") + ".");
		return null;
	}

	private void Tick(float now)
	{
		for (int i = 0; i < _instances.Count; i++)
		{
			_instances[i].Tick(now);
		}
	}

	internal static void TickAll(float now)
	{
		for (int i = 0; i < Pools.Count; i++)
		{
			Pools[i].Tick(now);
		}
	}

	public void Clear()
	{
		foreach (FxInstance instance in _instances)
		{
			if (instance.Valid)
			{
				instance.Kill();
			}
		}
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			_disposed = true;
			Pools.Remove(this);
			_instances.Clear();
			if (_root != null)
			{
				UnityEngine.Object.Destroy(_root);
			}
		}
	}

	internal static void ClearAll()
	{
		for (int i = 0; i < Pools.Count; i++)
		{
			Pools[i].Clear();
		}
	}
}
