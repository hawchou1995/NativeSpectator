using System;

namespace ForgeCore;

public readonly struct GameShardState
{
	public IntPtr Manifests { get; }

	public IntPtr Counts { get; }

	public IntPtr ManifestPointer { get; }

	public bool HasManifest { get; }

	public bool Registered
	{
		get
		{
			if (HasManifest)
			{
				return ManifestPointer != IntPtr.Zero;
			}
			return false;
		}
	}

	public bool HasCount { get; }

	public int Count { get; }

	public GameShardState(IntPtr manifests, IntPtr counts, IntPtr manifestPointer, bool hasManifest, bool hasCount, int count)
	{
		Manifests = manifests;
		Counts = counts;
		ManifestPointer = manifestPointer;
		HasManifest = hasManifest;
		HasCount = hasCount;
		Count = count;
	}

	public bool SameTables(GameShardState other)
	{
		if (Manifests == other.Manifests)
		{
			return Counts == other.Counts;
		}
		return false;
	}

	public bool SameRegistration(GameShardState other)
	{
		if (Registered && other.Registered && SameTables(other))
		{
			return ManifestPointer == other.ManifestPointer;
		}
		return false;
	}
}
