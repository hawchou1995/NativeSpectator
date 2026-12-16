using System;
using Enemies;

namespace ForgeCore;

public sealed class SlowLease : IDisposable
{
	internal int Id { get; set; }

	public EnemyAgent Enemy { get; }

	public string Owner { get; }

	public bool ReadBack { get; internal set; }

	public bool Active => Enemies.SlowHeld(this);

	internal SlowLease(EnemyAgent enemy, string owner)
	{
		Enemy = enemy;
		Owner = owner;
	}

	public void Refresh()
	{
		Enemies.SlowRefresh(this);
	}

	public void Dispose()
	{
		Enemies.SlowEnd(this);
	}
}
