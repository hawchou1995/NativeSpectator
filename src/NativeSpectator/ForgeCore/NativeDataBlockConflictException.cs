using System;

namespace ForgeCore;

public sealed class NativeDataBlockConflictException : Exception
{
	internal NativeDataBlockConflictException(string message)
		: base(message)
	{
	}
}
