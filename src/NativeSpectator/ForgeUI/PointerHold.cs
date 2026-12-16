using System;

namespace ForgeUI;

public sealed class PointerHold : IDisposable
{
	public string Owner { get; }

	public bool Active { get; set; } = true;

	internal PointerHold(string owner)
	{
		Owner = owner;
	}

	public void Dispose()
	{
		Active = false;
		HudPointer.Release(this);
	}
}
