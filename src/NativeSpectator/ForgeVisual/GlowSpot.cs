using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public sealed class GlowSpot
{
	private static readonly List<GlowSpot> Live = new List<GlowSpot>();

	private static readonly int ColorId = Shader.PropertyToID("_Color");

	private readonly GameObject _object;

	private readonly MeshRenderer _renderer;

	private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

	private Color _colour;

	private float _start = -1f;

	private float _seconds;

	private float _size0;

	private float _size1;

	private float _alpha;

	private bool _steady;

	public bool Alive
	{
		get
		{
			if (_object != null)
			{
				return !_object.WasCollected;
			}
			return false;
		}
	}

	public bool Shown
	{
		get
		{
			if (Alive)
			{
				return _object.activeSelf;
			}
			return false;
		}
	}

	private GlowSpot(GameObject o, MeshRenderer r)
	{
		_object = o;
		_renderer = r;
	}

	public static GlowSpot? Create(Transform parent, Vector3 localPosition)
	{
		Material material = Shaders.SpriteMaterial(SpriteSheet.SoftDot, FxBlend.Additive);
		if (material == null)
		{
			return null;
		}
		GameObject gameObject = new GameObject("ForgeVisual.GlowSpot");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = localPosition;
		gameObject.AddComponent<MeshFilter>().sharedMesh = Shaders.Quad();
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = material;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		gameObject.SetActive(value: false);
		return new GlowSpot(gameObject, meshRenderer);
	}

	public void Pulse(Color colour, float seconds, float size0, float size1, float alpha = 0.85f)
	{
		if (Alive)
		{
			_colour = colour;
			_seconds = Math.Max(0.01f, seconds);
			_size0 = size0;
			_size1 = size1;
			_alpha = alpha;
			_steady = false;
			Begin();
		}
	}

	public void Show(Color colour, float size)
	{
		if (Alive)
		{
			_colour = colour;
			_size0 = (_size1 = size);
			_alpha = colour.a;
			_steady = true;
			Begin();
		}
	}

	public void Place(Vector3 position)
	{
		if (Alive)
		{
			_object.transform.position = position;
		}
	}

	public void Hide()
	{
		_start = -1f;
		if (Alive)
		{
			_object.SetActive(value: false);
		}
		Live.Remove(this);
	}

	public void Destroy()
	{
		Hide();
		if (Alive)
		{
			UnityEngine.Object.Destroy(_object);
		}
	}

	private void Begin()
	{
		_start = Scene.Now;
		_object.SetActive(value: true);
		if (!Live.Contains(this))
		{
			Live.Add(this);
		}
		Step(_start);
	}

	private bool Step(float now)
	{
		if (!Alive)
		{
			return false;
		}
		float num = (_steady ? 0f : ((now - _start) / _seconds));
		if (num >= 1f)
		{
			Hide();
			return false;
		}
		float num2 = 1f - (1f - num) * (1f - num);
		Transform transform = _object.transform;
		transform.localScale = Vector3.one * (_size0 + (_size1 - _size0) * num2);
		if (Scene.HasEye)
		{
			Vector3 forward = transform.position - Scene.Eye;
			if (forward.sqrMagnitude > 1E-06f)
			{
				transform.rotation = Quaternion.LookRotation(forward);
			}
		}
		_block.SetColor(ColorId, new Color(_colour.r, _colour.g, _colour.b, _alpha * (1f - num)));
		_renderer.SetPropertyBlock(_block);
		return true;
	}

	internal static void TickAll(float now)
	{
		for (int num = Live.Count - 1; num >= 0; num--)
		{
			if (num < Live.Count)
			{
				Live[num].Step(now);
			}
		}
	}

	internal static void ClearAll()
	{
		for (int num = Live.Count - 1; num >= 0; num--)
		{
			Live[num].Hide();
		}
	}
}
