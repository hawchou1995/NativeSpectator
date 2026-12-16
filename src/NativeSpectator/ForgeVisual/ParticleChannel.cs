using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public sealed class ParticleChannel
{
	private readonly ParticlePool _pool;

	private ParticleSystem? _system;

	private ParticleSystemRenderer? _renderer;

	private Material? _look;

	private readonly int _capacity;

	public string Child { get; }

	public int Capacity => _capacity;

	public int Live
	{
		get
		{
			if (!Usable())
			{
				return 0;
			}
			return _system.particleCount;
		}
	}

	internal ParticleChannel(ParticlePool pool, string child, int capacity)
	{
		_pool = pool;
		_capacity = capacity;
		Child = child;
	}

	public void Emit(Vector3 position, Vector3 velocity, float size, float life, Color colour, int priority = 1)
	{
		if (Admit(priority))
		{
			_system.Emit(position, velocity, size, life, colour);
		}
	}

	public void Burst(Vector3 position, Quaternion rotation, int count, int priority = 1)
	{
		if (count > 0 && Admit(priority))
		{
			_system.transform.SetPositionAndRotation(position, rotation);
			_system.Emit(count);
		}
	}

	public bool Look(Texture texture, FxBlend blend)
	{
		_look = Shaders.Make(texture, blend, _pool.Name + "/" + Child);
		if (_look == null)
		{
			return false;
		}
		if (_renderer != null && !_renderer.WasCollected)
		{
			_renderer.sharedMaterial = _look;
		}
		return true;
	}

	private bool Usable()
	{
		ParticleSystem system = _system;
		if (!NativeObjects.Gone(system) && system.gameObject != null)
		{
			return system.gameObject.activeInHierarchy;
		}
		return false;
	}

	private bool Admit(int priority)
	{
		if (!Usable() && (!_pool.Ensure() || !Usable()))
		{
			Log.For(_pool.ModId).ErrorOnce("visual-particle-system-destroyed-missing-or-inactive", "ForgeVisual particle system " + _pool.Name + "/" + Child + " is destroyed, missing or inactive; its effects are skipped (rebuild the pack's bundle if the prefab is not active).");
			return false;
		}
		int particleCount = _system.particleCount;
		if (_capacity > 0 && particleCount >= _capacity)
		{
			return priority > 0;
		}
		return true;
	}

	internal void Bind(Transform holder)
	{
		Transform transform = holder.Find(Child);
		_system = ((transform != null) ? transform.GetComponent<ParticleSystem>() : null);
		_renderer = ((transform != null) ? transform.GetComponent<ParticleSystemRenderer>() : null);
		if (!(_system == null))
		{
			if (_look != null && _renderer != null)
			{
				_renderer.sharedMaterial = _look;
			}
			_system.Play();
		}
	}

	internal void Clear()
	{
		if (Usable())
		{
			_system.Clear(withChildren: true);
		}
	}
}
