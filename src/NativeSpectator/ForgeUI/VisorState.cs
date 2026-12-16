using UnityEngine;

namespace ForgeUI;

public struct VisorState
{
	public float Strength;

	public Color Tint;

	public float Cracks;

	public ScreenCorner CrackCorner;

	public float Heat;

	public float Struts;

	public float Brackets;

	public float StrutSlide;

	public VisorState()
	{
		Strength = 0f;
		Tint = default(Color);
		Cracks = 0f;
		CrackCorner = ScreenCorner.TopLeft;
		Heat = 0f;
		Struts = 1f;
		Brackets = 1f;
		StrutSlide = 1f;
	}
}
