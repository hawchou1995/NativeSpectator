using System;

namespace ForgeCore;

public class StrictJsonException : Exception
{
	public string Field { get; }

	public StrictJsonException(string field, string message)
		: base(message)
	{
		Field = field;
	}
}
