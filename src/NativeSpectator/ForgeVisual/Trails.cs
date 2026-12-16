using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeVisual;

public static class Trails
{
	public const int MaxRibbonPoints = 64;

	public const int Max = 64;

	private static readonly List<Trail> Live = new List<Trail>();

	private static readonly List<Trail> Fading = new List<Trail>();

	private static readonly List<Trail> Free = new List<Trail>();

	public static Trail? Rent(Vector3 start, TrailStyle style)
	{
		if (style == null)
		{
			throw new ArgumentNullException("style");
		}
		if (style.RibbonPoints > 64)
		{
			throw new ArgumentOutOfRangeException("style", "A ribbon has at most " + 64 + " points.");
		}
		if (Live.Count + Fading.Count >= 64)
		{
			return null;
		}
		Trail trail = null;
		for (int num = Free.Count - 1; num >= 0; num--)
		{
			if (Free[num].Style == style)
			{
				trail = Free[num];
				Free.RemoveAt(num);
				break;
			}
		}
		if (trail == null)
		{
			trail = new Trail(style);
		}
		LineRenderer lineRenderer = trail.Line;
		if (style.RibbonPoints >= 2 && (lineRenderer == null || lineRenderer.WasCollected))
		{
			Material material = SpriteSheet.SoftLine.Material(style.RibbonBlend);
			if (material == null)
			{
				return null;
			}
			GameObject gameObject = new GameObject("ForgeVisual.Trail");
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
			lineRenderer = Beams.Line(gameObject, "ribbon", material);
			lineRenderer.positionCount = style.RibbonPoints;
			lineRenderer.startWidth = style.RibbonWidth;
			lineRenderer.endWidth = style.RibbonWidth * style.RibbonTaper;
			lineRenderer.startColor = style.RibbonHead;
			lineRenderer.endColor = style.RibbonTail;
		}
		trail.Begin(start, lineRenderer);
		Live.Add(trail);
		return trail;
	}

	internal static void Return(Trail trail)
	{
		if (trail.Live)
		{
			trail.Stop();
			Live.Remove(trail);
			if (trail.HasRibbon)
			{
				Fading.Add(trail);
			}
			else
			{
				Free.Add(trail);
			}
		}
	}

	internal static void Tick(float now)
	{
		for (int num = Fading.Count - 1; num >= 0; num--)
		{
			if (Fading[num].Fade(now))
			{
				Free.Add(Fading[num]);
				Fading.RemoveAt(num);
			}
		}
	}

	internal static void ClearAll()
	{
		for (int num = Live.Count - 1; num >= 0; num--)
		{
			Return(Live[num]);
		}
		for (int num2 = Fading.Count - 1; num2 >= 0; num2--)
		{
			Fading[num2].Hide();
			Free.Add(Fading[num2]);
		}
		Fading.Clear();
		foreach (Trail item in Free)
		{
			item.Discard();
		}
		Free.Clear();
	}
}
