using System;
using System.Collections.Generic;
using ForgeUI;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public sealed class GroundMarker
{
	private static readonly int ColorId = Shader.PropertyToID("_Color");

	private static readonly int HotId = Shader.PropertyToID("_Hot");

	private static readonly int StateId = Shader.PropertyToID("_State");

	private static readonly int ShapeId = Shader.PropertyToID("_Shape");

	private static readonly int StyleId = Shader.PropertyToID("_Style");

	private static readonly int RevealId = Shader.PropertyToID("_Reveal");

	private static readonly List<GroundMarker> Live = new List<GroundMarker>();

	private static readonly List<GroundLay> Layers = new List<GroundLay>();

	private static readonly Stack<GroundMarker> Free = new Stack<GroundMarker>();

	private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();

	private const float RelayMetres = 0.15f;

	private const float RelaySeconds = 0.05f;

	private readonly GameObject _object;

	private readonly MeshFilter _filter;

	private readonly MeshRenderer _renderer;

	private GroundLay _lay;

	private Vector3 _laidAt;

	private float _born;

	private float _laidTime;

	private float _last;

	private float _ping;

	private float _blinkAt = float.NegativeInfinity;

	private float _reach;

	private bool _live;

	private Vector3 _forward;

	private float _halfLength;

	private bool _chevrons;

	public GroundMarkerStyle Style { get; private set; }

	public float Radius { get; private set; }

	public Color Colour { get; set; }

	public Color Hot { get; set; }

	public float Opacity { get; set; } = 1f;

	public float Remaining { get; set; } = 1f;

	public float Urgency { get; set; }

	public float PingRate { get; set; }

	public float SweepSeconds { get; set; }

	public bool Alive
	{
		get
		{
			if (_live && _object != null)
			{
				return !_object.WasCollected;
			}
			return false;
		}
	}

	public Vector3 Centre => _laidAt;

	private GroundMarker(GameObject o, MeshFilter f, MeshRenderer r)
	{
		_object = o;
		_filter = f;
		_renderer = r;
	}

	public static GroundMarker? Place(Vector3 centre, float radius, Color colour, GroundMarkerStyle style, float reach = float.NaN)
	{
		return Lay(centre, radius, 0f, Vector3.forward, chevrons: false, colour, style, reach);
	}

	public static GroundMarker? PlaceStrip(Vector3 centre, Vector3 forward, float halfWidth, float halfLength, Color colour, GroundMarkerStyle style, bool chevrons = false)
	{
		return Lay(centre, halfWidth, Math.Max(0.05f, halfLength), forward, chevrons, colour, style, float.NaN);
	}

	private static GroundMarker? Lay(Vector3 centre, float radius, float halfLength, Vector3 forward, bool chevrons, Color colour, GroundMarkerStyle style, float reach)
	{
		Material material = Shaders.Marker();
		if (material == null)
		{
			return null;
		}
		GroundMarker groundMarker = Rent(material);
		radius = Math.Max(0.05f, radius);
		groundMarker._halfLength = halfLength;
		groundMarker._forward = forward;
		groundMarker._chevrons = chevrons;
		bool flag = style == GroundMarkerStyle.Countdown;
		groundMarker._reach = ((!float.IsNaN(reach)) ? Math.Max(1f, reach) : (flag ? 1.32f : 1.26f));
		groundMarker.Style = style;
		groundMarker.Radius = radius;
		groundMarker.Colour = colour;
		groundMarker.Hot = Color.Lerp(colour, Color.white, flag ? 0.65f : 0.5f);
		groundMarker.Opacity = 1f;
		groundMarker.Remaining = 1f;
		groundMarker.Urgency = 0f;
		groundMarker.PingRate = 0f;
		groundMarker.SweepSeconds = ((flag || style == GroundMarkerStyle.Reticle) ? 0f : 0.6f);
		groundMarker._born = (groundMarker._last = Scene.Now);
		groundMarker._ping = 0f;
		groundMarker._blinkAt = float.NegativeInfinity;
		groundMarker._lay = Layer(style, Math.Max(radius, halfLength) * groundMarker._reach, halfLength > 0f);
		groundMarker._lay.InUse = true;
		groundMarker._filter.sharedMesh = groundMarker._lay.Mesh;
		groundMarker.Relay(centre, Scene.Now);
		groundMarker._live = true;
		groundMarker._object.SetActive(value: true);
		Live.Add(groundMarker);
		groundMarker.Draw(Scene.Now);
		return groundMarker;
	}

	public void Blink()
	{
		_blinkAt = Scene.Now;
	}

	public void Move(Vector3 centre)
	{
		if (Alive)
		{
			float now = Scene.Now;
			if ((centre - _laidAt).sqrMagnitude > 0.0225f && now - _laidTime >= 0.05f)
			{
				Relay(centre, now);
			}
			else
			{
				_object.transform.position = new Vector3(centre.x, _laidAt.y, centre.z);
			}
		}
	}

	public void Remove()
	{
		if (_live)
		{
			_live = false;
			_lay.InUse = false;
			Live.Remove(this);
			if (_object != null && !_object.WasCollected)
			{
				_object.SetActive(value: false);
				Free.Push(this);
			}
		}
	}

	private void Relay(Vector3 centre, float now)
	{
		if (_halfLength > 0f)
		{
			_lay.LayStrip(centre, _forward, Radius, _halfLength, Radius * (_reach - 1f));
		}
		else
		{
			_lay.Lay(centre, Radius, Radius * _reach);
		}
		_laidAt = centre;
		_laidTime = now;
		_object.transform.position = centre;
	}

	private void Draw(float now)
	{
		float num = now - _born;
		_ping = MarkerMath.Advance(_ping, PingRate, Math.Min(now - _last, 0.1f));
		_last = now;
		float value = 0f;
		if (Scene.HasEye)
		{
			Vector3 position = _object.transform.position;
			Vector3 eye = Scene.Eye;
			value = MarkerMath.Reveal(new Vector2(eye.x - position.x, eye.z - position.z).magnitude, eye.y - position.y, Math.Max(Radius, _halfLength) * _reach);
		}
		Block.SetFloat(RevealId, value);
		Block.SetColor(ColorId, Colour);
		Block.SetColor(HotId, Hot);
		Block.SetVector(StateId, new Vector4(num, _ping, Urgency, Opacity));
		Block.SetVector(ShapeId, new Vector4(Radius, 1f, Ease.Clamp01(Remaining), MarkerMath.Blink(now - _blinkAt)));
		Block.SetVector(StyleId, new Vector4((float)Style, MarkerMath.Sweep(num, SweepSeconds), _halfLength / Radius, _chevrons ? 1f : 0f));
		_renderer.SetPropertyBlock(Block);
	}

	private static GroundMarker Rent(Material material)
	{
		while (Free.Count > 0)
		{
			GroundMarker groundMarker = Free.Pop();
			if (groundMarker._object != null && !groundMarker._object.WasCollected)
			{
				return groundMarker;
			}
		}
		GameObject gameObject = new GameObject("ForgeVisual.GroundMarker");
		UnityEngine.Object.DontDestroyOnLoad(gameObject);
		MeshFilter f = gameObject.AddComponent<MeshFilter>();
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = material;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		return new GroundMarker(gameObject, f, meshRenderer);
	}

	private static GroundLay Layer(GroundMarkerStyle style, float extent, bool strip)
	{
		int num;
		int num2;
		if (!strip)
		{
			switch (style)
			{
			case GroundMarkerStyle.Countdown:
				num = 64;
				num2 = Math.Clamp((int)Math.Ceiling(extent / 0.2f), 6, 24);
				break;
			case GroundMarkerStyle.Reticle:
				num = 32;
				num2 = 3;
				break;
			default:
				num = 48;
				num2 = Math.Clamp((int)Math.Ceiling(extent / 0.4f), 5, 16);
				break;
			}
		}
		else
		{
			num = 96;
			num2 = Math.Clamp((int)Math.Ceiling(extent / 0.6f), 5, 20);
		}
		foreach (GroundLay layer in Layers)
		{
			if (!layer.InUse && layer.Spokes == num && layer.Rings == num2)
			{
				return layer;
			}
		}
		GroundLay groundLay = new GroundLay("ForgeVisual ground mark " + num + "x" + num2, num, num2);
		Layers.Add(groundLay);
		return groundLay;
	}

	internal static void TickAll(float now)
	{
		for (int num = Live.Count - 1; num >= 0; num--)
		{
			GroundMarker groundMarker = Live[num];
			if (groundMarker._object == null || groundMarker._object.WasCollected)
			{
				groundMarker._live = false;
				groundMarker._lay.InUse = false;
				Live.RemoveAt(num);
			}
			else
			{
				groundMarker.Draw(now);
			}
		}
	}

	internal static void ClearAll()
	{
		for (int num = Live.Count - 1; num >= 0; num--)
		{
			Live[num].Remove();
		}
	}
}
