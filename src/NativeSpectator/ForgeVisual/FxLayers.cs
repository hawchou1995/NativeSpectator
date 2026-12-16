using System;
using UnityEngine;

namespace ForgeVisual;

internal static class FxLayers
{
	internal static float Longest(ParticleSystem[] layers)
	{
		float num = 0f;
		for (int i = 0; i < layers.Length; i++)
		{
			ParticleSystem.MainModule main = layers[i].main;
			num = Math.Max(num, main.duration + main.startDelay.constantMax);
		}
		return num;
	}
}
