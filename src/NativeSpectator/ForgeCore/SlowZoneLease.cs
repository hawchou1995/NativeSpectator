using System;
using System.Collections.Generic;
using Enemies;
using UnityEngine;

namespace ForgeCore;

public sealed class SlowZoneLease : IDisposable
{
	internal sealed class Held
	{
		internal SlowLease Lease;

		internal int Pass;
	}

	internal readonly Dictionary<IntPtr, Held> Leases = new Dictionary<IntPtr, Held>();

	internal readonly HashSet<IntPtr> SlowedSet = new HashSet<IntPtr>();

	internal Func<EnemyAgent, bool>? Admit { get; }

	public Vector3 Centre { get; }

	public float Radius { get; }

	public float Factor { get; }

	public string Owner { get; }

	public float Ends { get; }

	public bool Active { get; internal set; } = true;

	public int Slowed => SlowedSet.Count;

	public int Mismatches { get; internal set; }

	internal int Pass { get; set; }

	internal SlowZoneLease(Vector3 centre, float radius, float factor, float ends, string owner, Func<EnemyAgent, bool>? admit)
	{
		Centre = centre;
		Radius = radius;
		Factor = factor;
		Ends = ends;
		Owner = owner;
		Admit = admit;
	}

	public void Dispose()
	{
		Enemies.ZoneEnd(this);
	}
}
