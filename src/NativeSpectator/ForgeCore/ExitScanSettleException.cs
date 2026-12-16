using System;

namespace ForgeCore;

public sealed class ExitScanSettleException : Exception
{
	public string Code { get; }

	public string Detail { get; }

	public ExitScanSettleException(string code, string detail, Exception? inner = null)
		: base(code + ": " + detail, inner)
	{
		Code = code;
		Detail = detail;
	}
}
