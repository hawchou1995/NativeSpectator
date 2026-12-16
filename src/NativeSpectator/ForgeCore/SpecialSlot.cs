using System;
using System.Collections.Generic;

namespace ForgeCore;

public sealed class SpecialSlot
{
	private readonly List<SpecialSlotLease> _leases = new List<SpecialSlotLease>();

	private OwnSpecialWeapon? _checkpoint;

	internal static SpecialSlot Local { get; } = new SpecialSlot();

	public bool Taken => _leases.Count != 0;

	public SpecialSlotLease? Top
	{
		get
		{
			if (_leases.Count != 0)
			{
				return _leases[_leases.Count - 1];
			}
			return null;
		}
	}

	public OwnSpecialWeapon? Own { get; private set; }

	public bool OwnAway { get; private set; }

	public bool RedirectsRefill
	{
		get
		{
			if (OwnAway)
			{
				return Own != null;
			}
			return false;
		}
	}

	public string? CheckpointHolder { get; private set; }

	internal SpecialSlot()
	{
	}

	public SpecialSlotLease Take(string owner, Func<string> refusal)
	{
		if (string.IsNullOrWhiteSpace(owner))
		{
			throw new ArgumentException("Name the owner.", "owner");
		}
		SpecialSlotLease specialSlotLease = new SpecialSlotLease(this, owner, refusal ?? throw new ArgumentNullException("refusal"));
		_leases.Add(specialSlotLease);
		return specialSlotLease;
	}

	public void Remember(string gearJson, uint checksum)
	{
		if (!OwnAway)
		{
			Own = ((Own != null && Own.Checksum == checksum && Own.GearJson == gearJson) ? Own : new OwnSpecialWeapon(gearJson, checksum, 0, 0f));
		}
	}

	public void OwnLeaves(int clip, float pool)
	{
		if (Own == null)
		{
			throw new InvalidOperationException("Remember the own weapon before it leaves the slot.");
		}
		Own = Own with
		{
			Clip = clip,
			Pool = pool
		};
		OwnAway = true;
	}

	public void OwnReturned()
	{
		OwnAway = false;
		if (_leases.Count == 0)
		{
			Own = null;
		}
	}

	internal void Refilled(float pool)
	{
		if (Own != null)
		{
			Own = Own with
			{
				Pool = pool
			};
		}
	}

	internal void CaptureCheckpoint()
	{
		_checkpoint = (OwnAway ? Own : null);
		CheckpointHolder = ((!OwnAway) ? null : Top?.Owner);
	}

	internal void RecallCheckpoint()
	{
		if (_checkpoint != null)
		{
			Own = _checkpoint;
			OwnAway = true;
		}
		else
		{
			OwnReturned();
		}
	}

	internal void Clear()
	{
		_leases.Clear();
		Own = (_checkpoint = null);
		OwnAway = false;
		CheckpointHolder = null;
	}

	internal bool Holds(SpecialSlotLease lease)
	{
		return _leases.Contains(lease);
	}

	internal bool IsSuspended(SpecialSlotLease lease)
	{
		int num = _leases.IndexOf(lease);
		if (num >= 0)
		{
			return num < _leases.Count - 1;
		}
		return false;
	}

	internal bool IsReady(SpecialSlotLease lease)
	{
		int num = _leases.IndexOf(lease);
		if (num < 0)
		{
			return false;
		}
		for (int i = 0; i < num; i++)
		{
			if (!_leases[i].Parked)
			{
				return false;
			}
		}
		return true;
	}

	internal void Release(SpecialSlotLease lease)
	{
		if (_leases.Remove(lease))
		{
			lease.Parked = false;
			if (_leases.Count == 0 && !OwnAway)
			{
				Own = null;
			}
		}
	}
}
