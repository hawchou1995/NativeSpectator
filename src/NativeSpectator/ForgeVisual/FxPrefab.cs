using System;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

internal sealed class FxPrefab
{
	private const float MaxPlay = 8f;

	private static readonly int ColorId = Shader.PropertyToID("_Color");

	private static readonly int LineEndId = Shader.PropertyToID("_LineEnd");

	private static readonly int LineFadeId = Shader.PropertyToID("_LineFade");

	private readonly GameObject _prefab;

	private readonly float[] _stopped;

	private float _window;

	private readonly HoldBook _book;

	private readonly GameObject?[] _objects;

	private readonly Transform?[] _transforms;

	private readonly ParticleSystem?[] _systems;

	private readonly IntPtr[] _objectAt;

	private readonly IntPtr[] _systemAt;

	private readonly float[] _nextAlive;

	private const float AliveCheck = 0.1f;

	private readonly Renderer[]?[] _renderers;

	private readonly TrailRenderer[]?[] _trails;

	private readonly LineRenderer[]?[] _lines;

	private readonly float[]?[] _trailWidths;

	private readonly float[]?[] _lineWidths;

	private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

	private readonly LaserParts?[] _lasers;

	private readonly int[] _lightPlaces;

	private readonly int[] _lightHandles;

	private int _playing;

	private readonly bool[] _hidden;

	private readonly bool[] _always;

	private readonly bool[] _hold;

	private readonly Vector3[] _centre;

	private readonly float[] _radius;

	private readonly float _reachUnit;

	private int _cullCursor;

	internal string Name { get; }

	internal ModelHandle Model { get; }

	internal FxOptions Options { get; }

	internal FxPrefab(string name, ModelHandle model, FxOptions options)
	{
		Name = name;
		Model = model;
		_prefab = model.Prefab;
		Options = options;
		int num = Math.Max(1, options.Copies);
		_hidden = new bool[num];
		_always = new bool[num];
		_hold = new bool[num];
		_centre = new Vector3[num];
		_radius = new float[num];
		float num2 = ((float.IsNaN(options.DefaultSize) || options.DefaultSize <= 0f) ? 4f : options.DefaultSize);
		Bounds? body = options.Body;
		float reachUnit;
		if (body.HasValue)
		{
			Bounds valueOrDefault = body.GetValueOrDefault();
			reachUnit = valueOrDefault.center.magnitude + valueOrDefault.extents.magnitude;
		}
		else
		{
			reachUnit = num2 * 0.5f;
		}
		_reachUnit = reachUnit;
		_book = new HoldBook(num);
		_objects = new GameObject[num];
		_transforms = new Transform[num];
		_systems = new ParticleSystem[num];
		_objectAt = new IntPtr[num];
		_systemAt = new IntPtr[num];
		_nextAlive = new float[num];
		_renderers = new Renderer[num][];
		_trails = new TrailRenderer[num][];
		_lines = new LineRenderer[num][];
		_trailWidths = new float[num][];
		_lineWidths = new float[num][];
		_stopped = new float[num];
		_lasers = new LaserParts[num];
		_lightPlaces = new int[num];
		_lightHandles = new int[num];
	}

	internal bool Play(Vector3 position, Quaternion rotation, Vector3 scale, Color colour, bool hold, int key, float stretch = 1f, bool head = true)
	{
		float now = Scene.Now;
		if (hold)
		{
			int num = _book.Find(key);
			if (num >= 0 && Ready(num))
			{
				_book.Extend(num, now, Options.HoldSeconds);
				Place(num, position, rotation, scale, colour, stretch, head);
				if (!_hidden[num])
				{
					Light(num, position, scale, colour, hold: true, now);
				}
				return true;
			}
		}
		int num2 = _book.Take(_hold, hold);
		if (num2 < 0)
		{
			Plugin.Logger.ErrorOnce("visual-effect-copies-all-held", "ForgeVisual effect " + Name + " has all " + _book.Copies + " copies held by other keys; a further hold was not played (raise the effect's Copies).");
			return false;
		}
		if (!Ready(num2) && !Make(num2))
		{
			return false;
		}
		bool flag = _book.Playing(num2);
		_book.Start(num2, key, now, hold ? Options.HoldSeconds : _window);
		_stopped[num2] = 0f;
		_nextAlive[num2] = 0f;
		_hold[num2] = hold;
		if (_hidden[num2])
		{
			Show(num2, resume: false);
		}
		Place(num2, position, rotation, scale, colour, stretch, head);
		_always[num2] = Options.Line || (Options.AlwaysDraw ?? (_radius[num2] >= 10f));
		GameObject gameObject = _objects[num2];
		ParticleSystem? obj = _systems[num2];
		gameObject.SetActive(value: true);
		obj.Clear(withChildren: true);
		obj.Play(withChildren: true);
		TrailRenderer[] array = _trails[num2];
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Clear();
		}
		_lightPlaces[num2] = -1;
		_lightHandles[num2] = 0;
		Light(num2, position, scale, colour, hold, now);
		if (!flag)
		{
			_playing++;
		}
		return true;
	}

	private void Light(int copy, Vector3 position, Vector3 scale, Color colour, bool hold, float now)
	{
		PointLightSpec? light = Options.Light;
		if (light.HasValue)
		{
			PointLightSpec spec = light.GetValueOrDefault();
			float reach = (Options.Line ? 1f : (scale.x / Options.BaseScale));
			if (hold)
			{
				FxLights.Hold(in spec, ref _lightPlaces[copy], ref _lightHandles[copy], position, colour, reach, now);
			}
			else
			{
				FxLights.Flash(in spec, Options.LightDelay, position, colour, reach, now);
			}
		}
	}

	private void Place(int copy, Vector3 position, Quaternion rotation, Vector3 scale, Color colour, float stretch, bool head)
	{
		Transform? obj = _transforms[copy];
		obj.SetPositionAndRotation(position - rotation * (Options.Centre * scale.x), rotation);
		obj.localScale = scale;
		_centre[copy] = position;
		_radius[copy] = _reachUnit * Mathf.Abs(scale.x);
		_lasers[copy]?.Stretch(stretch, Fx.LineLength(this), head);
		_block.SetColor(ColorId, colour);
		if (Options.EndFade > 0f)
		{
			float z = ((_lasers[copy] != null) ? (stretch * Fx.LineLength(this) * scale.x) : (scale.z * Fx.LineLength(this)));
			_block.SetVector(LineEndId, position + rotation * new Vector3(0f, 0f, z));
			_block.SetFloat(LineFadeId, head ? 0f : Options.EndFade);
		}
		Renderer[] array = _renderers[copy];
		for (int i = 0; i < array.Length; i++)
		{
			array[i].SetPropertyBlock(_block);
		}
		if (Options.LaserTile > 0f)
		{
			_lasers[copy]?.Tile(stretch * Fx.LineLength(this) * scale.x / Options.LaserTile);
		}
		Widen(_trails[copy], _trailWidths[copy], scale.x);
		Widen(_lines[copy], _lineWidths[copy], scale.x);
	}

	private static void Widen(TrailRenderer[] trails, float[] authored, float width)
	{
		for (int i = 0; i < trails.Length; i++)
		{
			trails[i].widthMultiplier = authored[i] * width;
		}
	}

	private static void Widen(LineRenderer[] lines, float[] authored, float width)
	{
		for (int i = 0; i < lines.Length; i++)
		{
			lines[i].widthMultiplier = authored[i] * width;
		}
	}

	private bool Ready(int copy)
	{
		if (!NativeObjects.GoneAt(_objectAt[copy]))
		{
			return !NativeObjects.GoneAt(_systemAt[copy]);
		}
		return false;
	}

	internal void Forget()
	{
		for (int i = 0; i < _objects.Length; i++)
		{
			Renderer[] array = _renderers[i];
			if (array == null || !Ready(i))
			{
				continue;
			}
			for (int j = 0; j < array.Length; j++)
			{
				if (!(array[j] != null))
				{
					UnityEngine.Object.Destroy(_objects[i]);
					_objects[i] = null;
					_objectAt[i] = IntPtr.Zero;
					if (_book.Playing(i))
					{
						_book.Finished(i);
						_playing--;
					}
					break;
				}
			}
		}
	}

	private bool Make(int copy)
	{
		GameObject gameObject = null;
		try
		{
			gameObject = UnityEngine.Object.Instantiate(_prefab, Fx.Root().transform, worldPositionStays: false);
			gameObject.name = Name;
			if (_window <= 0f)
			{
				_window = ((Options.Seconds > 0f) ? Options.Seconds : Math.Min(FxLayers.Longest(gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true)), 8f));
			}
			gameObject.SetActive(value: false);
			_objects[copy] = gameObject;
			_transforms[copy] = gameObject.transform;
			ParticleSystem particleSystem = (_systems[copy] = gameObject.GetComponent<ParticleSystem>());
			_systemAt[copy] = ((particleSystem == null) ? IntPtr.Zero : particleSystem.Pointer);
			_renderers[copy] = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
			TrailRenderer[] array = (_trails[copy] = gameObject.GetComponentsInChildren<TrailRenderer>(includeInactive: true));
			LineRenderer[] array2 = (_lines[copy] = gameObject.GetComponentsInChildren<LineRenderer>(includeInactive: true));
			float[] array3 = (_trailWidths[copy] = new float[array.Length]);
			float[] array4 = (_lineWidths[copy] = new float[array2.Length]);
			for (int i = 0; i < array.Length; i++)
			{
				array3[i] = array[i].widthMultiplier;
			}
			for (int j = 0; j < array2.Length; j++)
			{
				array4[j] = array2[j].widthMultiplier;
			}
			if (Options.LaserBodies != null)
			{
				_lasers[copy] = new LaserParts(gameObject.transform, Options, Name);
			}
			if (_book.Playing(copy))
			{
				_book.Finished(copy);
				_playing--;
			}
			_hidden[copy] = false;
			_objectAt[copy] = gameObject.Pointer;
			return true;
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-effect-make-failed", "ForgeVisual effect " + Name + " could not be made: " + ex);
			if (gameObject != null)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
			_objects[copy] = null;
			_objectAt[copy] = IntPtr.Zero;
			return false;
		}
	}

	internal void Tick(float now)
	{
		if (_playing == 0)
		{
			return;
		}
		for (int i = 0; i < _objects.Length; i++)
		{
			if (!_book.Playing(i))
			{
				continue;
			}
			ParticleSystem particleSystem = _systems[i];
			if (!Ready(i))
			{
				_book.Finished(i);
				_playing--;
				continue;
			}
			if (_hidden[i])
			{
				if (_book.Expired(i, now))
				{
					particleSystem.Clear(withChildren: true);
					_objects[i].SetActive(value: false);
					_book.Finished(i);
					_playing--;
				}
				continue;
			}
			if (_book.Expired(i, now))
			{
				particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
				_stopped[i] = now;
			}
			if (_stopped[i] <= 0f || now - _stopped[i] < Options.Linger)
			{
				if (now < _nextAlive[i])
				{
					continue;
				}
				_nextAlive[i] = now + 0.1f;
				if (particleSystem.IsAlive(withChildren: true))
				{
					continue;
				}
			}
			particleSystem.Clear(withChildren: true);
			_objects[i].SetActive(value: false);
			_book.Finished(i);
			_playing--;
		}
	}

	internal bool Cull(ref int budget)
	{
		if (_playing == 0)
		{
			_cullCursor = 0;
			return true;
		}
		Vector3 eye = Scene.Eye;
		Vector3 eyeForward = Scene.EyeForward;
		float tanCone = Scene.TanCone;
		float limit = ((Options.CullDistance > 0f) ? Options.CullDistance : FxCulling.Distance);
		while (_cullCursor < _objects.Length)
		{
			if (budget <= 0)
			{
				return false;
			}
			int num = _cullCursor++;
			if (!_book.Playing(num) || !_book.Emitting(num) || !Ready(num))
			{
				continue;
			}
			budget--;
			Vector3 vector = _centre[num];
			bool flag = !_always[num] && CullMath.Hidden(_hidden[num], vector.x - eye.x, vector.y - eye.y, vector.z - eye.z, _radius[num], limit, eyeForward.x, eyeForward.y, eyeForward.z, tanCone);
			if (flag != _hidden[num])
			{
				if (flag)
				{
					Hide(num);
				}
				else
				{
					Show(num, resume: true);
				}
			}
		}
		_cullCursor = 0;
		return true;
	}

	internal void ShowAll()
	{
		for (int i = 0; i < _objects.Length; i++)
		{
			if (_hidden[i] && _book.Playing(i) && _book.Emitting(i) && Ready(i))
			{
				Show(i, resume: true);
			}
		}
	}

	private void Hide(int copy)
	{
		_hidden[copy] = true;
		_systems[copy].Pause(withChildren: true);
		SetDrawn(copy, on: false);
	}

	private void Show(int copy, bool resume)
	{
		_hidden[copy] = false;
		SetDrawn(copy, on: true);
		if (resume)
		{
			_systems[copy].Play(withChildren: true);
		}
	}

	private void SetDrawn(int copy, bool on)
	{
		Renderer[] array = _renderers[copy];
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] != null)
			{
				array[i].enabled = on;
			}
		}
	}

	internal void Release(int key)
	{
		int num = _book.Find(key);
		if (num >= 0)
		{
			_book.Finished(num);
			_playing--;
			if (Ready(num))
			{
				_systems[num].Clear(withChildren: true);
				_objects[num].SetActive(value: false);
			}
		}
	}

	internal void Clear()
	{
		for (int i = 0; i < _objects.Length; i++)
		{
			if (_book.Playing(i))
			{
				_book.Finished(i);
				if (Ready(i))
				{
					_systems[i].Clear(withChildren: true);
					_objects[i].SetActive(value: false);
				}
			}
		}
		_playing = 0;
	}
}
