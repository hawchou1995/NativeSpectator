using System;

namespace ForgeUI;

[Flags]
public enum KeyModes
{
	None = 0,
	Press = 1,
	Release = 2,
	Tap = 4,
	Hold = 8,
	Double = 0x10,
	All = 0x1F
}
