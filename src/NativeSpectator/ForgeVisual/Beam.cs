using System;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public sealed class Beam
{
	private static readonly int ColorId = Shader.PropertyToID("_Color");

	private static readonly int HotId = Shader.PropertyToID("_Hot");

	private static readonly int StateId = Shader.PropertyToID("_State");

	private static readonly int ShapeId = Shader.PropertyToID("_Shape");

	private static readonly int RevealId = Shader.PropertyToID("_Reveal");

	private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();

	private readonly GameObject _object;

	private readonly LineRenderer _core;

	private readonly LineRenderer _glow;

	private readonly MeshRenderer _flare;

	private Vector3 _from;

	private Vector3 _to;

	private float _born;

	private int _key;

	internal bool Live;

	public BeamStyle Style { get; internal set; }

	public Color Colour { get; set; }

	public Color Hot { get; set; }

	public float Opacity { get; set; } = 1f;

	public float Width { get; set; } = 1f;

	public float CoreScale { get; set; } = 1f;

	public float FlareScale { get; set; } = 1f;

	public float CoreLevel { get; set; } = 1f;

	public float GlowLevel { get; set; } = 1f;

	public float FlareLevel { get; set; } = 1f;

	public float GlowWidthScale { get; set; } = 1f;

	public bool Visible { get; private set; }

	public bool Alive
	{
		get
		{
			if (Live && _object != null)
			{
				return !_object.WasCollected;
			}
			return false;
		}
	}

	internal GameObject Object => _object;

	internal Beam(GameObject o, LineRenderer core, LineRenderer glow, MeshRenderer flare)
	{
		_object = o;
		_core = core;
		_glow = glow;
		_flare = flare;
	}

	public void Show(Vector3 from, Vector3 to)
	{
		if (Alive)
		{
			_from = from;
			_to = to;
			_core.SetPosition(0, from);
			_core.SetPosition(1, to);
			_glow.SetPosition(0, from);
			_glow.SetPosition(1, to);
			if (!Visible)
			{
				Visible = true;
				_object.SetActive(value: true);
			}
			if (Recording.Watched)
			{
				ShownEffect effect = new ShownEffect(ShownKind.Beam, 0, _key, from, to, Width, Colour, head: true, Opacity, 0f, Style);
				Recording.Effect(in effect);
			}
			Draw(Scene.Now);
		}
	}

	public void Hide()
	{
		if (Visible && Recording.Watched)
		{
			ShownEffect effect = new ShownEffect(ShownKind.Release, 0, _key, default(Vector3), default(Vector3), float.NaN, Colour);
			Recording.Effect(in effect);
		}
		Visible = false;
		if (_object != null && !_object.WasCollected)
		{
			_object.SetActive(value: false);
		}
	}

	public void Release()
	{
		Beams.Release(this);
	}

	internal void Begin(BeamStyle style, Color colour)
	{
		Style = style;
		Colour = colour;
		Hot = Color.Lerp(colour, Color.white, 0.65f);
		float num2 = (CoreScale = 1f);
		float num4 = (GlowWidthScale = num2);
		float num6 = (FlareLevel = num4);
		float num8 = (GlowLevel = num6);
		float num10 = (CoreLevel = num8);
		float num12 = (FlareScale = num10);
		float opacity = (Width = num12);
		Opacity = opacity;
		_born = Scene.Now;
		_key = Fx.NewKey();
		Visible = false;
		Live = true;
		_object.SetActive(value: false);
	}

	internal void Draw(float now)
	{
		if (!Visible)
		{
			return;
		}
		float x = now - _born;
		float magnitude = (_to - _from).magnitude;
		float w = (Style.Column ? 0f : 1f);
		float num = (Scene.HasEye ? DistanceToSegment(Scene.Eye, _from, _to) : 10f);
		_core.widthMultiplier = Math.Max(Style.CoreWidth, num * Style.CorePerMetre) * Width * CoreScale;
		_glow.widthMultiplier = Style.GlowWidth * Width * GlowWidthScale;
		Block.SetFloat(RevealId, 0f);
		Block.SetColor(ColorId, Colour);
		Block.SetColor(HotId, Hot);
		Block.SetVector(StateId, new Vector4(x, 0f, 0f, Style.CoreOpacity * Opacity * CoreLevel));
		Block.SetVector(ShapeId, new Vector4(magnitude, 0f, Style.CoreSharpness, w));
		_core.SetPropertyBlock(Block);
		Block.SetVector(StateId, new Vector4(x, 0f, 0f, Style.GlowOpacity * Opacity * GlowLevel));
		Block.SetVector(ShapeId, new Vector4(magnitude, 0f, Style.GlowSharpness, w));
		_glow.SetPropertyBlock(Block);
		bool flag = Style.FlareSize > 0f;
		if (_flare.enabled != flag)
		{
			_flare.enabled = flag;
		}
		if (!flag)
		{
			return;
		}
		Vector3 vector = (Style.FlareAtEnd ? _to : _from);
		Transform transform = _flare.transform;
		vector += Vector3.up * Style.FlareLift;
		transform.position = vector;
		if (Scene.HasEye)
		{
			Vector3 forward = vector - Scene.Eye;
			if (forward.sqrMagnitude > 0.0001f)
			{
				transform.rotation = Quaternion.LookRotation(forward);
			}
		}
		transform.localScale = Vector3.one * (Style.FlareSize * FlareScale);
		Block.SetVector(StateId, new Vector4(x, 0f, 0f, Style.FlareOpacity * Opacity * FlareLevel));
		Block.SetVector(ShapeId, new Vector4(0f, 2f, 0f, 0f));
		_flare.SetPropertyBlock(Block);
	}

	private static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
	{
		Vector3 vector = b - a;
		float num = ((vector.sqrMagnitude > 1E-06f) ? Mathf.Clamp01(Vector3.Dot(p - a, vector) / vector.sqrMagnitude) : 0f);
		return (a + vector * num - p).magnitude;
	}
}
