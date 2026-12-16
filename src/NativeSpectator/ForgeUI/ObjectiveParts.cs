using System;

namespace ForgeUI;

[Flags]
public enum ObjectiveParts : byte
{
	List = 1,
	Timer = 2,
	Intel = 4,
	All = 7
}
