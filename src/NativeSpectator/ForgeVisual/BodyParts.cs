using System;

namespace ForgeVisual;

[Flags]
public enum BodyParts
{
	None = 0,
	Head = 1,
	Torso = 2,
	Legs = 4,
	Arms = 8
}
