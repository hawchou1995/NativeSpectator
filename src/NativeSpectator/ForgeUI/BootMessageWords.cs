using System;

namespace ForgeUI;

public sealed class BootMessageWords
{
	public string Header { get; init; } = "";

	public string Stall { get; init; } = "";

	public string[] Checks { get; init; } = Array.Empty<string>();

	public string Ok { get; init; } = "";

	public string Message { get; init; } = "";

	public string Down { get; init; } = "";

}
