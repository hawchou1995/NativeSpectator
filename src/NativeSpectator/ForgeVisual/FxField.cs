using System;
using UnityEngine;

namespace ForgeVisual;

public sealed class FxField
{
	private const int Growth = 4;

	private readonly FxHandle _fx;

	private readonly int[] _keys;

	private readonly Vector3[] _points;

	private readonly Vector3 _up;

	private readonly float _size;

	private int _shown;

	private float _started = -1f;

	public float GrowSeconds { get; set; }

	internal FxField(FxHandle fx, Vector3[] points, Vector3 up, float size)
	{
		_fx = fx;
		_points = points;
		_keys = new int[points.Length];
		for (int i = 0; i < _keys.Length; i++)
		{
			_keys[i] = Fx.NewKey();
		}
		_up = up;
		_size = size;
	}

	public void Hold()
	{
		if (_started < 0f)
		{
			_started = Scene.Now;
		}
		int val = ((GrowSeconds > 0f) ? ((int)Math.Ceiling((float)_points.Length * (Scene.Now - _started) / GrowSeconds)) : _points.Length);
		_shown = Math.Min(Math.Min(_points.Length, val), _shown + 4);
		for (int i = 0; i < _shown; i++)
		{
			Fx.Hold(_fx, _keys[i], _points[i], _up, _size, Color.white);
		}
	}
}
