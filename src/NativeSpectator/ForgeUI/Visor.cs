using System;
using System.Collections.Generic;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public sealed class Visor
{
	private const float CrackSide = 0.75f;

	private static readonly Color DefaultTint = new Color(0.05f, 0.08f, 0.11f, 1f);

	private static readonly Color Red = new Color(0.95f, 0.22f, 0.12f, 1f);

	private static readonly Color Line = new Color(0.85f, 0.95f, 0.98f, 1f);

	private readonly ScreenLayer.User _user = new ScreenLayer.User();

	private readonly GameObject?[] _crackPieces = new GameObject[3];

	private readonly Material?[] _crackMaterials = new Material[3];

	private readonly Color[] _crackShown = new Color[3];

	private readonly GameObject?[] _lineSets = new GameObject[2];

	private readonly Material?[,] _lineMaterials = new Material[2, 3];

	private readonly Color[,] _lineShown = new Color[2, 3];

	private GameObject? _group;

	private GameObject? _frame;

	private readonly List<Texture2D> _textures = new List<Texture2D>();

	private ScreenEffect _shade;

	private float _interferenceAt = -10f;

	private float _interferenceStrength;

	private float _interferenceSeconds = 0.25f;

	private float _sweepAt = -10f;

	private float _sweepSeconds = 1f;

	private float _dropShown = -1f;

	private ScreenCorner _cornerShown = (ScreenCorner)255;

	private int _generation = -1;

	private bool _failed;

	private bool _hasCracks;

	public string Id { get; }

	public string? CracksPicture { get; set; }

	internal Visor(string id)
	{
		Id = id;
	}

	public bool Warm()
	{
		if (!Build() || !ScreenStack.Warm())
		{
			return false;
		}
		ScreenOverlays.Active(_group, on: true);
		ScreenLayer.RenderOnce();
		ScreenOverlays.Active(_group, on: false);
		return true;
	}

	public void Interfere(float strength, float seconds = 0.25f)
	{
		_interferenceAt = Frame.GameTime;
		_interferenceStrength = Ease.Clamp01(strength);
		_interferenceSeconds = Math.Max(0.05f, seconds);
	}

	public void Sweep(float seconds)
	{
		_sweepAt = Frame.GameTime;
		_sweepSeconds = Math.Max(0.1f, seconds);
	}

	public void Show(in VisorState state)
	{
		if (!Plugin.VisorEnabled)
		{
			Hide();
		}
		else if (Build())
		{
			float gameTime = Frame.GameTime;
			Color color = ((state.Tint == default(Color)) ? DefaultTint : state.Tint);
			float num = Ease.Clamp01(state.Heat);
			Shade(colour: new Color(VisorMath.HeatChannel(color.r, Red.r * 0.5f, num), VisorMath.HeatChannel(color.g, Red.g * 0.3f, num), VisorMath.HeatChannel(color.b, Red.b * 0.3f, num), 1f), strength: Ease.Clamp01(state.Strength));
			Color color2 = Color.Lerp(Line, Red, num * 0.6f);
			float num2 = UIKit.HudFringe.Effective(Plugin.Fringe, gameTime);
			bool flag = false;
			for (int i = 0; i < 2; i++)
			{
				float num3 = Plugin.VisorFrame * Ease.Clamp01((i == 0) ? state.Struts : state.Brackets);
				ScreenOverlays.SetColour(_lineMaterials[i, 0], new Color(color2.r, color2.g, color2.b, num3), ref _lineShown[i, 0]);
				ScreenOverlays.SetColour(_lineMaterials[i, 1], new Color(1f, 0.25f, 0.2f, num3 * num2), ref _lineShown[i, 1]);
				ScreenOverlays.SetColour(_lineMaterials[i, 2], new Color(0.3f, 0.55f, 1f, num3 * num2), ref _lineShown[i, 2]);
				ScreenOverlays.Active(_lineSets[i], num3 > 0.003f);
				flag = flag || num3 > 0.003f;
			}
			ScreenOverlays.Active(_frame, flag);
			float num4 = VisorMath.StrutDrop(state.StrutSlide);
			if (Math.Abs(num4 - _dropShown) > 0.0001f)
			{
				_dropShown = num4;
				_frame.transform.localPosition = new Vector3(0f, num4, 0f);
			}
			Cracks(in state);
			Effects(gameTime, new Color(1f, 0.36f, 0.14f, num * 0.5f));
			ScreenOverlays.Active(_group, on: true);
			_user.Use(on: true);
		}
	}

	private void Shade(float strength, Color colour)
	{
		if (!_shade.Set(strength, colour))
		{
			string id = Id;
			ScreenEffectSpec spec = new ScreenEffectSpec
			{
				Strength = strength,
				Colour = colour,
				Seconds = 0f,
				FadeOut = 0f
			};
			_shade = ScreenStack.Push(id, ScreenChannel.Vignette, in spec);
		}
	}

	private void Cracks(in VisorState state)
	{
		if (!_hasCracks)
		{
			return;
		}
		if (state.CrackCorner != _cornerShown)
		{
			_cornerShown = state.CrackCorner;
			ScreenCorner crackCorner = state.CrackCorner;
			bool flag = ((crackCorner == ScreenCorner.TopRight || crackCorner == ScreenCorner.BottomRight) ? true : false);
			bool flag2 = flag;
			crackCorner = state.CrackCorner;
			flag = (uint)((int)crackCorner - 2) <= (uint)ScreenCorner.TopRight;
			bool flag3 = flag;
			float num = (flag2 ? 1f : (-1f));
			float num2 = (flag3 ? 1f : (-1f));
			Vector3 vector = ScreenLayer.At(flag2 ? 1f : 0f, flag3 ? 0f : 1f) + new Vector3((0f - num) * 0.75f / 2f, num2 * 0.75f / 2f, 0f);
			GameObject[] crackPieces = _crackPieces;
			foreach (GameObject gameObject in crackPieces)
			{
				if (!(gameObject == null))
				{
					gameObject.transform.localPosition = new Vector3(vector.x, vector.y, 1f);
					gameObject.transform.localScale = new Vector3(num * 0.75f, num2 * 0.75f, 1f);
				}
			}
		}
		for (int j = 0; j < 3; j++)
		{
			float num3 = VisorMath.CrackLayer(state.Cracks, j) * Plugin.CrackMax;
			ScreenOverlays.SetColour(_crackMaterials[j], new Color(0.85f, 0.9f, 0.92f, num3), ref _crackShown[j]);
			ScreenOverlays.Active(_crackPieces[j], num3 > 0.003f);
		}
	}

	private void Effects(float now, Color heat)
	{
		float num = (now - _interferenceAt) / _interferenceSeconds;
		Color interference = default(Color);
		float shift = 0f;
		if (num >= 0f && num < 1f && _interferenceStrength > 0f)
		{
			interference = new Color(0.8f, 0.94f, 1f, _interferenceStrength * 0.3f * (1f - num));
			shift = (UnityEngine.Random.value - 0.5f) * 12f / (float)ScreenLayer.Height;
		}
		float num2 = (now - _sweepAt) / _sweepSeconds;
		Color sweep = default(Color);
		float sweepAt = 0.5f - num2 * 1.3f;
		if (num2 >= 0f && num2 < 1f)
		{
			sweep = new Color(0.8f, 0.94f, 1f, 0.45f * (1f - num2 * num2));
		}
		ScreenStack.Visor(heat, interference, shift, sweep, sweepAt);
	}

	public void Hide()
	{
		if (_generation == ScreenLayer.Generation)
		{
			ScreenOverlays.Active(_group, on: false);
		}
		_shade.Withdraw();
		ScreenStack.HideVisor();
		_user.Use(on: false);
	}

	private bool Build()
	{
		if (_failed || !ScreenLayer.Ensure())
		{
			return false;
		}
		if (_generation == ScreenLayer.Generation)
		{
			return true;
		}
		try
		{
			foreach (Texture2D texture2 in _textures)
			{
				ScreenOverlays.Destroy(texture2);
			}
			_textures.Clear();
			Material[,] lineMaterials = _lineMaterials;
			int upperBound = lineMaterials.GetUpperBound(0);
			int upperBound2 = lineMaterials.GetUpperBound(1);
			for (int i = lineMaterials.GetLowerBound(0); i <= upperBound; i++)
			{
				for (int j = lineMaterials.GetLowerBound(1); j <= upperBound2; j++)
				{
					ScreenOverlays.Destroy(lineMaterials[i, j]);
				}
			}
			Material[] crackMaterials = _crackMaterials;
			for (upperBound2 = 0; upperBound2 < crackMaterials.Length; upperBound2++)
			{
				ScreenOverlays.Destroy(crackMaterials[upperBound2]);
			}
			_user.Reset();
			float aspect = ScreenLayer.Aspect;
			_group = ScreenLayer.Group(Id);
			ScreenOverlays.Picture picture = ((CracksPicture == null) ? null : ScreenOverlays.LoadPicture(CracksPicture, 2));
			_hasCracks = picture != null;
			for (int k = 0; k < 3; k++)
			{
				if (picture == null)
				{
					break;
				}
				int layer = k;
				Texture2D texture2D = ScreenOverlays.MaskedPicture(Id + ".Cracks" + k, picture, (float u, float v) => ScreenPatterns.CrackLayer(u, v, layer));
				_textures.Add(texture2D);
				_crackMaterials[k] = ScreenOverlays.Material(texture2D, 3903);
				_crackShown[k] = new Color(1f, 1f, 1f, 0f);
				_crackPieces[k] = ScreenLayer.Piece("Cracks" + k, ScreenLayer.Quad, _crackMaterials[k], _group);
				_crackPieces[k].SetActive(value: false);
			}
			_cornerShown = (ScreenCorner)255;
			Texture2D texture = Keep(NativeUi.BuildTexture(Id + ".White", 4, 4, (int _, int _) => 1f));
			_frame = new GameObject(Id + ".Frame")
			{
				layer = _group.layer
			};
			_frame.transform.SetParent(_group.transform, worldPositionStays: false);
			float px = Math.Max(1f, MathF.Round(1.4f * (float)ScreenLayer.Height / 1080f));
			float num = Math.Max(1f, (float)ScreenLayer.Height / 1080f) / (float)Math.Max(1, ScreenLayer.Width);
			int num2 = 0;
			float[][][] array = new float[2][][]
			{
				VisorMath.Struts(aspect),
				VisorMath.Brackets(aspect)
			};
			for (int l = 0; l < 2; l++)
			{
				for (int m = 0; m < 3; m++)
				{
					_lineMaterials[l, m] = ScreenOverlays.Material(texture, 3904);
				}
				GameObject gameObject = (_lineSets[l] = new GameObject(Id + ((l == 0) ? ".Struts" : ".Brackets"))
				{
					layer = _group.layer
				});
				gameObject.transform.SetParent(_frame.transform, worldPositionStays: false);
				float[][] array2 = array[l];
				foreach (float[] array3 in array2)
				{
					ScreenOverlays.Strip(ScreenLayer.Piece("Line" + num2, ScreenLayer.Quad, _lineMaterials[l, 0], gameObject).transform, array3[0], array3[1], array3[2], array3[3], px);
					ScreenOverlays.Strip(ScreenLayer.Piece("Line" + num2 + "R", ScreenLayer.Quad, _lineMaterials[l, 1], gameObject).transform, array3[0] - num, array3[1], array3[2] - num, array3[3], px);
					ScreenOverlays.Strip(ScreenLayer.Piece("Line" + num2 + "C", ScreenLayer.Quad, _lineMaterials[l, 2], gameObject).transform, array3[0] + num, array3[1], array3[2] + num, array3[3], px);
					num2++;
				}
				for (int n = 0; n < 3; n++)
				{
					_lineShown[l, n] = new Color(0f, 0f, 0f, -1f);
				}
			}
			_dropShown = -1f;
			_group.SetActive(value: false);
			_generation = ScreenLayer.Generation;
		}
		catch (Exception ex)
		{
			_failed = true;
			Plugin.Error("ui-screen-layer-could-not-be-built", "Screen layer '" + Id + "' could not be built and is off: " + ex);
			return false;
		}
		return true;
	}

	private Texture2D Keep(Texture2D texture)
	{
		if (!texture.name.StartsWith("ForgeUI.Icon.", StringComparison.Ordinal))
		{
			_textures.Add(texture);
		}
		return texture;
	}
}
