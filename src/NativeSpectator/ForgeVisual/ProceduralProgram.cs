using System.Collections.Generic;

namespace ForgeVisual;

public sealed class ProceduralProgram
{
	public int Index { get; }

	public string Name { get; }

	public ProceduralLabel Label { get; }

	public IReadOnlyList<ProceduralParam> Params { get; }

	public IReadOnlyList<ProceduralColour> Colours { get; }

	internal ProceduralProgram(int index, string name, ProceduralLabel label, ProceduralParam[] parameters, ProceduralColour[] colours)
	{
		Index = index;
		Name = name;
		Label = label;
		Params = parameters;
		Colours = colours;
	}

	public ProceduralParam? Param(string name)
	{
		foreach (ProceduralParam param in Params)
		{
			if (param.Name == name)
			{
				return param;
			}
		}
		return null;
	}
}
