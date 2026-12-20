using System;
using System.Collections.Generic;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public sealed class ParticlePool
{
	private static readonly NameTable<ParticlePool> All = new NameTable<ParticlePool>();

	private static readonly List<ParticlePool> Pools = new List<ParticlePool>();

	private readonly GameObject _prefab;

	private readonly List<ParticleChannel> _channels = new List<ParticleChannel>();

	private GameObject? _holder;

	private bool _failed;

	public string ModId { get; }

	public string Name { get; }

	private ParticlePool(string modId, string name, GameObject prefab)
	{
		ModId = modId;
		Name = name;
		_prefab = prefab;
	}

	public static ParticlePool? Register(string modId, string name, GameObject prefab)
	{
		ModLog modLog = Log.For(string.IsNullOrEmpty(modId) ? "HawChow.NativeSpectator.Core" : modId);
		if (prefab == null)
		{
			modLog.ErrorOnce("visual-particle-pool-not-registered-no-prefab", "ForgeVisual particle pool " + name + " not registered: no prefab.");
			return null;
		}
		if (VisualNames.TrySplit(name, out string pack, out string _, out string _))
		{
			string text = VisualNames.CheckPack(pack);
			if (text != null)
			{
				modLog.ErrorOnce("visual-particle-pool-not-registered", "ForgeVisual particle pool " + name + " not registered: " + text + ".");
				return null;
			}
		}
		ParticlePool particlePool = new ParticlePool(modId, name, prefab);
		string text2 = All.Add(name, particlePool);
		if (text2 != null)
		{
			modLog.ErrorOnce("visual-particle-pool-not-registered", "ForgeVisual particle pool " + name + " not registered: " + text2 + ".");
			return null;
		}
		Pools.Add(particlePool);
		return particlePool;
	}

	public static ParticlePool? Register(BundleHandle bundle, string item)
	{
		if (bundle == null)
		{
			throw new ArgumentNullException("bundle");
		}
		if (!bundle.TryModel(item, out ModelHandle model))
		{
			Log.For(bundle.ModId).ErrorOnce("visual-particle-pool-not-registered-bundle", "ForgeVisual particle pool " + bundle.Pack + ":" + item + " not registered: the bundle has no prefab " + item + ".");
			return null;
		}
		return Register(bundle.ModId, model.Name, model.Prefab);
	}

	public static ParticlePool? Get(string name)
	{
		if (All.TryGet(name, out ParticlePool value))
		{
			return value;
		}
		if (Missing.First("particle pool", name))
		{
			Plugin.Logger.ErrorOnce("visual-has-no-particle-pool-particle-pool", "ForgeVisual has no particle pool " + name + ": " + Missing.Why(name, Bundles.Known, "particle pool") + ".");
		}
		return null;
	}

	public ParticleChannel? Channel(string child, int capacity = 0)
	{
		foreach (ParticleChannel channel in _channels)
		{
			if (channel.Child == child)
			{
				return channel;
			}
		}
		Transform transform = _prefab.transform.Find(child);
		if (transform == null || transform.GetComponent<ParticleSystem>() == null)
		{
			Log.For(ModId).ErrorOnce("visual-particle-pool-has-no-particle-system", "ForgeVisual particle pool " + Name + " has no particle system " + child + ".");
			return null;
		}
		ParticleChannel particleChannel = new ParticleChannel(this, child, Math.Max(0, capacity));
		_channels.Add(particleChannel);
		if (_holder != null && !_holder.WasCollected)
		{
			particleChannel.Bind(_holder.transform);
		}
		return particleChannel;
	}

	public bool Warm()
	{
		return Ensure();
	}

	internal bool Ensure()
	{
		if (_holder != null && !_holder.WasCollected)
		{
			return true;
		}
		if (_failed)
		{
			return false;
		}
		try
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(_prefab);
			gameObject.name = "ForgeVisual " + Name;
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
			Assets.Keep(gameObject);
			gameObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
			_holder = gameObject;
			foreach (ParticleChannel channel in _channels)
			{
				channel.Bind(gameObject.transform);
			}
			return true;
		}
		catch (Exception ex)
		{
			_failed = true;
			Log.For(ModId).Error("visual-particle-pool-could-not-be-made", "ForgeVisual particle pool " + Name + " could not be made; it draws nothing: " + ex);
			return false;
		}
	}

	internal static void ClearAll()
	{
		foreach (ParticlePool pool in Pools)
		{
			foreach (ParticleChannel channel in pool._channels)
			{
				channel.Clear();
			}
		}
	}
}
