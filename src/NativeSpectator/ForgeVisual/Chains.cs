using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeVisual;

public static class Chains
{
	public const float CullDistance = 25f;

	private static readonly List<ChainBinding> Live = new List<ChainBinding>();

	private static bool _enabled = true;

	public static bool Enabled
	{
		get
		{
			return _enabled;
		}
		set
		{
			if (value == _enabled)
			{
				return;
			}
			_enabled = value;
			foreach (ChainBinding item in Live)
			{
				if (value)
				{
					item.Restart();
				}
				else
				{
					item.Hold();
				}
			}
		}
	}

	public static ChainBinding Bind(Transform anchor, IReadOnlyList<Transform[]> strands, ChainSpec spec, IReadOnlyList<ChainCapsule>? capsules = null, bool linkSide = false, bool loop = false, Transform? body = null, Renderer? seenBy = null, Func<int, int, ChainLimit?>? limit = null)
	{
		ChainBinding chainBinding = new ChainBinding(anchor, strands, spec, capsules, linkSide, loop, body, seenBy, limit);
		Live.Add(chainBinding);
		return chainBinding;
	}

	internal static void Forget(ChainBinding binding)
	{
		Live.Remove(binding);
	}

	internal static void TickAll()
	{
		if (Live.Count == 0 || !_enabled)
		{
			return;
		}
		double time = Scene.Now;
		Vector3 eye = Scene.Eye;
		int eyeLayers = Scene.EyeCamera?.cullingMask ?? 0;
		for (int num = Live.Count - 1; num >= 0; num--)
		{
			ChainBinding chainBinding = Live[num];
			try
			{
				if (chainBinding.Step(time, eye, eyeLayers))
				{
					continue;
				}
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("visual-chain-failed", "ForgeVisual chain physics failed and stopped: " + ex);
			}
			chainBinding.Bound = false;
			Live.RemoveAt(num);
		}
	}
}
