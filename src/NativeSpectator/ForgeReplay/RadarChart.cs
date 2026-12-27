using System;
using System.Collections.Generic;
using HawReplayFoundation;
using HawReplayUI;
using UnityEngine;

namespace ForgeReplay;

internal sealed class RadarChart
{
	private sealed class Layer
	{
		internal float[] Scores = Array.Empty<float>();

		internal Color Colour;

		internal bool Filled;

		internal float Line = 2.2f;

		internal (float X, float Y)[] Corners = Array.Empty<(float, float)>();

		internal Sprite? Fill;
	}

	private const int FillSize = 128;

	private const float FillAlpha = 0.3f;

	private readonly List<Layer> _layers = new List<Layer>();

	private int _axes;

	internal void Set(int layer, ReadOnlySpan<float> scores, Color colour, bool filled = true, float line = 2.2f)
	{
		while (_layers.Count <= layer)
		{
			_layers.Add(new Layer());
		}
		Layer layer2 = _layers[layer];
		layer2.Colour = colour;
		layer2.Filled = filled;
		layer2.Line = line;
		if (_axes != scores.Length)
		{
			_axes = scores.Length;
			foreach (Layer layer3 in _layers)
			{
				Reset(layer3);
			}
		}
		if (!SameScores(layer2.Scores, scores))
		{
			layer2.Scores = scores.ToArray();
			layer2.Corners = RadarGeometry.Corners(scores);
			Release(layer2);
		}
		if (filled && layer2.Fill == null && layer2.Corners.Length >= 3)
		{
			layer2.Fill = MakeFill(layer2.Corners);
		}
	}

	private static Sprite MakeFill((float X, float Y)[] corners)
	{
		byte[] array = RadarGeometry.Fill(corners, 128);
		Texture2D texture2D = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: false)
		{
			name = "ForgeReplay.Radar",
			filterMode = FilterMode.Bilinear,
			wrapMode = TextureWrapMode.Clamp,
			hideFlags = HideFlags.HideAndDontSave
		};
		Color32[] array2 = new Color32[array.Length];
		for (int i = 0; i < array2.Length; i++)
		{
			array2[i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, array[i]);
		}
		Il2CppArrays.Upload(texture2D, array2);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		Sprite sprite = Sprite.Create(texture2D, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f), 128f);
		sprite.hideFlags = HideFlags.HideAndDontSave;
		return sprite;
	}

	internal void Clear()
	{
		foreach (Layer layer in _layers)
		{
			Reset(layer);
		}
		_layers.Clear();
		_axes = 0;
	}

	private static bool SameScores(float[] a, ReadOnlySpan<float> b)
	{
		if (a.Length != b.Length)
		{
			return false;
		}
		for (int i = 0; i < a.Length; i++)
		{
			if (a[i] != b[i] && (!float.IsNaN(a[i]) || !float.IsNaN(b[i])))
			{
				return false;
			}
		}
		return true;
	}

	private static void Reset(Layer l)
	{
		l.Scores = Array.Empty<float>();
		l.Corners = Array.Empty<(float, float)>();
		Release(l);
	}

	private static void Release(Layer l)
	{
		if (!(l.Fill == null))
		{
			Texture2D texture = l.Fill.texture;
			UnityEngine.Object.Destroy(l.Fill);
			UnityEngine.Object.Destroy(texture);
			l.Fill = null;
		}
	}

	internal void Draw(HudCanvas c, float x, float y, float radius, Color grid, string[]? labels = null, float px = 16f, Color? labelColour = null, int rings = 4)
	{
		if (_axes < 3)
		{
			return;
		}
		Color color = new Color(grid.r, grid.g, grid.b, grid.a * 0.55f);
		for (int i = 1; i <= rings; i++)
		{
			float num = radius * (float)i / (float)rings;
			for (int j = 0; j < _axes; j++)
			{
				var (num2, num3) = RadarGeometry.Axis(j, _axes);
				var (num4, num5) = RadarGeometry.Axis((j + 1) % _axes, _axes);
				c.Line(x + num2 * num, y + num3 * num, x + num4 * num, y + num5 * num, (i == rings) ? 1.6f : 1f, (i == rings) ? grid : color);
			}
		}
		for (int k = 0; k < _axes; k++)
		{
			var (num6, num7) = RadarGeometry.Axis(k, _axes);
			c.Line(x, y, x + num6 * radius, y + num7 * radius, 1f, color);
		}
		for (int l = 0; l < 2; l++)
		{
			foreach (Layer layer in _layers)
			{
				if (layer.Filled != (l == 1))
				{
					continue;
				}
				if (layer.Fill != null)
				{
					c.Sprite(layer.Fill, x, y, 2f * radius, 2f * radius, new Color(layer.Colour.r, layer.Colour.g, layer.Colour.b, layer.Colour.a * 0.3f));
				}
				int num8 = layer.Corners.Length;
				int num9 = 0;
				while (num8 >= 2 && num9 < ((num8 == 2) ? 1 : num8))
				{
					(float, float) tuple4 = layer.Corners[num9];
					(float, float) tuple5 = layer.Corners[(num9 + 1) % num8];
					c.Line(x + tuple4.Item1 * radius, y + tuple4.Item2 * radius, x + tuple5.Item1 * radius, y + tuple5.Item2 * radius, layer.Line, layer.Colour);
					num9++;
				}
				if (num8 == 1)
				{
					c.Rect(x + layer.Corners[0].X * radius, y + layer.Corners[0].Y * radius, 6f, 6f, layer.Colour);
				}
				for (int m = 0; m < layer.Scores.Length; m++)
				{
					if (float.IsNaN(layer.Scores[m]))
					{
						var (num10, num11) = RadarGeometry.Axis(m, _axes);
						c.Frame(x + num10 * radius, y + num11 * radius, 9f, 9f, 0f, new Color(layer.Colour.r, layer.Colour.g, layer.Colour.b, layer.Colour.a * 0.7f));
					}
				}
			}
		}
		if (labels != null)
		{
			for (int n = 0; n < _axes && n < labels.Length; n++)
			{
				(float X, float Y) tuple7 = RadarGeometry.Axis(n, _axes);
				float item = tuple7.X;
				float item2 = tuple7.Y;
				HudAlign align = ((Math.Abs(item) < 0.2f) ? HudAlign.Centre : ((!(item > 0f)) ? HudAlign.Right : HudAlign.Left));
				c.Text(labels[n], x + item * (radius + 12f), y + item2 * (radius + px * 0.9f), px, labelColour ?? grid, align);
			}
		}
	}
}
