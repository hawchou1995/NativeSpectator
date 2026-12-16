using UnityEngine;

namespace ForgeUI;

public struct TeammateTag
{
	public Sprite? Icon;

	public string? Text;

	public float? Bar;

	public Color? Colour;

	public static TeammateTag None => default(TeammateTag);

	internal readonly bool IsEmpty
	{
		get
		{
			if (Icon == null && string.IsNullOrEmpty(Text))
			{
				return !Bar.HasValue;
			}
			return false;
		}
	}
}
