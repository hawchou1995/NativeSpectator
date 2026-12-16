using System.Collections.Generic;

namespace ForgeCore;

public sealed class ContentDifferences
{
	public IReadOnlyList<uint> OnlyHere { get; }

	public IReadOnlyList<uint> OnlyThere { get; }

	public IReadOnlyList<uint> Mismatched { get; }

	public bool None
	{
		get
		{
			if (OnlyHere.Count == 0 && OnlyThere.Count == 0)
			{
				return Mismatched.Count == 0;
			}
			return false;
		}
	}

	internal ContentDifferences(List<uint> onlyHere, List<uint> onlyThere, List<uint> mismatched)
	{
		OnlyHere = onlyHere;
		OnlyThere = onlyThere;
		Mismatched = mismatched;
	}
}
