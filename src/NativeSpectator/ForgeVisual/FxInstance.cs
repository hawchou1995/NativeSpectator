using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeVisual;

public sealed class FxInstance
{
	private const int StateCapacity = 4;

	private readonly ModelHandle _model;

	private readonly Color? _tint;

	private readonly GameObject _object;

	private readonly Transform _transform;

	private readonly ParticleSystem _system;

	private readonly ParticleSystem[] _layers;

	private readonly string[] _names;

	private readonly bool[] _muted;

	private readonly float _round;

	private float _stopAt;

	private readonly GameObject?[] _states = new GameObject[4];

	private readonly string?[] _stateNames = new string[4];

	private bool _held;

	private bool _reserved;

	private bool _started;

	private string? _emitPrefix;

	private bool _emitOn;

	internal static readonly FxInstance Blank = new FxInstance();

	internal bool Valid => _object != null;

	public bool Free
	{
		get
		{
			if (!_reserved && !_held)
			{
				if (_started && Valid)
				{
					return !_system.IsAlive(withChildren: true);
				}
				return true;
			}
			return false;
		}
	}

	private FxInstance()
	{
		_model = null;
		_object = null;
		_transform = null;
		_system = null;
		_layers = Array.Empty<ParticleSystem>();
		_names = Array.Empty<string>();
		_muted = Array.Empty<bool>();
	}

	internal FxInstance(ModelHandle model, Color? tint, GameObject gameObject)
	{
		_model = model;
		_tint = tint;
		_object = gameObject;
		_transform = gameObject.transform;
		_system = gameObject.GetComponent<ParticleSystem>() ?? throw new InvalidOperationException(model.Name + " has no ParticleSystem at its root.");
		Il2CppArrayBase<ParticleSystem> componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		_layers = new ParticleSystem[componentsInChildren.Length];
		_names = new string[componentsInChildren.Length];
		_muted = new bool[componentsInChildren.Length];
		_round = FxLayers.Longest(componentsInChildren);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			ParticleSystem particleSystem = (_layers[i] = componentsInChildren[i]);
			_names[i] = particleSystem.name;
			if (tint.HasValue)
			{
				Color valueOrDefault = tint.GetValueOrDefault();
				Tint(particleSystem, valueOrDefault);
			}
		}
		foreach (Light componentsInChild in gameObject.GetComponentsInChildren<Light>(includeInactive: true))
		{
			if (!(componentsInChild == null))
			{
				GameObject gameObject2 = componentsInChild.gameObject;
				if (gameObject2.Pointer != gameObject.Pointer && gameObject2.GetComponent<ParticleSystem>() == null)
				{
					UnityEngine.Object.DestroyImmediate(gameObject2);
				}
				else
				{
					UnityEngine.Object.DestroyImmediate(componentsInChild);
				}
			}
		}
		_object.SetActive(value: false);
	}

	internal bool Is(ModelHandle model, Color? tint)
	{
		if (_model == model)
		{
			return Nullable.Equals(_tint, tint);
		}
		return false;
	}

	internal FxInstance Reserve()
	{
		ClearState();
		for (int i = 0; i < _layers.Length; i++)
		{
			SetEmission(i, on: true);
		}
		_emitPrefix = null;
		_reserved = true;
		_held = false;
		_started = false;
		_stopAt = 0f;
		return this;
	}

	internal void Tick(float now)
	{
		if (!(_stopAt <= 0f) && !(now < _stopAt))
		{
			_stopAt = 0f;
			if (Valid)
			{
				_system.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
			}
		}
	}

	public FxInstance Hold()
	{
		_held = true;
		_stopAt = 0f;
		return this;
	}

	public void Place(Vector3 position, Quaternion rotation, float scale = 1f)
	{
		if (Valid)
		{
			_transform.SetPositionAndRotation(position, rotation);
			_transform.localScale = new Vector3(scale, scale, scale);
		}
	}

	public void Stretch(Vector3 start, Vector3 end)
	{
		if (Valid)
		{
			Vector3 forward = end - start;
			float magnitude = forward.magnitude;
			_transform.SetPositionAndRotation(start, (magnitude > 0.0001f) ? Quaternion.LookRotation(forward) : Quaternion.identity);
			_transform.localScale = new Vector3(1f, 1f, Mathf.Max(magnitude, 0.001f));
		}
	}

	public void Emit(string prefix, bool on)
	{
		if (_emitPrefix == prefix && _emitOn == on)
		{
			return;
		}
		_emitPrefix = prefix;
		_emitOn = on;
		for (int i = 0; i < _layers.Length; i++)
		{
			if (_names[i].StartsWith(prefix, StringComparison.Ordinal))
			{
				SetEmission(i, on);
			}
		}
	}

	private void SetEmission(int index, bool on)
	{
		if (_muted[index] != !on)
		{
			_muted[index] = !on;
			_layers[index].emission.enabled = on;
		}
	}

	public void Start()
	{
		_started = true;
		_reserved = false;
		if (Valid)
		{
			_object.SetActive(value: true);
			_system.Clear(withChildren: true);
			_system.Play(withChildren: true);
			_stopAt = (_held ? 0f : (Scene.Now + Math.Max(_round, 0.01f)));
		}
	}

	public void Keep()
	{
		if (!_started)
		{
			Start();
		}
	}

	public void Release()
	{
		_reserved = false;
		if (_held)
		{
			_held = false;
			_stopAt = 0f;
			if (_started && Valid)
			{
				_system.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
			}
		}
	}

	public void PlayState(string child)
	{
		if (!Valid)
		{
			return;
		}
		int num = -1;
		for (int i = 0; i < 4; i++)
		{
			if (string.Equals(_stateNames[i], child, StringComparison.Ordinal))
			{
				num = i;
				break;
			}
			if (num < 0 && _stateNames[i] == null)
			{
				num = i;
			}
		}
		if (num < 0)
		{
			throw new InvalidOperationException(_model.Name + " plays more than " + 4 + " states.");
		}
		Transform transform = _transform.Find(child);
		if (transform == null)
		{
			throw new InvalidOperationException(_model.Name + " has no state child '" + child + "'.");
		}
		ParticleSystem obj = transform.GetComponent<ParticleSystem>() ?? throw new InvalidOperationException(_model.Name + " state '" + child + "' has no ParticleSystem.");
		transform.gameObject.SetActive(value: true);
		obj.Clear(withChildren: true);
		obj.Play(withChildren: true);
		_states[num] = transform.gameObject;
		_stateNames[num] = child;
	}

	public void ClearState()
	{
		for (int i = 0; i < 4; i++)
		{
			GameObject gameObject = _states[i];
			_states[i] = null;
			_stateNames[i] = null;
			if ((object)gameObject != null && gameObject != null)
			{
				gameObject.SetActive(value: false);
			}
		}
	}

	public void Kill()
	{
		ClearState();
		_held = (_reserved = (_started = false));
		_stopAt = 0f;
		if (Valid)
		{
			_system.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			_object.SetActive(value: false);
		}
	}

	private static void Tint(ParticleSystem layer, Color tint)
	{
		ParticleSystem.MainModule main = layer.main;
		ParticleSystem.MinMaxGradient startColor = main.startColor;
		startColor.m_ColorMin *= tint;
		startColor.m_ColorMax *= tint;
		main.startColor = startColor;
	}
}
