using System;
using UnityEngine;

namespace ForgeVisual;

internal sealed class LaserParts
{
	private readonly Transform _head;

	private readonly ParticleSystemRenderer[] _bodies;

	private readonly float[] _lengthScale;

	private readonly bool[] _billboard;

	private readonly ParticleSystemRenderer[] _headRenderers;

	private readonly MaterialPropertyBlock _tiling = new MaterialPropertyBlock();

	private static readonly int TilingId = Shader.PropertyToID("_MainTex_ST");

	private bool _headShown = true;

	internal LaserParts(Transform copy, FxOptions options, string effect)
	{
		_head = copy.Find(options.LaserHead) ?? throw new InvalidOperationException(effect + " has no laser head " + options.LaserHead);
		_headRenderers = _head.GetComponentsInChildren<ParticleSystemRenderer>(includeInactive: true);
		string[] laserBodies = options.LaserBodies;
		_bodies = new ParticleSystemRenderer[laserBodies.Length];
		_lengthScale = new float[laserBodies.Length];
		_billboard = new bool[laserBodies.Length];
		for (int i = 0; i < laserBodies.Length; i++)
		{
			Transform transform = copy.Find(laserBodies[i]) ?? throw new InvalidOperationException(effect + " has no laser body " + laserBodies[i]);
			_bodies[i] = transform.GetComponent<ParticleSystemRenderer>() ?? throw new InvalidOperationException(effect + " laser body " + laserBodies[i] + " has no particle renderer");
			_lengthScale[i] = _bodies[i].lengthScale;
			_billboard[i] = _bodies[i].renderMode == ParticleSystemRenderMode.Stretch;
		}
	}

	internal void Stretch(float stretch, float authored, bool head)
	{
		if (head != _headShown)
		{
			_headShown = head;
			for (int i = 0; i < _headRenderers.Length; i++)
			{
				_headRenderers[i].enabled = head;
			}
		}
		_head.localPosition = new Vector3(0f, 0f, stretch * authored);
		for (int j = 0; j < _bodies.Length; j++)
		{
			if (_billboard[j])
			{
				_bodies[j].lengthScale = _lengthScale[j] * stretch;
				continue;
			}
			Transform transform = _bodies[j].transform;
			Vector3 localScale = transform.localScale;
			transform.localScale = new Vector3(stretch, localScale.y, localScale.z);
		}
	}

	internal void Tile(float repeats)
	{
		for (int i = 0; i < _bodies.Length; i++)
		{
			_bodies[i].GetPropertyBlock(_tiling);
			_tiling.SetVector(TilingId, new Vector4(Mathf.Max(1f, Mathf.Round(repeats)), 1f, repeats * 0.61f + (float)i * 0.37f, 0f));
			_bodies[i].SetPropertyBlock(_tiling);
		}
	}
}
