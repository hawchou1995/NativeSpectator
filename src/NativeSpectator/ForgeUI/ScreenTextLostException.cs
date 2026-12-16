using System;

namespace ForgeUI;

public sealed class ScreenTextLostException : InvalidOperationException
{
	public ScreenTextLostException()
		: base("The screen text was changed by another writer.")
	{
	}
}
