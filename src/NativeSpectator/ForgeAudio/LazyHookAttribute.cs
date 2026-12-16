using System;

namespace ForgeAudio;

[AttributeUsage(AttributeTargets.Class)]
internal sealed class LazyHookAttribute : Attribute
{
	internal HookGroup Group { get; }

	public LazyHookAttribute(HookGroup group)
	{
		Group = group;
	}
}
