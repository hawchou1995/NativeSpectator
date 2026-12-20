using System;
using System.Collections.Generic;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

internal static class ScreenStack
{
	private const int Bands = 6;

	private const int Queue = 3902;

	private const int LodGrab = 200;

	private const int LodLayers = 100;

	private const string BuiltIn = "ForgeUI.ScreenEffects";

	private static readonly ScreenEffectBook Book;

	private static readonly List<HitEdge> Edges;

	private static readonly ScreenLayer.User User;

	private static readonly float[] BandAlpha;

	private static readonly float[] BandAzimuth;

	private static readonly int[] BandIds;

	private static readonly Vector4[] Shown;

	private static readonly int FlashId;

	private static readonly int VignetteId;

	private static readonly int LowHealthId;

	private static readonly int HeatId;

	private static readonly int InterferenceId;

	private static readonly int SweepId;

	private static readonly int LayoutId;

	private static readonly int SweepAtId;

	private static readonly int BandSizeId;

	private static readonly int BandTexId;

	private static readonly int InterferenceTexId;

	private static Shader? _shader;

	private static Material? _material;

	private static GameObject? _piece;

	private static Texture2D? _bandTexture;

	private static Texture2D? _interferenceTexture;

	private static int _generation;

	private static int _warmedGeneration;

	private static int _lod;

	private static int _bandDepth;

	private static bool _failed;

	private static bool _shaderTried;

	private static bool _visorShown;

	private static bool _used;

	private static Color _heat;

	private static Color _interference;

	private static Color _sweep;

	private static float _interferenceShift;

	private static float _sweepAt;

	private static readonly List<ScreenEffect> Owned;

	private static int _autoGeneration;

	static ScreenStack()
	{
		Book = new ScreenEffectBook();
		Edges = new List<HitEdge>();
		User = new ScreenLayer.User();
		BandAlpha = new float[6];
		BandAzimuth = new float[6];
		BandIds = new int[6];
		Shown = new Vector4[14];
		FlashId = Shader.PropertyToID("_Flash");
		VignetteId = Shader.PropertyToID("_Vignette");
		LowHealthId = Shader.PropertyToID("_LowHealth");
		HeatId = Shader.PropertyToID("_Heat");
		InterferenceId = Shader.PropertyToID("_Interference");
		SweepId = Shader.PropertyToID("_Sweep");
		LayoutId = Shader.PropertyToID("_Layout");
		SweepAtId = Shader.PropertyToID("_SweepAt");
		BandSizeId = Shader.PropertyToID("_BandSize");
		BandTexId = Shader.PropertyToID("_BandTex");
		InterferenceTexId = Shader.PropertyToID("_InterferenceTex");
		_generation = -1;
		_warmedGeneration = -1;
		_lod = -1;
		Owned = new List<ScreenEffect>();
		_autoGeneration = int.MinValue;
		for (int i = 0; i < 6; i++)
		{
			BandIds[i] = Shader.PropertyToID("_Band" + i);
		}
	}

	internal static void AddEdge(HitEdge edge)
	{
		_used = true;
		Edges.Add(edge);
	}

	internal static ScreenEffect Push(string mod, ScreenChannel channel, in ScreenEffectSpec spec)
	{
		Color colour = spec.Colour;
		string text = ScreenEffectBook.Problem(channel, spec.Strength, colour.r, colour.g, colour.b, colour.a, spec.Seconds, spec.FadeIn, spec.FadeOut, spec.Rate);
		if (text != null)
		{
			Plugin.Error("ui-screen-effect-refused", mod + ": screen effect refused: " + text + ".");
			return default(ScreenEffect);
		}
		_used = true;
		int num = Book.Push(channel, spec.Strength, colour.r, colour.g, colour.b, colour.a, spec.Seconds, spec.FadeIn, spec.FadeOut, spec.Priority, spec.Rate, Frame.GameTime);
		if (num < 0)
		{
			return default(ScreenEffect);
		}
		return new ScreenEffect(num, Book.Generation(num));
	}

	internal static ScreenEffect PushOwned(string mod, ScreenChannel channel, in ScreenEffectSpec spec)
	{
		ScreenEffect screenEffect = Push(mod, channel, in spec);
		if (!screenEffect.Active)
		{
			return screenEffect;
		}
		for (int num = Owned.Count - 1; num >= 0; num--)
		{
			if (!Owned[num].Active)
			{
				Owned.RemoveAt(num);
			}
		}
		Owned.Add(screenEffect);
		return screenEffect;
	}

	internal static void LevelEnded()
	{
		for (int i = 0; i < Owned.Count; i++)
		{
			Book.Drop(Owned[i].Slot, Owned[i].Generation - 1);
		}
		Owned.Clear();
	}

	internal static bool Live(in ScreenEffect effect)
	{
		return Book.Live(effect.Slot, effect.Generation - 1);
	}

	internal static void Withdraw(in ScreenEffect effect)
	{
		Book.Withdraw(effect.Slot, effect.Generation - 1, Frame.GameTime);
	}

	internal static bool Set(in ScreenEffect effect, float strength, Color colour)
	{
		return Book.Set(effect.Slot, effect.Generation - 1, strength, colour.r, colour.g, colour.b, colour.a);
	}

	internal static void Visor(Color heat, Color interference, float shift, Color sweep, float sweepAt)
	{
		_visorShown = (_used = true);
		_heat = heat;
		_interference = interference;
		_interferenceShift = shift;
		_sweep = sweep;
		_sweepAt = sweepAt;
	}

	internal static void HideVisor()
	{
		_visorShown = false;
	}

	internal static void Tick()
	{
		float gameTime = Frame.GameTime;
		AutoWarm();
		bool num = Book.Evaluate(gameTime);
		int num2 = GatherBands(gameTime);
		bool flag = _visorShown && (_heat.a > 0.003f || _interference.a > 0.003f || _sweep.a > 0.003f);
		if (!num && num2 == 0 && !flag)
		{
			Park();
		}
		else if (Build())
		{
			float aspect = ScreenLayer.Aspect;
			float height = Math.Max(1, ScreenLayer.Height);
			float num3 = Book.Strength(ScreenChannel.Blur);
			float num4 = Book.Strength(ScreenChannel.Chromatic);
			UseLod((num3 >= 0.002f || num4 >= 0.002f) ? 200 : 100);
			Colour(0, FlashId, Merged(ScreenChannel.Flash, 1f));
			Colour(1, VignetteId, Merged(ScreenChannel.Vignette, 1f));
			Colour(2, LowHealthId, Merged(ScreenChannel.LowHealth, ScreenEffectBook.Pulse(Book.Rate(ScreenChannel.LowHealth), gameTime)));
			Colour(3, HeatId, flag ? _heat : default(Color));
			Colour(4, InterferenceId, flag ? _interference : default(Color));
			Colour(5, SweepId, flag ? _sweep : default(Color));
			Vector(6, LayoutId, new Vector4(aspect, num3 * 6f / 1080f, num4 * 8f / 1080f, flag ? _interferenceShift : 0f));
			Vector(7, SweepAtId, new Vector4(_sweepAt, 0f, 0f, 0f));
			for (int i = 0; i < 6; i++)
			{
				Vector(8 + i, BandIds[i], (i < num2) ? Band(BandAzimuth[i], BandAlpha[i], aspect, height) : default(Vector4));
			}
			ScreenOverlays.Active(_piece, on: true);
			User.Use(on: true);
		}
	}

	private static Color Merged(ScreenChannel channel, float scale)
	{
		float num = Book.Strength(channel);
		if (num < 0.002f)
		{
			return default(Color);
		}
		return new Color(Book.R(channel), Book.G(channel), Book.B(channel), Ease.Clamp01(Book.A(channel) * num * scale));
	}

	private static int GatherBands(float now)
	{
		int num = 0;
		float hitFlashPeak = Plugin.HitFlashPeak;
		for (int i = 0; i < Edges.Count; i++)
		{
			EdgeFlashes flashes = Edges[i].Flashes;
			for (int j = 0; j < 6; j++)
			{
				float num2 = flashes.Level(j, now) * hitFlashPeak;
				if (!(num2 <= 0.003f) && (num != 6 || !(num2 <= BandAlpha[num - 1])))
				{
					int num3 = ((num < 6) ? num++ : (num - 1));
					while (num3 > 0 && BandAlpha[num3 - 1] < num2)
					{
						BandAlpha[num3] = BandAlpha[num3 - 1];
						BandAzimuth[num3] = BandAzimuth[num3 - 1];
						num3--;
					}
					BandAlpha[num3] = num2;
					BandAzimuth[num3] = flashes.Azimuth(j);
				}
			}
		}
		return num;
	}

	private static Vector4 Band(float azimuth, float alpha, float aspect, float height)
	{
		(float U, float V, float Normal) tuple = Bearing.EdgePoint(azimuth, aspect);
		float item = tuple.U;
		float item2 = tuple.V;
		float item3 = tuple.Normal;
		float f = item3 * ((float)Math.PI / 180f);
		float num = (float)_bandDepth / height;
		Vector3 vector = ScreenLayer.At(item, item2);
		return new Vector4(vector.x + Mathf.Cos(f) * num / 2f, vector.y + Mathf.Sin(f) * num / 2f, (item3 - 90f) * ((float)Math.PI / 180f), alpha);
	}

	private static void Colour(int index, int id, Color colour)
	{
		Vector4 vector = new Vector4(colour.r, colour.g, colour.b, colour.a);
		if (!Same(Shown[index], vector))
		{
			Shown[index] = vector;
			_material.SetColor(id, colour);
		}
	}

	private static void Vector(int index, int id, Vector4 value)
	{
		if (!Same(Shown[index], value))
		{
			Shown[index] = value;
			_material.SetVector(id, value);
		}
	}

	private static bool Same(Vector4 a, Vector4 b)
	{
		if (a.x == b.x && a.y == b.y && a.z == b.z)
		{
			return a.w == b.w;
		}
		return false;
	}

	private static void UseLod(int lod)
	{
		if (_lod != lod)
		{
			_lod = lod;
			_shader.maximumLOD = lod;
		}
	}

	private static void Park()
	{
		if (_generation == ScreenLayer.Generation)
		{
			ScreenOverlays.Active(_piece, on: false);
		}
		User.Use(on: false);
	}

	internal static bool Warm()
	{
		if (!Build())
		{
			return false;
		}
		if (_warmedGeneration == ScreenLayer.Generation)
		{
			return true;
		}
		_warmedGeneration = ScreenLayer.Generation;
		bool activeSelf = _piece.activeSelf;
		_piece.SetActive(value: true);
		_shader.maximumLOD = 200;
		ScreenLayer.RenderOnce();
		_shader.maximumLOD = 100;
		ScreenLayer.RenderOnce();
		_lod = 100;
		_piece.SetActive(activeSelf);
		return true;
	}

	private static void AutoWarm()
	{
		if (!_used || _failed || (_warmedGeneration == ScreenLayer.Generation && _warmedGeneration >= 0) || _autoGeneration == ScreenLayer.Generation || !GameEventSources.Landed)
		{
			return;
		}
		_autoGeneration = ScreenLayer.Generation;
		LandingWork.Add("HawChow.NativeSpectator.Core", "screen-effects-build", delegate
		{
			if (!_failed)
			{
				Build();
			}
		});
		LandingWork.Add("HawChow.NativeSpectator.Core", "screen-effects-draw", delegate
		{
			if (!_failed)
			{
				Warm();
			}
		});
	}

	private static bool Build()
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
			if (!_shaderTried)
			{
				_shaderTried = true;
				_shader = UIKit.LoadShader("ForgeUI.ScreenEffects", ScreenEffectsShaderBytes.Read, "Assets/ForgeUIScreenEffects.shader");
			}
			if (_shader == null)
			{
				throw new InvalidOperationException("its shader is not loaded");
			}
			ScreenOverlays.Destroy(_material);
			ScreenOverlays.Destroy(_bandTexture);
			ScreenOverlays.Destroy(_interferenceTexture);
			User.Reset();
			int height = Math.Max(2, ScreenLayer.Height);
			int w = Math.Max(16, (int)((float)height * 0.45f));
			int h = (_bandDepth = Math.Max(8, (int)((float)height * 0.11f)));
			_bandTexture = ScreenOverlays.Texture("ForgeUI.ScreenEffects.Band", w, h, (int x, int y) => ScreenPatterns.EdgeFlash(x, y, w, h));
			_interferenceTexture = ScreenOverlays.Texture("ForgeUI.ScreenEffects.Interference", 128, height, (int x, int y) => ScreenPatterns.Interference((float)x / 127f, (float)y / (float)(height - 1), y));
			_bandTexture.wrapMode = TextureWrapMode.Clamp;
			_interferenceTexture.wrapMode = TextureWrapMode.Clamp;
			_material = ScreenLayer.Material(_shader, Color.white, 3902);
			_material.SetTexture(BandTexId, _bandTexture);
			_material.SetTexture(InterferenceTexId, _interferenceTexture);
			_material.SetVector(BandSizeId, new Vector4((float)w / (float)height, (float)h / (float)height, 0f, 0f));
			for (int i = 0; i < Shown.Length; i++)
			{
				Shown[i] = new Vector4(-1f, -1f, -1f, -1f);
			}
			_piece = ScreenLayer.Piece("ForgeUI.ScreenEffects", ScreenLayer.Quad, _material);
			_piece.transform.localScale = new Vector3(ScreenLayer.Aspect, 1f, 1f);
			_piece.SetActive(value: false);
			_lod = -1;
			_generation = ScreenLayer.Generation;
		}
		catch (Exception ex)
		{
			_failed = true;
			Plugin.Error("ui-screen-effect-stack", "The screen effect stack could not be built and is off (hit edges, visor shade and glow, pushed screen effects): " + ex);
			return false;
		}
		return true;
	}
}
