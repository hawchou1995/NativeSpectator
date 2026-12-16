using System;

namespace ForgeCore;

public sealed class SpecialSlotLease : IDisposable
{
	private readonly SpecialSlot _slot;

	private readonly Func<string> _refusal;

	public string Owner { get; }

	public string Refusal => _refusal();

	public bool Held => _slot.Holds(this);

	public bool Suspended => _slot.IsSuspended(this);

	public bool Ready => _slot.IsReady(this);

	public bool Parked { get; set; }

	internal SpecialSlotLease(SpecialSlot slot, string owner, Func<string> refusal)
	{
		_slot = slot;
		Owner = owner;
		_refusal = refusal;
	}

	public void Dispose()
	{
		_slot.Release(this);
	}
}
