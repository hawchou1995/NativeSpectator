using System.Collections.Generic;

namespace ForgeVisual;

public sealed class ProceduralColour
{
	private readonly float[] _default;

	public int Index { get; }

	public string Name { get; }

	public ProceduralLabel Label { get; }

	public IReadOnlyList<float> Default => _default;

	internal ProceduralColour(int index, string name, ProceduralLabel label, float[] @default)
	{
		Index = index;
		Name = name;
		Label = label;
		_default = @default;
	}
}
