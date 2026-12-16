using System;

namespace ForgeCore;

[Flags]
internal enum PatchKinds
{
	None = 0,
	Prefix = 1,
	Postfix = 2,
	Finalizer = 4
}
